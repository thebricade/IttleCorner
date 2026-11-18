using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkFlip.EditorTools
{
    // The CheatShortcuts object: the switch for the keyboard cheats (K finishes a room, and so on). Off by default.
    public static partial class InkFlipSceneBuilder
    {
        [MenuItem("Tools/InkFlip/Add Cheat Shortcuts Switch To Scene")]
        static void AddCheatShortcutsFromMenu()
        {
            Selection.activeGameObject = AddCheatShortcuts().gameObject;
        }

        // adds the switch to the open scene unless it's already there (an existing one keeps its setting)
        static CheatShortcuts AddCheatShortcuts()
        {
            var existing = Object.FindAnyObjectByType<CheatShortcuts>();
            if (existing != null) return existing;

            var cheats = new GameObject("CheatShortcuts").AddComponent<CheatShortcuts>();
            cheats.cheatsEnabled = false;
            EditorSceneManager.MarkSceneDirty(cheats.gameObject.scene);
            return cheats;
        }
    }
}
