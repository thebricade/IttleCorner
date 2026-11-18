using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkFlip.EditorTools
{
    // The opening screen (IntroScreen): where the player is, who to check in with, and the controls.
    public static partial class InkFlipSceneBuilder
    {
        [MenuItem("Tools/InkFlip/Add Intro Screen To Scene")]
        static void AddIntroScreenFromMenu()
        {
            Selection.activeGameObject = AddIntroScreen().gameObject;
        }

        // adds the intro to the open scene unless it's already there (an existing one keeps its wording)
        static IntroScreen AddIntroScreen()
        {
            var existing = Object.FindAnyObjectByType<IntroScreen>();
            if (existing != null) return existing;

            var intro = new GameObject("IntroScreen").AddComponent<IntroScreen>();
            intro.player = Object.FindAnyObjectByType<FirstPersonController>();
            intro.tools = Object.FindAnyObjectByType<ToolSwitcher>();
            EditorSceneManager.MarkSceneDirty(intro.gameObject.scene);
            return intro;
        }
    }
}
