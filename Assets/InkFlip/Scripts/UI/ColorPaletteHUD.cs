using UnityEngine;
using UnityEngine.UI;

namespace InkFlip
{
    // Builds its own screen-space canvas at runtime: a hotbar of ink swatches along the
    // bottom of the screen (clickable when the cursor is free, e.g. in draw mode), the
    // selected ink's name, a crosshair tinted with the current ink, a tool list
    // (bottom-left) and the brush's paint-load bar. The crosshair, tool list and load bar
    // hide while in draw mode. Nothing to wire up besides the PaintColorSelector;
    // the ToolSwitcher and SelectionDrawMode are optional.
    public class ColorPaletteHUD : MonoBehaviour
    {
        public PaintColorSelector colors;
        public ToolSwitcher tools;
        public SelectionDrawMode drawMode;

        [Header("Layout")]
        public float swatchSize = 64f;
        public float swatchSpacing = 12f;
        public float selectedScale = 1.25f;
        public float bottomMargin = 36f;
        public float nameDisplaySeconds = 1.5f;

        RectTransform[] slots;
        Image[] slotRims;
        Image[] slotInks;
        Image[] crosshairParts;
        Text nameLabel;
        float nameTimer;

        RectTransform walkingOnlyGroup; // crosshair, tool list, brush load - hidden in draw mode
        Text[] toolNames;
        Text[] toolControls;
        GameObject loadBar;
        RectTransform loadFill;
        Image loadFillImage;
        PaintBrush activeBrush;
        const float LoadBarWidth = 70f;

        static readonly Color RimColor = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color SelectedRimColor = new Color(1f, 1f, 1f, 0.95f);

        void Start()
        {
            if (colors == null) colors = FindAnyObjectByType<PaintColorSelector>();
            if (colors == null)
            {
                Debug.LogError("ColorPaletteHUD needs a PaintColorSelector.", this);
                enabled = false;
                return;
            }
            if (tools == null) tools = FindAnyObjectByType<ToolSwitcher>();
            if (drawMode == null) drawMode = FindAnyObjectByType<SelectionDrawMode>();

            HudFactory.EnsureEventSystem();
            BuildCanvas();

            colors.SelectionChanged += OnSelectionChanged;
            colors.PaletteChanged += OnPaletteChanged;
            if (tools != null)
            {
                tools.ToolChanged += OnToolChanged;
                tools.ToolBlocked += OnToolBlocked;
            }
            if (drawMode != null) drawMode.ModeChanged += OnDrawModeChanged;
            Abilities.Changed += OnAbilitiesChanged;
            RoomZone.Completed += OnRoomCompleted;
            FinalGate.Unlocked += OnFinalGateUnlocked;
            Refresh(showName: true);
            RefreshTools(showName: false);
        }

        void OnDestroy()
        {
            if (colors != null)
            {
                colors.SelectionChanged -= OnSelectionChanged;
                colors.PaletteChanged -= OnPaletteChanged;
            }
            if (tools != null)
            {
                tools.ToolChanged -= OnToolChanged;
                tools.ToolBlocked -= OnToolBlocked;
            }
            if (drawMode != null) drawMode.ModeChanged -= OnDrawModeChanged;
            Abilities.Changed -= OnAbilitiesChanged;
            RoomZone.Completed -= OnRoomCompleted;
            FinalGate.Unlocked -= OnFinalGateUnlocked;
        }

        void Update()
        {
            if (nameLabel == null) return;
            nameTimer -= Time.deltaTime;
            Color c = nameLabel.color;
            c.a = Mathf.Clamp01(nameTimer / 0.4f);
            nameLabel.color = c;

            // brush paint load: only shown while it isn't full
            bool showLoad = activeBrush != null && activeBrush.Load < 0.999f;
            if (loadBar.activeSelf != showLoad) loadBar.SetActive(showLoad);
            if (showLoad) loadFill.sizeDelta = new Vector2(LoadBarWidth * activeBrush.Load, loadFill.sizeDelta.y);
        }

        void OnSelectionChanged(int index) => Refresh(showName: true);

        void OnPaletteChanged()
        {
            if (slotInks == null) return;
            for (int i = 0; i < slotInks.Length && i < colors.palette.Length; i++)
            {
                if (slotInks[i] != null) slotInks[i].color = colors.palette[i].color;
            }
        }

        void OnToolChanged(int index) => RefreshTools(showName: true);

        void OnAbilitiesChanged() => RefreshTools(showName: false);

        // the gate opens a moment before the room's own message arrives, so remember it and say both together
        bool gateJustOpened;

        void OnRoomCompleted(RoomZone zone)
        {
            string text = $"{zone.displayName} complete!  ({RoomZone.CountedComplete} / {RoomZone.CountedTotal})";
            if (gateJustOpened) text += "\nThe final area is open!";
            gateJustOpened = false;
            ShowToast(text);
        }

        void OnFinalGateUnlocked()
        {
            gateJustOpened = true;
            ShowToast("The final area is open!");
        }

        void OnToolBlocked(int index)
        {
            if (Abilities.IsLocked(tools.tools[index].requires))
            {
                Ability needed = tools.tools[index].requires;
                if (needed == Ability.Sculpt || needed == Ability.Easel)
                {
                    ShowToast($"The {tools.tools[index].name} works inside a planet's world\nColour every planet, then visit one");
                    return;
                }
                if (needed == Ability.PaintBrush || needed == Ability.Pencil)
                {
                    ShowToast($"You don't have the {tools.tools[index].name} yet\nCheck in with Penny at the desk");
                    return;
                }
                string hint = needed == Ability.InkBlaster ? "Mix 3 colours in the Candy Factory" : "Try the Glove Room";
                ShowToast($"You haven't earned the {tools.tools[index].name} yet\n{hint}");
                return;
            }

            RoomZone zone = Abilities.CurrentZone;
            string where = zone != null ? $"{zone.displayName} (allows: {Abilities.Current})" : "no room";
            ShowToast($"{tools.tools[index].name} isn't available in this room\n[{where}]");
        }

        // reuses the big name label in the middle of the screen
        void ShowToast(string text)
        {
            if (nameLabel == null) return;
            nameLabel.text = text;
            nameTimer = nameDisplaySeconds + 1f;
        }

        void OnDrawModeChanged(bool drawing)
        {
            walkingOnlyGroup.gameObject.SetActive(!drawing);
            if (!drawing) RefreshTools(showName: false);
        }

        void RefreshTools(bool showName)
        {
            if (tools == null || toolNames == null) return;

            for (int i = 0; i < toolNames.Length; i++)
            {
                bool allowed = tools.IsAllowed(i);
                bool active = allowed && !tools.HandsEmpty && i == tools.ActiveIndex;
                toolNames[i].text = ToolLabel(i, allowed);
                toolNames[i].color = !allowed ? new Color(1f, 0.6f, 0.6f, 0.3f) : active ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                toolNames[i].fontSize = active ? 30 : 22;
                toolControls[i].gameObject.SetActive(active);
            }

            GameObject root = tools.HandsEmpty ? null : tools.Active.root;
            activeBrush = root != null ? root.GetComponentInChildren<PaintBrush>(true) : null;

            if (showName && !tools.HandsEmpty)
            {
                nameLabel.text = tools.Active.name;
                nameTimer = nameDisplaySeconds;
            }
        }

        void Refresh(bool showName)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                bool selected = i == colors.SelectedIndex;
                slots[i].localScale = Vector3.one * (selected ? selectedScale : 1f);
                slotRims[i].color = selected ? SelectedRimColor : RimColor;
            }

            foreach (Image part in crosshairParts) part.color = colors.CurrentColor;
            loadFillImage.color = colors.CurrentColor;

            if (showName)
            {
                nameLabel.text = colors.Current.name;
                nameTimer = nameDisplaySeconds;
            }
        }

        void BuildCanvas()
        {
            RectTransform root = HudFactory.CreateCanvas("PaletteCanvas", transform, 10);

            // hotbar - each swatch is also a button for when the cursor is free
            int count = colors.palette.Length;
            slots = new RectTransform[count];
            slotRims = new Image[count];
            slotInks = new Image[count];
            float totalWidth = count * swatchSize + (count - 1) * swatchSpacing;

            for (int i = 0; i < count; i++)
            {
                Image rim = HudFactory.CreateImage($"Slot{i + 1}", root, HudFactory.Circle, RimColor, swatchSize + 10f);
                RectTransform slot = rim.rectTransform;
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0f);
                slot.anchoredPosition = new Vector2(-totalWidth * 0.5f + swatchSize * 0.5f + i * (swatchSize + swatchSpacing), bottomMargin + swatchSize * 0.5f);
                slots[i] = slot;
                slotRims[i] = rim;

                rim.raycastTarget = true;
                int index = i;
                var button = rim.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => colors.Select(index));

                slotInks[i] = HudFactory.CreateImage("Ink", slot, HudFactory.Circle, colors.palette[i].color, swatchSize - 4f);

                Text key = HudFactory.CreateText("Key", slot, (i + 1).ToString(), 18, TextAnchor.MiddleCenter);
                key.rectTransform.anchoredPosition = new Vector2(0f, -swatchSize * 0.5f - 14f);
            }

            // selected ink / tool name, above the hotbar
            nameLabel = HudFactory.CreateText("InkName", root, "", 28, TextAnchor.MiddleCenter);
            RectTransform nameRect = nameLabel.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 0f);
            nameRect.sizeDelta = new Vector2(400f, 40f);
            nameRect.anchoredPosition = new Vector2(0f, bottomMargin + swatchSize * selectedScale + 30f);

            walkingOnlyGroup = HudFactory.CreateGroup("WalkingOnly", root);

            // crosshair: a dot with four ticks
            crosshairParts = new Image[5];
            crosshairParts[0] = HudFactory.CreateImage("CrosshairDot", walkingOnlyGroup, HudFactory.Circle, Color.white, 8f);
            Vector2[] tickOffsets = { new Vector2(0, 16), new Vector2(0, -16), new Vector2(16, 0), new Vector2(-16, 0) };
            for (int i = 0; i < 4; i++)
            {
                Image tick = HudFactory.CreateImage("CrosshairTick", walkingOnlyGroup, null, Color.white, 0f);
                bool vertical = tickOffsets[i].x == 0f;
                tick.rectTransform.sizeDelta = vertical ? new Vector2(3f, 10f) : new Vector2(10f, 3f);
                tick.rectTransform.anchoredPosition = tickOffsets[i];
                crosshairParts[i + 1] = tick;
            }
            foreach (Image part in crosshairParts)
            {
                var outline = part.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            }

            // brush paint-load bar, just under the crosshair
            Image barBack = HudFactory.CreateImage("BrushLoad", walkingOnlyGroup, null, new Color(0f, 0f, 0f, 0.5f), 0f);
            barBack.rectTransform.sizeDelta = new Vector2(LoadBarWidth + 4f, 10f);
            barBack.rectTransform.anchoredPosition = new Vector2(0f, -36f);
            loadFillImage = HudFactory.CreateImage("Fill", barBack.rectTransform, null, Color.white, 0f);
            loadFill = loadFillImage.rectTransform;
            loadFill.anchorMin = loadFill.anchorMax = new Vector2(0f, 0.5f);
            loadFill.pivot = new Vector2(0f, 0.5f);
            loadFill.anchoredPosition = new Vector2(2f, 0f);
            loadFill.sizeDelta = new Vector2(LoadBarWidth, 6f);
            loadBar = barBack.gameObject;
            loadBar.SetActive(false);

            BuildToolList(walkingOnlyGroup);
        }

        // bottom-left: every tool, the active one large + its controls, and how to switch
        void BuildToolList(RectTransform root)
        {
            if (tools == null || tools.tools == null) return;

            int count = tools.tools.Length;
            toolNames = new Text[count];
            toolControls = new Text[count];

            Text switchHint = HudFactory.CreateText("SwitchHint", root, "Tab / Middle Mouse: next tool", 18, TextAnchor.LowerLeft);
            PlaceBottomLeft(switchHint.rectTransform, 40f, 420f);

            float y = 40f + 34f;
            for (int i = count - 1; i >= 0; i--)
            {
                Text controls = HudFactory.CreateText("Controls", root, tools.tools[i].controls, 18, TextAnchor.LowerLeft);
                controls.fontStyle = FontStyle.Normal;
                PlaceBottomLeft(controls.rectTransform, y, 420f);
                toolControls[i] = controls;

                Text toolName = HudFactory.CreateText("Tool", root, ToolLabel(i, tools.IsAllowed(i)), 22, TextAnchor.LowerLeft);
                PlaceBottomLeft(toolName.rectTransform, y + 24f, 420f);
                toolNames[i] = toolName;

                y += 72f;
            }
        }

        string ToolLabel(int index, bool allowed)
        {
            string key = tools.KeyLabel(index);
            string label = key.Length > 0 ? $"[{key}]  {tools.tools[index].name}" : tools.tools[index].name;
            return allowed ? label : label + "  (locked)";
        }

        static void PlaceBottomLeft(RectTransform rect, float y, float width)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(width, 36f);
            rect.anchoredPosition = new Vector2(36f, y);
        }
    }
}
