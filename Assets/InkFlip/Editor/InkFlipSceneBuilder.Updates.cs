using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkFlip.EditorTools
{
    // Brings an already-built Paint Test Room scene up to date with changes made to the builder since, without
    // rebuilding it (so hand edits are kept). Safe to run more than once. Also run by Tools > InkFlip > Set Up Planet Worlds.
    //   - Smudge and Mitten are removed
    //   - paint mixing is a little harder (the Hand Mix match distance comes down to 20)
    //   - Squiggle moves on to the nanobot conversation once the wall panel has powered the room
    public static partial class InkFlipSceneBuilder
    {
        const float HandMixMatchDeltaE = 20f;

        [MenuItem("Tools/InkFlip/Apply Latest Changes To Open Scene")]
        static void ApplySceneUpdatesFromMenu()
        {
            Debug.Log(ApplySceneUpdates() ? "InkFlip: the open scene is up to date." : "InkFlip: nothing to change in the open scene.");
        }

        static bool ApplySceneUpdates()
        {
            bool changed = false;

            // characters that were removed
            foreach (NPCTalker talker in Object.FindObjectsByType<NPCTalker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (talker.npc == null || (talker.npc.npcName != "Smudge" && talker.npc.npcName != "Mitten")) continue;
                Object.DestroyImmediate(talker.gameObject);
                changed = true;
            }

            // harder paint mixing
            foreach (HandMixGame game in Object.FindObjectsByType<HandMixGame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (game.matchDeltaE <= HandMixMatchDeltaE) continue;
                game.matchDeltaE = HandMixMatchDeltaE;
                EditorUtility.SetDirty(game);
                changed = true;
            }

            // Squiggle's second conversation
            foreach (LineTracePuzzle puzzle in Object.FindObjectsByType<LineTracePuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (puzzle.GetComponent<ConversationAfterPower>() != null) continue;
                puzzle.gameObject.AddComponent<ConversationAfterPower>().puzzle = puzzle;
                changed = true;
            }

            if (changed)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
            }
            return changed;
        }
    }
}
