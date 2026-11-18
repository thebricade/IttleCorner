using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkFlip
{
    // The easel: the original Ittle Corner draw board (its brushes, watercolours, glitter, eraser and colours),
    // brought into the planet worlds. Draw a picture, then press Place: it is cut out and put in the world in front of
    // you - standing up like a cut-out, or lying flat on the ground like a plan of the land. The glove can pick a placed
    // picture up and move it.
    //
    // Pick the Easel tool (Tab) and click to open it. Esc throws the picture away.
    //
    // The draw board itself is the OldDrawBoard prefab (made from the original scene by Tools > InkFlip > Set Up Planet
    // Worlds); this script only opens it, collects the finished drawing and places it.
    public class EaselStudio : MonoBehaviour
    {
        public FirstPersonController player;
        public ToolSwitcher tools;
        public Camera worldCamera;
        [Tooltip("The original draw board (OldDrawBoard.prefab).")]
        public GameObject boardPrefab;

        [Header("Placing")]
        [Tooltip("Height of a standing picture, in metres.")]
        public float standingSize = 1.6f;
        [Tooltip("Width of a picture lying flat on the ground, in metres.")]
        public float flatSize = 3f;
        public float placeReach = 8f;

        public bool IsActive { get; private set; }

        // fired with the new object once a picture is placed
        public event Action<GameObject> DrawingPlaced;

        GameObject board;
        DrawingPad pad;
        GameObject extrasRoot;
        Text placeModeText;
        Text messageText;
        bool lyingFlat;
        float messageTimer;

        void Resolve()
        {
            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (tools == null) tools = FindAnyObjectByType<ToolSwitcher>();
            if (worldCamera == null) worldCamera = Camera.main;
        }

        public void Open()
        {
            Resolve();
            if (IsActive || worldCamera == null || !Abilities.Can(Ability.Easel)) return;
            if (!BuildBoard()) return;

            lyingFlat = false;
            RefreshModeText();
            messageText.text = "";

            IsActive = true;
            board.SetActive(true); // the draw board clears itself whenever it is switched on
            extrasRoot.SetActive(true);
            if (player != null) player.enabled = false;
            if (tools != null) tools.enabled = false;
            FirstPersonController.SetCursorCaptured(false);
        }

        // place = true keeps the drawing; false throws it away
        public void Close(bool place)
        {
            if (!IsActive) return;

            GameObject placed = null;
            if (place)
            {
                Texture2D drawing = TakeDrawing();
                if (drawing == null)
                {
                    Say("Draw something first!");
                    return;
                }
                placed = CreateDrawing(drawing);
            }

            IsActive = false;
            board.SetActive(false);
            extrasRoot.SetActive(false);
            if (player != null) player.enabled = true;
            if (tools != null) tools.enabled = true;
            FirstPersonController.SetCursorCaptured(true);

            if (placed != null) DrawingPlaced?.Invoke(placed);
        }

        void Update()
        {
            if (!IsActive) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                FirstPersonController.ConsumeEscape();
                Close(false);
                return;
            }

            if (messageTimer > 0f)
            {
                messageTimer -= Time.unscaledDeltaTime;
                if (messageTimer <= 0f) messageText.text = "";
            }
        }

        // ---- the finished drawing ----

        // the drawing cropped to what was drawn, or null if the board is empty
        Texture2D TakeDrawing()
        {
            Texture2D copy = pad.GetCurrentTextureCopy();
            bool anyInk = false;
            foreach (Color pixel in copy.GetPixels())
            {
                if (pixel.a > 0.01f)
                {
                    anyInk = true;
                    break;
                }
            }
            if (!anyInk)
            {
                Destroy(copy);
                return null;
            }

            Texture2D cropped = pad.CropToContent(copy);
            if (cropped != copy) Destroy(copy);
            return cropped;
        }

        GameObject CreateDrawing(Texture2D drawing)
        {
            drawing.filterMode = FilterMode.Bilinear;
            drawing.wrapMode = TextureWrapMode.Clamp;

            float target = lyingFlat ? flatSize : standingSize;
            float pixelsPerUnit = Mathf.Max(drawing.width, drawing.height) / target;
            Vector2 pivot = lyingFlat ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            Sprite sprite = Sprite.Create(drawing, new Rect(0, 0, drawing.width, drawing.height), pivot, pixelsPerUnit);

            Transform view = worldCamera.transform;
            Vector3 point = FindGround(view);

            var picture = new GameObject("EaselDrawing");
            picture.AddComponent<SpriteRenderer>().sprite = sprite;

            var box = picture.AddComponent<BoxCollider>();
            box.center = sprite.bounds.center;
            if (lyingFlat)
            {
                // faces up, with the top of the picture pointing away from the player
                picture.transform.SetPositionAndRotation(point + Vector3.up * 0.03f, Quaternion.Euler(90f, view.eulerAngles.y, 0f));
                box.size = new Vector3(sprite.bounds.size.x, sprite.bounds.size.y, 0.06f);
            }
            else
            {
                picture.transform.position = point;
                picture.AddComponent<Billboard>();
                box.size = new Vector3(sprite.bounds.size.x, sprite.bounds.size.y, 0.1f);
            }

            // the glove can pick it up, move it and resize it, like any other grabbable
            picture.AddComponent<Grabbable>();
            return picture;
        }

        // where the player is looking, dropped down onto the ground
        Vector3 FindGround(Transform view)
        {
            Vector3 point;
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, placeReach)) point = hit.point;
            else point = view.position + view.forward * (placeReach * 0.5f);

            if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 30f)) point = ground.point;
            return point;
        }

        // ---- screen ----

        bool BuildBoard()
        {
            if (board != null) return true;
            if (boardPrefab == null)
            {
                Debug.LogError("EaselStudio: no draw board assigned. Run Tools > InkFlip > Set Up Planet Worlds.", this);
                return false;
            }

            HudFactory.EnsureEventSystem();
            board = Instantiate(boardPrefab, transform);
            board.name = "EaselDrawBoard";
            board.SetActive(false);

            pad = board.GetComponentInChildren<DrawingPad>(true);
            if (pad == null)
            {
                Debug.LogError("EaselStudio: the draw board prefab has no DrawingPad.", this);
                Destroy(board);
                board = null;
                return false;
            }

            // draw above the rest of the HUD
            foreach (Canvas canvas in board.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.isRootCanvas) canvas.sortingOrder = 50;
            }

            // the board's Save button becomes Place
            foreach (Button button in board.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "SaveButton") continue;
                button.onClick.AddListener(() => Close(true));
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = "Place";
                break;
            }

            BuildExtras();
            return true;
        }

        // a few things the original board doesn't have: choose how the picture is placed, plus hints
        void BuildExtras()
        {
            RectTransform canvas = HudFactory.CreateCanvas("EaselExtras", transform, 60);
            extrasRoot = canvas.gameObject;

            Button toggle = HudFactory.CreateButton("PlaceMode", canvas, "", new Vector2(360f, 56f), () =>
            {
                lyingFlat = !lyingFlat;
                RefreshModeText();
            }, out Image _, out placeModeText);
            RectTransform toggleRect = toggle.GetComponent<RectTransform>();
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 0f);
            toggleRect.anchoredPosition = new Vector2(0f, 150f);

            messageText = HudFactory.CreateText("Message", canvas, "", 30, TextAnchor.MiddleCenter);
            messageText.rectTransform.anchorMin = messageText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            messageText.rectTransform.anchoredPosition = new Vector2(0f, 90f);
            messageText.rectTransform.sizeDelta = new Vector2(900f, 50f);

            Text hint = HudFactory.CreateText("Hint", canvas, "Draw with the mouse.   Place: put the picture in the world.   Esc: cancel", 24, TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            hint.rectTransform.sizeDelta = new Vector2(1200f, 40f);

            extrasRoot.SetActive(false);
        }

        void RefreshModeText()
        {
            if (placeModeText != null) placeModeText.text = lyingFlat ? "Place: lying flat" : "Place: standing up";
        }

        void Say(string message)
        {
            if (messageText == null) return;
            messageText.text = message;
            messageTimer = 3f;
        }
    }
}
