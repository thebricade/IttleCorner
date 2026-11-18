using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkFlip
{
    // The opening screen: tells the player where they are (the Superhero Institute), what to do first (check in with the
    // secretary) and how to play. It shows when the game starts and the player is frozen until they press the button,
    // Space or Enter. Press H at any time to read the controls again.
    //
    // The whole screen is built in code. Edit the texts below (in the inspector or here) to change the wording.
    public class IntroScreen : MonoBehaviour
    {
        public FirstPersonController player;
        public ToolSwitcher tools;
        public bool showOnStart = true;
        public Key helpKey = Key.H;

        [Header("Words")]
        public string title = "SUPERHERO INSTITUTE";
        [TextArea(4, 12)]
        public string welcome =
            "You've just walked through the doors of the <b>Superhero Institute</b>, where everybody learns to use their powers.\n\n" +
            "Your first stop is the reception desk. <b>Check in with the secretary, Penny</b>. Once she has signed you in, every door " +
            "in the hall opens and your training can begin.\n\n" +
            "Finish the challenge in each room and the elevator will take you up to the planetarium.";
        [TextArea(8, 20)]
        public string controls =
            "<color=#FFD166>W A S D</color>   Move\n" +
            "<color=#FFD166>Mouse</color>   Look around\n" +
            "<color=#FFD166>Shift</color>   Sprint\n" +
            "<color=#FFD166>Space</color>   Jump\n" +
            "<color=#FFD166>F</color>   Talk (look at someone close by)\n" +
            "<color=#FFD166>Left click</color>   Use your tool\n" +
            "<color=#FFD166>Tab</color>   Next tool  (or Z X C V)\n" +
            "<color=#FFD166>Q / E / Wheel</color>   Change colour\n" +
            "<color=#FFD166>Pencil</color>   Click an object to draw on it\n" +
            "<color=#FFD166>Esc</color>   Free the mouse  (click to return)\n" +
            "<color=#FFD166>H</color>   Show this again";

        public bool IsOpen { get; private set; }

        GameObject root;
        GameObject reminder;
        bool pendingShow;

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (tools == null) tools = FindAnyObjectByType<ToolSwitcher>();
            Build();
            // wait a frame so the player controller has finished its own start-up (it captures the mouse)
            pendingShow = showOnStart;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (pendingShow)
            {
                pendingShow = false;
                Open();
                return;
            }

            if (IsOpen)
            {
                if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) Close();
                return;
            }

            // reopen with H, but only while the player is free to move (not in a studio or a conversation)
            if (keyboard != null && keyboard[helpKey].wasPressedThisFrame && player != null && player.enabled && FirstPersonController.InputCaptured)
            {
                Open();
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            root.SetActive(true);
            reminder.SetActive(false);
            if (player != null) player.enabled = false;
            if (tools != null) tools.enabled = false;
            FirstPersonController.SetCursorCaptured(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.SetActive(false);
            reminder.SetActive(true);
            if (player != null) player.enabled = true;
            if (tools != null) tools.enabled = true;
            FirstPersonController.SetCursorCaptured(true);
        }

        void Build()
        {
            HudFactory.EnsureEventSystem();
            RectTransform canvas = HudFactory.CreateCanvas("IntroUI", transform, 80);

            // a small reminder in the corner once the screen is closed
            Text hint = HudFactory.CreateText("HelpReminder", canvas, helpKey + ": controls", 22, TextAnchor.LowerRight);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            hint.rectTransform.pivot = new Vector2(1f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(-30f, 24f);
            hint.rectTransform.sizeDelta = new Vector2(300f, 36f);
            hint.color = new Color(1f, 1f, 1f, 0.6f);
            reminder = hint.gameObject;

            root = HudFactory.CreateGroup("Intro", canvas).gameObject;

            Image backdrop = HudFactory.CreateImage("Backdrop", root.transform, null, new Color(0.04f, 0.05f, 0.1f, 0.88f), 0f);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true; // stops clicks reaching anything behind

            Image panel = HudFactory.CreateImage("Panel", root.transform, null, new Color(0.13f, 0.15f, 0.25f, 0.98f), 0f);
            panel.rectTransform.sizeDelta = new Vector2(1560f, 860f);

            Text heading = HudFactory.CreateText("Title", panel.transform, title, 64, TextAnchor.MiddleCenter);
            heading.color = new Color(1f, 0.35f, 0.62f);
            heading.rectTransform.anchoredPosition = new Vector2(0f, 340f);
            heading.rectTransform.sizeDelta = new Vector2(1400f, 90f);

            Text welcomeHeading = HudFactory.CreateText("WelcomeHeading", panel.transform, "WELCOME", 34, TextAnchor.MiddleLeft);
            welcomeHeading.color = new Color(0.55f, 0.85f, 1f);
            welcomeHeading.rectTransform.anchoredPosition = new Vector2(-400f, 250f);
            welcomeHeading.rectTransform.sizeDelta = new Vector2(660f, 50f);

            Text welcomeText = HudFactory.CreateText("Welcome", panel.transform, welcome, 29, TextAnchor.UpperLeft);
            welcomeText.verticalOverflow = VerticalWrapMode.Overflow;
            welcomeText.rectTransform.anchoredPosition = new Vector2(-400f, 20f);
            welcomeText.rectTransform.sizeDelta = new Vector2(660f, 440f);

            Text controlsHeading = HudFactory.CreateText("ControlsHeading", panel.transform, "HOW TO PLAY", 34, TextAnchor.MiddleLeft);
            controlsHeading.color = new Color(0.55f, 0.85f, 1f);
            controlsHeading.rectTransform.anchoredPosition = new Vector2(400f, 250f);
            controlsHeading.rectTransform.sizeDelta = new Vector2(660f, 50f);

            Text controlsText = HudFactory.CreateText("Controls", panel.transform, controls, 27, TextAnchor.UpperLeft);
            controlsText.verticalOverflow = VerticalWrapMode.Overflow;
            controlsText.lineSpacing = 1.15f;
            controlsText.rectTransform.anchoredPosition = new Vector2(400f, 30f);
            controlsText.rectTransform.sizeDelta = new Vector2(660f, 460f);

            Button start = HudFactory.CreateButton("Start", panel.transform, "Let's go!   (Space)", new Vector2(420f, 76f), Close, out Image startBackground, out Text startLabel);
            startBackground.color = new Color(0.2f, 0.62f, 0.38f, 0.98f);
            startLabel.fontSize = 30;
            start.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -360f);

            root.SetActive(false);
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
