using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;

namespace ProPixelFootball
{
    public enum InputDevice { Keyboard, PlayStation, Xbox, Switch }

    /// <summary>
    /// Menu input. Every button fires on the PRESS, in the same frame (no waiting for release, no
    /// double presses). Holding a direction scrolls: one step right away, then repeats after a short delay.
    /// </summary>
    public class MenuInput
    {
        public const float RepeatDelay = 0.3f, RepeatRate = 0.06f;

        public bool Up, Down, Left, Right, Confirm, Back, Action, Action2, PagePrev, PageNext, Start;
        /// <summary>True on the frame any button or key is pressed.</summary>
        public bool Any;
        public InputDevice Device { get; private set; } = InputDevice.Keyboard;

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
            var pad = Gamepad.current;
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

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                Vector2 dpad = pad.dpad.ReadValue();
                bool padUsed = false;
                if (dpad.y > 0.5f || stick.y > 0.6f) { dir.y += 1; padUsed = true; }
                if (dpad.y < -0.5f || stick.y < -0.6f) { dir.y -= 1; padUsed = true; }
                if (dpad.x < -0.5f || stick.x < -0.6f) { dir.x -= 1; padUsed = true; }
                if (dpad.x > 0.5f || stick.x > 0.6f) { dir.x += 1; padUsed = true; }
                if (pad.buttonSouth.wasPressedThisFrame) { Confirm = true; padUsed = true; }
                if (pad.buttonEast.wasPressedThisFrame) { Back = true; padUsed = true; }
                if (pad.buttonWest.wasPressedThisFrame) { Action = true; padUsed = true; }
                if (pad.buttonNorth.wasPressedThisFrame) { Action2 = true; padUsed = true; }
                if (pad.leftShoulder.wasPressedThisFrame) { PagePrev = true; padUsed = true; }
                if (pad.rightShoulder.wasPressedThisFrame) { PageNext = true; padUsed = true; }
                if (pad.startButton.wasPressedThisFrame) { Start = true; padUsed = true; }
                if (Confirm || Back || Action || Action2 || PagePrev || PageNext || Start) Any = true;
                if (padUsed) Device = pad is DualShockGamepad ? InputDevice.PlayStation : pad is SwitchProControllerHID ? InputDevice.Switch : InputDevice.Xbox;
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
                heldTime += Time.unscaledDeltaTime;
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
