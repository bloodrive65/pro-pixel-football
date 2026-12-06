using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.UI;

namespace ProPixelFootball
{
    /// <summary>
    /// Game camera for the practice field. Two modes:
    ///  - Broadcast (default): sits behind the offense and follows the ball automatically.
    ///  - Free camera: press Pause; the game stops and you move the camera yourself. Press Pause again to resume.
    /// Works with PlayStation, Xbox and Switch controllers and with keyboard. Every action fires on the
    /// button press (no delay, one press = one action).
    ///
    /// Controller: Cross (A) = snap, Options (Menu) = pause / free camera, L1 / R1 = zoom.
    ///             While paused: left stick / D-pad = move, Triangle (Y) = jump to a spot, hold R2 = faster.
    /// Keyboard:   Space = snap, P or Esc = pause, Q / E = zoom.
    ///             While paused: WASD / arrows = move, Tab = jump, R = back to the ball, hold Shift = faster.
    /// </summary>
    [RequireComponent(typeof(PixelScreen))]
    public class FieldCameraController : MonoBehaviour
    {
        public float MoveSpeed = 30f;        // yards per second
        public float FastMultiplier = 2.5f;
        public float StickDeadZone = 0.2f;
        public float FollowSharpness = 5f;   // higher = camera catches up faster

        enum Device { Keyboard, PlayStation, Xbox, Switch }

        static readonly Vector2[] JumpSpots =
        {
            new Vector2(0, 0),     // midfield
            new Vector2(0, -50),   // bottom goal line
            new Vector2(0, 50),    // top goal line
        };

        PracticePlay play;
        bool FreeCamera => play == null || play.Paused;

        PixelScreen screen;
        Vector3 position;           // un-snapped camera position
        int jumpIndex;
        Device lastDevice = Device.Keyboard;
        Text promptText, infoText, statusText;

        void Start()
        {
            screen = GetComponent<PixelScreen>();
            play = FindFirstObjectByType<PracticePlay>();
            position = new Vector3(0, 0, transform.position.z);
            if (play != null) { var f = play.CameraFocus(); position.x = f.x; position.y = f.y; }
            BuildHud();
            Apply();
        }

        // LateUpdate: runs after the players move, so the camera never lags a frame behind them.
        void LateUpdate()
        {
            DetectDevice();

            var kb = Keyboard.current;
            var pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            bool fast = false, zoomIn = false, zoomOut = false, jump = false, reset = false, snap = false, pause = false, toMenu = false;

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
                snap |= kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
                pause |= kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
                toMenu |= kb.backspaceKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame;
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
                snap |= pad.buttonSouth.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
                toMenu |= pad.buttonEast.wasPressedThisFrame;
            }

            if (zoomIn) screen.ZoomIn();
            if (zoomOut) screen.ZoomOut();
            if (pause && play != null) play.TogglePause();

            if (FreeCamera && toMenu && Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }

            if (FreeCamera)
            {
                if (move.sqrMagnitude > 1f) move.Normalize();
                float speed = MoveSpeed * (fast ? FastMultiplier : 1f);
                // Up on the stick = up the field (toward the top end zone).
                position += new Vector3(move.x, move.y, 0f) * speed * Time.unscaledDeltaTime;

                if (jump)
                {
                    jumpIndex = (jumpIndex + 1) % JumpSpots.Length;
                    position.x = JumpSpots[jumpIndex].x;
                    position.y = JumpSpots[jumpIndex].y;
                }
                if (reset)
                {
                    jumpIndex = 0;
                    Vector3 back = play != null ? play.CameraFocus() : Vector3.zero;
                    position.x = back.x; position.y = back.y;
                    screen.SetPreset(screen.StartPreset);
                }
            }
            else
            {
                if (snap) play.Snap();
                // Broadcast camera: glide toward the ball (frame-rate independent smoothing).
                Vector3 focus = play.CameraFocus();
                float k = 1f - Mathf.Exp(-FollowSharpness * Time.unscaledDeltaTime);
                position.x = Mathf.Lerp(position.x, focus.x, k);
                position.y = Mathf.Lerp(position.y, focus.y, k);
            }

            Apply();
            UpdateHud();
        }

        void Apply()
        {
            // Keep the view over the field (center it when the view is bigger than the field).
            Vector2 half = screen.HalfExtents;
            float texHalfW = FieldSpace.TextureWidth * 0.5f / FieldSpace.PixelsPerUnit;
            float texHalfH = FieldSpace.TextureHeight * 0.5f / FieldSpace.PixelsPerUnit + 4f; // room for the top goal post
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
            statusText = MakeText(canvasGo.transform, font, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0, -20), 44);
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
            bool free = FreeCamera;
            bool canSnap = play != null && play.Current != PracticePlay.State.Live;
            switch (lastDevice)
            {
                case Device.PlayStation:
                    promptText.text = free
                        ? "Left Stick: Move Camera    Triangle: Jump    L1 / R1: Zoom    Hold R2: Fast" + (play != null ? "    Options: Resume    Circle: Main Menu" : "")
                        : (canSnap ? "Cross: Snap    " : "") + "Options: Pause / Free Camera    L1 / R1: Zoom";
                    break;
                case Device.Xbox:
                    promptText.text = free
                        ? "Left Stick: Move Camera    Y: Jump    LB / RB: Zoom    Hold RT: Fast" + (play != null ? "    Menu: Resume    B: Main Menu" : "")
                        : (canSnap ? "A: Snap    " : "") + "Menu: Pause / Free Camera    LB / RB: Zoom";
                    break;
                case Device.Switch:
                    promptText.text = free
                        ? "Left Stick: Move Camera    X: Jump    L / R: Zoom    Hold ZR: Fast" + (play != null ? "    +: Resume    A: Main Menu" : "")
                        : (canSnap ? "B: Snap    " : "") + "+: Pause / Free Camera    L / R: Zoom";
                    break;
                default:
                    promptText.text = free
                        ? "WASD / Arrows: Move    Tab: Jump    R: Ball    Q / E: Zoom    Shift: Fast" + (play != null ? "    P: Resume    Backspace: Menu" : "")
                        : (canSnap ? "Space: Snap    " : "") + "P: Pause / Free Camera    Q / E: Zoom";
                    break;
            }
            statusText.text = play == null ? "" : (play.Paused ? "PAUSED - FREE CAMERA" : play.Status);
            statusText.color = play != null && play.Paused ? new Color(1f, 0.83f, 0.16f) : Color.white;

            Vector2 yards = FieldSpace.ToYards(transform.position);
            float along = Mathf.Clamp(yards.x, 0, FieldSpace.FieldLength);
            string spot;
            if (along < 10f) spot = "Bottom end zone";
            else if (along > 110f) spot = "Top end zone";
            else
            {
                int line = Mathf.RoundToInt(along - 10f);
                spot = line == 50 ? "50 yard line" : (line < 50 ? "Own " + line : "Opponent " + (100 - line));
            }
            infoText.text = "PRO PIXEL FOOTBALL - Practice Field\nView: " + screen.Current.Name + "   Camera: " + spot +
                            "\nMode: " + (free ? "Free camera" : "Broadcast (follows the ball)");
        }
    }
}
