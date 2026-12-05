using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkFlip.EditorTools
{
    // Planet worlds: once all nine planets are coloured the player can visit one (look at it, press E). A visit loads the
    // PlanetWorld scene on top of the institute scene: an open sandbox under a sky made from the planet the player coloured.
    // In it everything is unlocked, including two tools picked with Tab: Sculpt and the Easel (the original draw board).
    // Esc goes back to the planetarium.
    //
    //   Tools > InkFlip > Set Up Planet Worlds   builds Assets/InkFlip/Scenes/PlanetWorld.unity, adds it to the Build
    //                                            Settings, and adds the planet-world system to the Paint Test Room scene
    //                                            without rebuilding that scene (so your hand edits there are kept).
    // Scripts: PlanetWorld, PlanetWorldController, PlanetPicker, EaselStudio, PlanetWorldSession. Shader: InkFlip/PlanetSky.
    public static partial class InkFlipSceneBuilder
    {
        const string PlanetWorldScenePath = Root + "/Scenes/PlanetWorld.unity";
        const string PlanetWorldSystemName = "PlanetWorldSystem";
        const string DrawBoardPrefabPath = Root + "/Prefabs/OldDrawBoard.prefab";
        const string OldDrawBoardScenePath = "Assets/Scenes/Bri_DrawPad.unity";

        [MenuItem("Tools/InkFlip/Set Up Planet Worlds")]
        public static void SetUpPlanetWorlds()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildPlanetWorldScene();
            EnsureInBuildSettings(PlanetWorldScenePath);
            EnsureOldDrawBoardPrefab();

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            bool added = AddPlanetWorldSystem();
            AddCheatShortcuts();
            AddIntroScreen();
            ApplySceneUpdates();
            if (added) EditorSceneManager.SaveOpenScenes();

            Debug.Log(added
                ? "InkFlip: planet worlds are set up. Finish the planetarium (K inside it finishes it while testing), look at a planet and press E."
                : "InkFlip: built the PlanetWorld scene, but couldn't add the system to the Paint Test Room scene (see the warning above).");
        }

        // the sandbox itself: ground, a little scenery, a sun, a spawn point and a room zone that grants Sculpt + Easel
        static void BuildPlanetWorldScene()
        {
            EnsureFolder(MeshFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(Root + "/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Shader paintable = Shader.Find("InkFlip/PaintableLit");
            Material grass = CreateMaterial("PlanetGrass", paintable, "#9CCB8C", 0.15f);
            Material hill = CreateMaterial("PlanetHill", paintable, "#86BC7A", 0.15f);
            Material rock = CreateMaterial("PlanetRock", paintable, "#B9B4C4", 0.25f);

            var rootObject = new GameObject("PlanetWorld");
            Transform root = rootObject.transform;
            var world = rootObject.AddComponent<PlanetWorld>();

            // ground, 300 m across, and rolling hills a good walk away
            Box("Ground", root, new Vector3(300f, 1f, 300f), new Vector3(0f, -0.5f, 0f), grass);
            var hills = new (float x, float z, float width, float height)[]
            {
                (45f, 30f, 36f, 16f), (-55f, 40f, 44f, 20f), (-40f, -60f, 34f, 14f),
                (70f, -45f, 48f, 22f), (5f, 90f, 40f, 18f), (-95f, -5f, 36f, 16f),
            };
            foreach (var h in hills)
            {
                Primitive("Hill", root, "Sphere.fbx", new Vector3(h.width, h.height, h.width), new Vector3(h.x, -h.height * 0.25f, h.z), hill);
            }

            // a few rocks near the start to give the place some shape
            var rocks = new (float x, float z, float size)[] { (6f, 8f, 1.6f), (-7f, 11f, 2.2f), (12f, -6f, 1.2f), (-10f, -9f, 1.8f) };
            foreach (var r in rocks)
            {
                Primitive("Rock", root, "Sphere.fbx", new Vector3(r.size * 1.3f, r.size, r.size), new Vector3(r.x, r.size * 0.25f, r.z), rock);
            }

            // invisible walls round the edge, so nobody walks off the world
            var boundary = new GameObject("Boundary").transform;
            boundary.SetParent(root, false);
            AddWall(boundary, new Vector3(0f, 10f, 150f), new Vector3(300f, 20f, 1f));
            AddWall(boundary, new Vector3(0f, 10f, -150f), new Vector3(300f, 20f, 1f));
            AddWall(boundary, new Vector3(150f, 10f, 0f), new Vector3(1f, 20f, 300f));
            AddWall(boundary, new Vector3(-150f, 10f, 0f), new Vector3(1f, 20f, 300f));

            var sun = new GameObject("PlanetSun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.enabled = false; // switched on by PlanetWorld.Begin

            var spawn = new GameObject("Spawn").transform;
            spawn.SetParent(root, false);
            spawn.localPosition = new Vector3(0f, 0.05f, 0f);

            var zone = new GameObject("Zone_PlanetWorld").AddComponent<RoomZone>();
            zone.transform.SetParent(root, false);
            zone.roomId = "planet_world";
            zone.displayName = "Planet World";
            zone.subtitle = "Demo Ends / Free build area";
            zone.titleAccent = new Color(0.55f, 0.5f, 1f);
            zone.size = new Vector3(300f, 40f, 300f);
            zone.center = new Vector3(0f, 20f, 0f);
            zone.abilities = Ability.All;
            zone.countsForFinalArea = false;

            world.spawn = spawn;
            world.sun = sun;
            world.skyShader = Shader.Find("InkFlip/PlanetSky");

            EditorSceneManager.SaveScene(scene, PlanetWorldScenePath);
            AssetDatabase.SaveAssets();
        }

        static void AddWall(Transform parent, Vector3 position, Vector3 size)
        {
            var wall = new GameObject("Wall");
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;
            wall.AddComponent<BoxCollider>().size = size;
        }

        static void EnsureInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            EditorBuildSettingsScene existing = scenes.FirstOrDefault(s => s.path == scenePath);
            if (existing == null) scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            else existing.enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // Adds (or replaces) the PlanetWorldSystem object in the open scene. Returns false if the scene is missing the
        // planetarium or player it needs.
        static bool AddPlanetWorldSystem()
        {
            var planetarium = Object.FindAnyObjectByType<PlanetariumGame>();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            if (planetarium == null || player == null)
            {
                Debug.LogWarning("InkFlip: the open scene has no planetarium or player, so the planet worlds can't be added to it. " +
                                 "Open Assets/InkFlip/Scenes/PaintTestRoom.unity and run Tools > InkFlip > Set Up Planet Worlds again.");
                return false;
            }

            GameObject old = GameObject.Find(PlanetWorldSystemName);
            if (old != null) Object.DestroyImmediate(old);

            Camera camera = player.cameraPivot != null ? player.cameraPivot.GetComponentInChildren<Camera>() : Camera.main;

            var system = new GameObject(PlanetWorldSystemName);

            var easel = system.AddComponent<EaselStudio>();
            easel.player = player;
            easel.tools = Object.FindAnyObjectByType<ToolSwitcher>();
            easel.worldCamera = camera;
            easel.boardPrefab = EnsureOldDrawBoardPrefab();

            var controller = system.AddComponent<PlanetWorldController>();
            controller.planetarium = planetarium;
            controller.player = player;
            controller.worldCamera = camera;
            controller.sculpt = Object.FindAnyObjectByType<SculptStudio>();
            controller.easel = easel;
            // everything built by the room builder sits under "Room": hide that while visiting a planet
            controller.hideWhileAway = new[] { planetarium.transform.root.gameObject };
            GameObject sunObject = GameObject.Find("Sun");
            controller.mainSun = sunObject != null ? sunObject.GetComponent<Light>() : null;

            var picker = system.AddComponent<PlanetPicker>();
            picker.game = planetarium;
            picker.controller = controller;
            picker.aimCamera = camera;

            AddStudioTools(camera, controller.sculpt, easel);

            EditorSceneManager.MarkSceneDirty(system.scene);
            return true;
        }

        // Sculpt and Easel join the tools you cycle with Tab. Each is a small prop held in the hand; click with it to open
        // its studio. They stay locked outside the planet worlds (see Abilities).
        static void AddStudioTools(Camera camera, SculptStudio sculpt, EaselStudio easel)
        {
            var switcher = Object.FindAnyObjectByType<ToolSwitcher>();
            if (switcher == null || camera == null)
            {
                Debug.LogWarning("InkFlip: no tool switcher in the open scene, so the Sculpt and Easel tools weren't added.");
                return;
            }

            // replace any earlier copies, so running this again doesn't pile up tools
            foreach (string old in new[] { "SculptTool", "EaselTool" })
            {
                Transform existing = camera.transform.Find(old);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }
            var tools = new List<PaintTool>(switcher.tools ?? new PaintTool[0]);
            tools.RemoveAll(t => t.name == "Sculpt" || t.name == "Easel");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");

            // sculpt: a lump of playdough in the hand
            var sculptRoot = new GameObject("SculptTool").transform;
            sculptRoot.SetParent(camera.transform, false);
            sculptRoot.localPosition = new Vector3(0.2f, -0.2f, 0.42f);
            sculptRoot.localRotation = Quaternion.Euler(-15f, -10f, 0f);
            Material clay = CreateMaterial("SculptClay", lit, "#EE6B73", 0.35f);
            Material clayBlue = CreateMaterial("SculptClayBlue", lit, "#6BA5EB", 0.35f);
            ViewModelPart("Lump", sculptRoot, PrimitiveType.Sphere, new Vector3(0.12f, 0.1f, 0.11f), Vector3.zero, Quaternion.identity, clay);
            ViewModelPart("Knob", sculptRoot, PrimitiveType.Sphere, new Vector3(0.06f, 0.06f, 0.06f), new Vector3(0.045f, 0.055f, 0.02f), Quaternion.identity, clay);
            ViewModelPart("Pellet", sculptRoot, PrimitiveType.Sphere, new Vector3(0.05f, 0.05f, 0.05f), new Vector3(-0.07f, -0.02f, 0.03f), Quaternion.identity, clayBlue);
            var sculptTool = sculptRoot.gameObject.AddComponent<StudioTool>();
            sculptTool.kind = StudioTool.Kind.Sculpt;
            sculptTool.sculpt = sculpt;
            sculptRoot.gameObject.SetActive(false);

            // easel: a painter's palette with a brush
            var easelRoot = new GameObject("EaselTool").transform;
            easelRoot.SetParent(camera.transform, false);
            easelRoot.localPosition = new Vector3(0.2f, -0.19f, 0.42f);
            easelRoot.localRotation = Quaternion.Euler(-35f, -12f, 0f);
            Material wood = CreateMaterial("EaselPalette", lit, "#D9B98C", 0.3f);
            Material handle = CreateMaterial("EaselBrushHandle", lit, "#8A5A35", 0.35f);
            ViewModelPart("Palette", easelRoot, PrimitiveType.Cylinder, new Vector3(0.17f, 0.006f, 0.12f), Vector3.zero, Quaternion.identity, wood);
            string[] dots = { "#E8433F", "#F5C33B", "#3F8FE0", "#4CB36A" };
            for (int i = 0; i < dots.Length; i++)
            {
                Material dot = CreateMaterial("EaselDot" + i, lit, dots[i], 0.6f);
                ViewModelPart("Dot_" + i, easelRoot, PrimitiveType.Sphere, new Vector3(0.028f, 0.012f, 0.028f),
                              new Vector3(-0.045f + i * 0.03f, 0.008f, 0.03f - (i % 2) * 0.04f), Quaternion.identity, dot);
            }
            ViewModelPart("Brush", easelRoot, PrimitiveType.Cylinder, new Vector3(0.012f, 0.1f, 0.012f), new Vector3(0.07f, 0.03f, -0.02f), Quaternion.Euler(70f, 0f, 20f), handle);
            var easelTool = easelRoot.gameObject.AddComponent<StudioTool>();
            easelTool.kind = StudioTool.Kind.Easel;
            easelTool.easel = easel;
            easelRoot.gameObject.SetActive(false);

            tools.Add(new PaintTool { name = "Sculpt", controls = "Click: open the sculpting studio", root = sculptRoot.gameObject, requires = Ability.Sculpt });
            tools.Add(new PaintTool { name = "Easel", controls = "Click: draw a picture to place in the world", root = easelRoot.gameObject, requires = Ability.Easel });
            switcher.tools = tools.ToArray();
            switcher.directKeys = new[]
            {
                UnityEngine.InputSystem.Key.Z, UnityEngine.InputSystem.Key.X, UnityEngine.InputSystem.Key.C, UnityEngine.InputSystem.Key.V,
                UnityEngine.InputSystem.Key.B, UnityEngine.InputSystem.Key.N,
            };
            EditorUtility.SetDirty(switcher);
        }

        // The original Ittle Corner draw board, as a prefab. It is copied out of the old drawing scene (the "-DrawingScreen-"
        // GameModeManager points at) the first time, minus the bits that only make sense in that scene: the save-to-sticker-list
        // and switch-game-mode scripts on its Save button, and its music. Delete the prefab to make it again.
        static GameObject EnsureOldDrawBoardPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(DrawBoardPrefabPath);
            if (existing != null) return existing;

            if (!File.Exists(OldDrawBoardScenePath))
            {
                Debug.LogWarning($"InkFlip: {OldDrawBoardScenePath} wasn't found, so the original draw board can't be copied for the easel.");
                return null;
            }
            EnsureFolder(Root + "/Prefabs");

            Scene old = EditorSceneManager.GetSceneByPath(OldDrawBoardScenePath);
            bool wasOpen = old.isLoaded;
            if (!wasOpen) old = EditorSceneManager.OpenScene(OldDrawBoardScenePath, OpenSceneMode.Additive);

            bool saved = false;
            foreach (GameObject sceneRoot in old.GetRootGameObjects())
            {
                var manager = sceneRoot.GetComponentInChildren<GameModeManager>(true);
                if (manager == null || manager.drawingScreen == null) continue;
                PrefabUtility.SaveAsPrefabAsset(manager.drawingScreen, DrawBoardPrefabPath);
                saved = true;
                break;
            }
            if (!wasOpen) EditorSceneManager.CloseScene(old, true);

            if (!saved)
            {
                Debug.LogWarning("InkFlip: couldn't find the original drawing screen (GameModeManager.drawingScreen) to copy for the easel.");
                return null;
            }

            GameObject contents = PrefabUtility.LoadPrefabContents(DrawBoardPrefabPath);
            try
            {
                foreach (var save in contents.GetComponentsInChildren<SaveDrawingButton>(true)) Object.DestroyImmediate(save);
                foreach (var mode in contents.GetComponentsInChildren<SetGameMode>(true)) Object.DestroyImmediate(mode);
                foreach (AudioSource audio in contents.GetComponentsInChildren<AudioSource>(true))
                {
                    if (audio != null && audio.gameObject.name == "DRAWING MUSIC") Object.DestroyImmediate(audio.gameObject);
                }
                PrefabUtility.SaveAsPrefabAsset(contents, DrawBoardPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            Debug.Log("InkFlip: made " + DrawBoardPrefabPath + " from the original draw board.");
            return AssetDatabase.LoadAssetAtPath<GameObject>(DrawBoardPrefabPath);
        }
    }
}
