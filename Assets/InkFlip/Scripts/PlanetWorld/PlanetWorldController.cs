using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkFlip
{
    // Takes the player from the planetarium into a planet's world and back.
    //
    // The world is its own scene (PlanetWorld), loaded on top of the planetarium scene while the player is there, so
    // the planetarium - and every planet's paint - is kept exactly as it was. While away, the institute is hidden and
    // the player is moved to the world's spawn point; Esc brings them back to where they stood.
    //
    // In a world everything is unlocked, including the Sculpt tool (build a 3D sculpture and drop it in the world) and the
    // Easel tool (the old draw board: draw a picture and place it). Pick them with Tab like any other tool. The glove can
    // move what you place. Everything placed is kept per planet, so each planet's world remembers what you made there.
    //
    // Runs before the first-person controller so its Esc press is used up before the mouse is released.
    [DefaultExecutionOrder(-200)]
    public class PlanetWorldController : MonoBehaviour
    {
        public static PlanetWorldController Instance { get; private set; }

        public PlanetariumGame planetarium;
        public FirstPersonController player;
        public Camera worldCamera;
        public SculptStudio sculpt;
        public EaselStudio easel;
        [Tooltip("Hidden while the player is in a planet's world (the institute).")]
        public GameObject[] hideWhileAway;
        [Tooltip("The institute's sun, switched off while away so it doesn't light the world.")]
        public Light mainSun;

        [Header("World")]
        public string worldSceneName = "PlanetWorld";
        [Tooltip("The world is moved this far from the origin so nothing left lying about the institute shows up in it.")]
        public Vector3 worldOffset = new Vector3(0f, 0f, 3000f);

        public bool InWorld => PlanetWorldSession.InWorld;
        public bool Busy { get; private set; }
        // where sculptures and drawings go for the planet being visited
        public Transform CurrentContent { get; private set; }

        PlanetWorld world;
        Vector3 returnPosition;
        Quaternion returnRotation;
        Transform contentRoot;
        Transform[] contents;
        GameObject hintObject;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            if (sculpt != null) sculpt.SculptureCreated += OnPlaced;
            if (easel != null) easel.DrawingPlaced += OnPlaced;
        }

        void OnDisable()
        {
            if (sculpt != null) sculpt.SculptureCreated -= OnPlaced;
            if (easel != null) easel.DrawingPlaced -= OnPlaced;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            BuildHint();
        }

        public void Enter(int planetIndex)
        {
            if (Busy || InWorld || planetarium == null || player == null) return;
            if (planetIndex < 0 || planetIndex >= planetarium.PlanetCount) return;
            StartCoroutine(EnterRoutine(planetIndex));
        }

        public void Exit()
        {
            if (Busy || !InWorld) return;
            StartCoroutine(ExitRoutine());
        }

        IEnumerator EnterRoutine(int index)
        {
            Busy = true;

            Scene scene = SceneManager.GetSceneByName(worldSceneName);
            if (!scene.isLoaded)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(worldSceneName, LoadSceneMode.Additive);
                if (load == null)
                {
                    Debug.LogError($"PlanetWorldController: couldn't load the '{worldSceneName}' scene. Run Tools > InkFlip > Set Up Planet Worlds " +
                                   "so it is built and added to the Build Settings.", this);
                    Busy = false;
                    yield break;
                }
                while (!load.isDone) yield return null;
                scene = SceneManager.GetSceneByName(worldSceneName);
            }

            world = FindWorld(scene);
            if (world == null)
            {
                Debug.LogError($"PlanetWorldController: the '{worldSceneName}' scene has no PlanetWorld component.", this);
                SceneManager.UnloadSceneAsync(scene);
                Busy = false;
                yield break;
            }
            world.transform.position = worldOffset;

            returnPosition = player.transform.position;
            returnRotation = player.transform.rotation;

            Paintable planet = planetarium.planets[index];
            Color average = planetarium.AverageColor(index);
            PlanetWorldSession.Begin(index, planet, average);

            // away from the institute, with every tool unlocked
            SetAway(true);
            Abilities.SetEverythingUnlocked(true);
            world.Begin(planet, average, worldCamera);
            ActivateContent(index);

            Transform spawn = world.spawn != null ? world.spawn : world.transform;
            Teleport(spawn.position, spawn.rotation);

            if (hintObject != null) hintObject.SetActive(true);
            Busy = false;
        }

        IEnumerator ExitRoutine()
        {
            Busy = true;

            if (hintObject != null) hintObject.SetActive(false);
            DeactivateContent();

            Scene scene = default;
            if (world != null)
            {
                scene = world.gameObject.scene;
                world.End();
            }

            SetAway(false);
            Abilities.SetEverythingUnlocked(false);
            Teleport(returnPosition, returnRotation);
            PlanetWorldSession.End();

            if (scene.IsValid() && scene.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null) while (!unload.isDone) yield return null;
            }
            world = null;
            Busy = false;
        }

        void Update()
        {
            if (!InWorld || Busy) return;

            bool studioOpen = (sculpt != null && sculpt.IsActive) || (easel != null && easel.IsActive);
            if (hintObject != null && hintObject.activeSelf == studioOpen) hintObject.SetActive(!studioOpen);
            if (studioOpen) return; // the studios use Esc themselves

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                FirstPersonController.ConsumeEscape();
                Exit();
                return;
            }
        }

        static PlanetWorld FindWorld(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<PlanetWorld>(true);
                if (found != null) return found;
            }
            return null;
        }

        void SetAway(bool away)
        {
            if (hideWhileAway != null)
            {
                foreach (GameObject hidden in hideWhileAway)
                {
                    if (hidden != null) hidden.SetActive(!away);
                }
            }
            if (mainSun != null) mainSun.enabled = !away;
        }

        void Teleport(Vector3 position, Quaternion rotation)
        {
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            // keep only the turn around the vertical axis: the camera pivot handles looking up and down
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            if (controller != null) controller.enabled = true;
        }

        void ActivateContent(int index)
        {
            if (contentRoot == null) contentRoot = new GameObject("PlanetWorldContent").transform;
            if (contents == null || contents.Length != planetarium.PlanetCount) contents = new Transform[planetarium.PlanetCount];

            for (int i = 0; i < contents.Length; i++)
            {
                if (contents[i] != null) contents[i].gameObject.SetActive(i == index);
            }
            if (contents[index] == null)
            {
                contents[index] = new GameObject("PlanetContent_" + (index + 1)).transform;
                contents[index].SetParent(contentRoot, false);
            }
            contents[index].gameObject.SetActive(true);
            CurrentContent = contents[index];
        }

        void DeactivateContent()
        {
            if (CurrentContent != null) CurrentContent.gameObject.SetActive(false);
            CurrentContent = null;
        }

        // a sculpture or drawing was placed: keep it with the planet it was made on
        void OnPlaced(GameObject placed)
        {
            if (!InWorld || CurrentContent == null || placed == null) return;
            placed.transform.SetParent(CurrentContent, true);
        }

        void BuildHint()
        {
            RectTransform canvas = HudFactory.CreateCanvas("PlanetWorldHUD", transform, 4);
            Text text = HudFactory.CreateText("Hint", canvas, "Tab: change tool     Sculpt / Easel: click to start     Esc: back to the planetarium", 26, TextAnchor.LowerLeft);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0f, 0f);
            text.rectTransform.pivot = new Vector2(0f, 0f);
            text.rectTransform.anchoredPosition = new Vector2(36f, 28f);
            text.rectTransform.sizeDelta = new Vector2(1100f, 44f);
            hintObject = canvas.gameObject;
            hintObject.SetActive(false);
        }
    }
}
