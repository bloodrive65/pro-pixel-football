using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.UI;

namespace ProPixelFootball
{
    /// <summary>
    /// Look-around camera for the practice field. Works with PlayStation, Xbox and Switch
    /// controllers and with keyboard. Every action fires on the button press (no delay, one press = one action).
    ///
    /// Controller: Left stick / D-pad = move, L1 / R1 = zoom, Triangle (Y) = jump to next spot,
    ///             Options (Menu) = back to midfield, hold R2 = move faster.
    /// Keyboard:   WASD / arrows = move, Q / E = zoom, Tab = jump, R = midfield, hold Shift = faster.
    /// </summary>
    [RequireComponent(typeof(PixelScreen))]
    public class FieldCameraController : MonoBehaviour
    {
        public float MoveSpeed = 30f;        // yards per second
        public float FastMultiplier = 2.5f;
        public float StickDeadZone = 0.2f;

        enum Device { Keyboard, PlayStation, Xbox, Switch }

        static readonly Vector2[] JumpSpots =
        {
            new Vector2(0, 0),     // midfield
            new Vector2(-48, 0),   // left goal line
            new Vector2(48, 0),    // right goal line
        };
        static readonly string[] JumpNames = { "Midfield", "Left end zone", "Right end zone" };

        PixelScreen screen;
        Vector3 position;           // un-snapped camera position
        int jumpIndex;
        Device lastDevice = Device.Keyboard;
        Text promptText, infoText;

        void Start()
        {
            screen = GetComponent<PixelScreen>();
            position = new Vector3(0, 0, transform.position.z);
            BuildHud();
            Apply();
        }

        void Update()
        {
            DetectDevice();

            var kb = Keyboard.current;
            var pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            bool fast = false, zoomIn = false, zoomOut = false, jump = false, reset = false;

            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                fast |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                zoomIn |= kb.qKey.wasPressedThisFrame;
                zoomOut |= kb.eKey.wasPressedThisFrame;
                jump |= kb.tabKey.wasPressedThisFrame;
                reset |= kb.rKey.wasPressedThisFrame;
            }

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > StickDeadZone) move += stick;
                move += pad.dpad.ReadValue();
                fast |= pad.rightTrigger.ReadValue() > 0.5f;
                zoomIn |= pad.leftShoulder.wasPressedThisFrame;
                zoomOut |= pad.rightShoulder.wasPressedThisFrame;
                jump |= pad.buttonNorth.wasPressedThisFrame;
                reset |= pad.startButton.wasPressedThisFrame;
            }

            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = MoveSpeed * (fast ? FastMultiplier : 1f);
            // Moving "up" on screen goes across the field; world Y is already squashed.
            position += new Vector3(move.x, move.y * FieldSpace.DepthSquash, 0f) * speed * Time.unscaledDeltaTime;

            if (zoomIn) screen.ZoomIn();
            if (zoomOut) screen.ZoomOut();
            if (jump)
            {
                jumpIndex = (jumpIndex + 1) % JumpSpots.Length;
                position.x = JumpSpots[jumpIndex].x;
                position.y = JumpSpots[jumpIndex].y;
            }
            if (reset)
            {
                jumpIndex = 0;
                position.x = 0; position.y = 0;
                screen.SetPreset(screen.StartPreset);
            }

            Apply();
            UpdateHud();
        }

        void Apply()
        {
            // Keep the view over the field (center it when the view is bigger than the field).
            Vector2 half = screen.HalfExtents;
            float texHalfW = FieldSpace.TexturePixelsX * 0.5f / FieldSpace.PixelsPerUnit;
            float texHalfH = FieldSpace.TexturePixelsY * 0.5f / FieldSpace.PixelsPerUnit + 6f; // room for goal posts/stands
            position.x = half.x >= texHalfW ? 0f : Mathf.Clamp(position.x, -texHalfW + half.x, texHalfW - half.x);
            position.y = half.y >= texHalfH ? 0f : Mathf.Clamp(position.y, -texHalfH + half.y, texHalfH - half.y);
            transform.position = FieldSpace.SnapToPixel(position);
        }

        void DetectDevice()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) { lastDevice = Device.Keyboard; return; }

            var pad = Gamepad.current;
            if (pad == null) return;
            bool used = pad.leftStick.ReadValue().magnitude > 0.5f || pad.dpad.ReadValue().sqrMagnitude > 0.1f ||
                        pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                        pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
                        pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
                        pad.startButton.wasPressedThisFrame || pad.rightTrigger.ReadValue() > 0.5f;
            if (!used) return;

            if (pad is DualShockGamepad) lastDevice = Device.PlayStation;
            else if (pad is SwitchProControllerHID) lastDevice = Device.Switch;
            else lastDevice = Device.Xbox;
        }

        // ---- On-screen prompt bar (text for now; pixel button icons come next) ----

        void BuildHud()
        {
            var canvasGo = new GameObject("HUD Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            promptText = MakeText(canvasGo.transform, font, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0, 24), 30);
            infoText = MakeText(canvasGo.transform, font, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(24, -20), 30);
        }

        static Text MakeText(Transform parent, Font font, TextAnchor anchor, Vector2 anchorPoint, Vector2 offset, int size)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = go.AddComponent<Outline>();
            shadow.effectColor = new Color(0, 0, 0, 0.85f);
            shadow.effectDistance = new Vector2(2, -2);
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchorPoint;
            r.anchoredPosition = offset;
            r.sizeDelta = new Vector2(1800, 60);
            return t;
        }

        void UpdateHud()
        {
            switch (lastDevice)
            {
                case Device.PlayStation:
                    promptText.text = "Left Stick: Move    L1 / R1: Zoom    Triangle: Jump    Options: Midfield    Hold R2: Fast";
                    break;
                case Device.Xbox:
                    promptText.text = "Left Stick: Move    LB / RB: Zoom    Y: Jump    Menu: Midfield    Hold RT: Fast";
                    break;
                case Device.Switch:
                    promptText.text = "Left Stick: Move    L / R: Zoom    X: Jump    +: Midfield    Hold ZR: Fast";
                    break;
                default:
                    promptText.text = "WASD / Arrows: Move    Q / E: Zoom    Tab: Jump    R: Midfield    Hold Shift: Fast";
                    break;
            }

            Vector2 yards = FieldSpace.ToYards(transform.position);
            float yx = Mathf.Clamp(yards.x, 0, FieldSpace.FieldLength);
            string spot;
            if (yx < 10f) spot = "Left end zone";
            else if (yx > 110f) spot = "Right end zone";
            else
            {
                int line = Mathf.RoundToInt(yx - 10f);
                spot = line == 50 ? "50 yard line" : (line < 50 ? "Left " + line : "Right " + (100 - line));
            }
            infoText.text = "PRO PIXEL FOOTBALL - Practice Field\nView: " + screen.Current.Name + "   Camera: " + spot;
        }
    }
}
