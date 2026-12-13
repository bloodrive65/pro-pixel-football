using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

namespace ProPixelFootball
{
    public enum InputDevice { Keyboard, PlayStation, Xbox, Switch }

    /// <summary>
    /// Menu input. Every button fires on the PRESS, in the same frame (no waiting for release, no
    /// double presses). Holding a direction scrolls: one step right away, then repeats after a short delay.
    /// </summary>
    public class MenuInput
    {
        public const float RepeatDelay = 0.26f, RepeatRate = 0.065f;
        const float StickOn = 0.5f, StickOff = 0.35f;   // hysteresis so a resting stick never jitters

        public bool Up, Down, Left, Right, Confirm, Back, Action, Action2, PagePrev, PageNext, Start;
        /// <summary>True on the frame any button or key is pressed.</summary>
        public bool Any;
        public InputDevice Device { get; private set; } = InputDevice.Keyboard;

        public MenuInput()
        {
            // a pad that is already plugged in sets the icons from the first frame (PlayStation unless it is clearly Xbox or Switch)
            var pad = Gamepad.current;
            if (pad != null) Device = PadKind(pad);
        }

        static InputDevice PadKind(Gamepad pad)
        {
            if (pad is XInputController) return InputDevice.Xbox;
            if (pad is SwitchProControllerHID) return InputDevice.Switch;
            return InputDevice.PlayStation;   // DualShock / DualSense and unknown pads
        }

        /// <summary>Forces which button icons are shown (used for previews and tests).</summary>
        public void SetDevice(InputDevice device) { Device = device; }

        /// <summary>Clears every press (a screen can call this after handling a button so nothing else reacts to it).</summary>
        public void Consume() { Up = Down = Left = Right = Confirm = Back = Action = Action2 = PagePrev = PageNext = Start = Any = false; }

        Vector2Int heldDir;
        float heldTime, nextRepeat;

        public void Poll()
        {
            Up = Down = Left = Right = Confirm = Back = Action = Action2 = PagePrev = PageNext = Start = Any = false;
            var kb = Keyboard.current;
            Vector2Int dir = Vector2Int.zero;

            if (kb != null)
            {
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) dir.y += 1;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) dir.y -= 1;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir.x -= 1;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir.x += 1;
                Confirm |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                Back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                Action |= kb.rKey.wasPressedThisFrame;
                Action2 |= kb.tKey.wasPressedThisFrame;
                PagePrev |= kb.qKey.wasPressedThisFrame;
                PageNext |= kb.eKey.wasPressedThisFrame;
                Start |= kb.pKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame;
                if (kb.anyKey.wasPressedThisFrame) { Device = InputDevice.Keyboard; Any = true; }
            }

            var pads = Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                Vector2 stick = pad.leftStick.ReadValue();
                Vector2 dpad = pad.dpad.ReadValue();
                bool padUsed = false;
                if (dpad.y > 0.5f) { dir.y += 1; padUsed = true; }
                if (dpad.y < -0.5f) { dir.y -= 1; padUsed = true; }
                if (dpad.x < -0.5f) { dir.x -= 1; padUsed = true; }
                if (dpad.x > 0.5f) { dir.x += 1; padUsed = true; }
                // stick: dominant axis only, with hysteresis (keeps a held direction until the stick really returns)
                float th = heldDir != Vector2Int.zero ? StickOff : StickOn;
                if (stick.magnitude > th)
                {
                    if (Mathf.Abs(stick.y) >= Mathf.Abs(stick.x)) dir.y += stick.y > 0 ? 1 : -1;
                    else dir.x += stick.x > 0 ? 1 : -1;
                    padUsed = true;
                }
                bool c = pad.buttonSouth.wasPressedThisFrame, b = pad.buttonEast.wasPressedThisFrame;
                bool a = pad.buttonWest.wasPressedThisFrame, a2 = pad.buttonNorth.wasPressedThisFrame;
                bool lp = pad.leftShoulder.wasPressedThisFrame, rp = pad.rightShoulder.wasPressedThisFrame;
                bool st = pad.startButton.wasPressedThisFrame;
                Confirm |= c; Back |= b; Action |= a; Action2 |= a2; PagePrev |= lp; PageNext |= rp; Start |= st;
                if (c || b || a || a2 || lp || rp || st) { Any = true; padUsed = true; }
                if (padUsed) Device = PadKind(pad);
            }

            dir.x = Mathf.Clamp(dir.x, -1, 1);
            dir.y = Mathf.Clamp(dir.y, -1, 1);
            if (dir.y != 0) dir.x = 0; // one direction at a time

            bool fire = false;
            if (dir != heldDir)
            {
                heldDir = dir;
                heldTime = 0f;
                nextRepeat = RepeatDelay;
                fire = dir != Vector2Int.zero;
            }
            else if (dir != Vector2Int.zero)
            {
                heldTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);   // a slow frame (scene load) never fires a burst
                if (heldTime >= nextRepeat) { fire = true; nextRepeat += RepeatRate; }
            }
            if (fire)
            {
                Up = dir.y > 0; Down = dir.y < 0; Left = dir.x < 0; Right = dir.x > 0;
            }
        }

        /// <summary>Button names for the on-screen prompts.</summary>
        public string Name(string action)
        {
            switch (Device)
            {
                case InputDevice.PlayStation:
                    return action switch { "Confirm" => "Cross", "Back" => "Circle", "Action" => "Square", "Action2" => "Triangle", "Pages" => "L1 / R1", "PagePrev" => "L1", "PageNext" => "R1", "Start" => "Options", _ => action };
                case InputDevice.Xbox:
                    return action switch { "Confirm" => "A", "Back" => "B", "Action" => "X", "Action2" => "Y", "Pages" => "LB / RB", "PagePrev" => "LB", "PageNext" => "RB", "Start" => "Menu", _ => action };
                case InputDevice.Switch:
                    return action switch { "Confirm" => "B", "Back" => "A", "Action" => "Y", "Action2" => "X", "Pages" => "L / R", "PagePrev" => "L", "PageNext" => "R", "Start" => "+", _ => action };
                default:
                    return action switch { "Confirm" => "Enter", "Back" => "Esc", "Action" => "R", "Action2" => "T", "Pages" => "Q / E", "PagePrev" => "Q", "PageNext" => "E", "Start" => "P", _ => action };
            }
        }
    }
}
