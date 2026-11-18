using UnityEngine;
using UnityEngine.InputSystem;

namespace InkFlip
{
    // The Sculpt and Easel tools. Put this on the tool's viewmodel (the object the ToolSwitcher shows while the tool is
    // held): click with the tool in hand to open its studio. Pick the tool with Tab (or its direct key) like any other.
    public class StudioTool : MonoBehaviour
    {
        public enum Kind { Sculpt, Easel }

        public Kind kind;
        public SculptStudio sculpt;
        public EaselStudio easel;

        bool waitForRelease;

        void OnEnable()
        {
            // switching to the tool with a button held shouldn't open it straight away
            waitForRelease = true;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool held = (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.rightTrigger.isPressed);
            bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame);

            if (!FirstPersonController.InputCaptured)
            {
                waitForRelease = true; // the click that captures the mouse shouldn't open the studio
                return;
            }
            if (waitForRelease)
            {
                if (!held) waitForRelease = false;
                return;
            }
            if (!pressed) return;

            if (kind == Kind.Sculpt && sculpt != null) sculpt.Open();
            else if (kind == Kind.Easel && easel != null) easel.Open();
        }
    }
}
