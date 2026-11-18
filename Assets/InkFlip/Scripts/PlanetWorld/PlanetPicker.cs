using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkFlip
{
    // Once every planet has its own colour, the planets can be visited: look at one and press E to go to its world.
    public class PlanetPicker : MonoBehaviour
    {
        public PlanetariumGame game;
        public PlanetWorldController controller;
        public Camera aimCamera;
        public float reach = 14f;
        public Key enterKey = Key.E;

        Text prompt;
        int hovered = -1;

        void Awake()
        {
            RectTransform canvas = HudFactory.CreateCanvas("PlanetPickerUI", transform, 6);
            prompt = HudFactory.CreateText("Prompt", canvas, "", 34, TextAnchor.MiddleCenter);
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, -220f);
            prompt.rectTransform.sizeDelta = new Vector2(1400f, 60f);
            prompt.enabled = false;
        }

        void Update()
        {
            bool available = game != null && controller != null && game.Solved && !controller.InWorld && !controller.Busy
                             && game.zone != null && game.zone.PlayerInside && FirstPersonController.InputCaptured;
            hovered = available ? FindPlanetInSight() : -1;

            if (!available)
            {
                prompt.enabled = false;
                return;
            }

            prompt.enabled = true;
            prompt.text = hovered >= 0
                ? $"Press {enterKey} to visit planet {hovered + 1}"
                : "Every planet is coloured! Look at one and press " + enterKey + " to visit it.";

            Keyboard keyboard = Keyboard.current;
            bool pressed = keyboard != null && keyboard[enterKey].wasPressedThisFrame;
            pressed |= Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
            if (pressed && hovered >= 0) controller.Enter(hovered);
        }

        int FindPlanetInSight()
        {
            if (aimCamera == null) return -1;
            Transform view = aimCamera.transform;
            if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, reach)) return -1;

            var planet = hit.collider.GetComponentInParent<Paintable>();
            return planet != null ? Array.IndexOf(game.planets, planet) : -1;
        }
    }
}
