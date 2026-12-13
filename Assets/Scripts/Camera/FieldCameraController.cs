using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProPixelFootball
{
    /// <summary>
    /// Game camera on the field. Three modes:
    ///  - Follow: broadcast camera that glides after the ball (PracticePlay.CameraFocus).
    ///  - Scripted: pregame moves. GlideTo(point, seconds) with easing, then it holds there until
    ///    ReleaseToFollow() (it then eases back onto the ball by itself).
    ///  - Free: chosen from the pause menu; stick / WASD moves, L1 / R1 (Q / E) zooms, hold R2 / Shift = faster.
    /// The position is always snapped to whole pixels so the art stays crisp. No on-screen text of its own:
    /// prompts and menus are drawn by the game HUD (UiHost overlay).
    /// </summary>
    [RequireComponent(typeof(PixelScreen))]
    public class FieldCameraController : MonoBehaviour
    {
        public enum Mode { Follow, Scripted, Free }
        public enum Ease { Linear, InOut, Out }

        public float MoveSpeed = 30f;        // free camera, yards per second
        public float FastMultiplier = 2.5f;
        public float StickDeadZone = 0.2f;
        public float FollowSharpness = 5f;   // higher = catches up with the ball faster

        public Mode Current { get; private set; } = Mode.Follow;
        /// <summary>Un-snapped camera position (world units).</summary>
        public Vector3 Position => position;
        /// <summary>True while a scripted glide is still moving.</summary>
        public bool Gliding => Current == Mode.Scripted && glideT < glideDur;

        PracticePlay play;
        PixelScreen screen;
        Vector3 position;
        bool started;

        // scripted glide
        Vector3 glideFrom, glideTo;
        float glideT, glideDur;
        Ease glideEase;
        Action onArrive;

        Mode beforeFree = Mode.Follow;

        void Awake()
        {
            screen = GetComponent<PixelScreen>();
            position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
        }

        void Start()
        {
            if (play == null) play = FindFirstObjectByType<PracticePlay>();
            if (!started && Current == Mode.Follow && play != null)
            {
                var f = play.CameraFocus();
                position.x = f.x; position.y = f.y;
            }
            started = true;
            Apply();
        }

        // ---------------- scripted API ----------------

        /// <summary>Cut straight to a point and hold there (scripted mode).</summary>
        public void JumpTo(Vector3 world)
        {
            Current = Mode.Scripted;
            position.x = world.x; position.y = world.y;
            glideFrom = glideTo = position;
            glideT = glideDur = 0f;
            onArrive = null;
            started = true;
            Apply();
        }

        /// <summary>Glide from where the camera is now to a world point over 'seconds', then hold there.</summary>
        public void GlideTo(Vector3 world, float seconds, Ease ease = Ease.InOut, Action arrived = null)
        {
            Current = Mode.Scripted;
            started = true;
            glideFrom = position;
            glideTo = new Vector3(world.x, world.y, position.z);
            glideDur = Mathf.Max(0.0001f, seconds);
            glideT = 0f;
            glideEase = ease;
            onArrive = arrived;
        }

        /// <summary>Stop where the camera is now and hold (scripted mode).</summary>
        public void Hold()
        {
            Current = Mode.Scripted;
            glideFrom = glideTo = position;
            glideT = glideDur = 0f;
            onArrive = null;
        }

        /// <summary>Back to the broadcast camera: it eases onto the ball by itself.</summary>
        public void ReleaseToFollow()
        {
            Current = Mode.Follow;
            onArrive = null;
        }

        /// <summary>Free camera on / off (from the pause menu). Off returns to the previous mode.</summary>
        public void SetFree(bool on)
        {
            if (on && Current != Mode.Free) { beforeFree = Current; Current = Mode.Free; }
            else if (!on && Current == Mode.Free)
            {
                Current = beforeFree == Mode.Free ? Mode.Follow : beforeFree;
                if (Current == Mode.Scripted) { glideFrom = position; glideT = glideDur; }
                screen.SetPreset(screen.StartPreset);
            }
        }

        public void ZoomIn() => screen.ZoomIn();
        public void ZoomOut() => screen.ZoomOut();

        // ---------------- per frame ----------------

        // LateUpdate: runs after the players move, so the camera never lags a frame behind them.
        void LateUpdate()
        {
            if (play == null) play = FindFirstObjectByType<PracticePlay>();
            float dt = Time.unscaledDeltaTime;

            switch (Current)
            {
                case Mode.Scripted:
                    if (glideT < glideDur)
                    {
                        glideT = Mathf.Min(glideDur, glideT + dt);
                        float k = Eval(glideEase, glideT / glideDur);
                        position.x = Mathf.LerpUnclamped(glideFrom.x, glideTo.x, k);
                        position.y = Mathf.LerpUnclamped(glideFrom.y, glideTo.y, k);
                        if (glideT >= glideDur)
                        {
                            var cb = onArrive;
                            onArrive = null;
                            cb?.Invoke();
                        }
                    }
                    break;

                case Mode.Follow:
                    if (play != null)
                    {
                        Vector3 focus = play.CameraFocus();
                        float k = 1f - Mathf.Exp(-FollowSharpness * dt);
                        position.x = Mathf.Lerp(position.x, focus.x, k);
                        position.y = Mathf.Lerp(position.y, focus.y, k);
                    }
                    break;

                case Mode.Free:
                    FreeMove(dt);
                    break;
            }
            Apply();
        }

        void FreeMove(float dt)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            Vector2 move = Vector2.zero;
            bool fast = false, zoomIn = false, zoomOut = false;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                fast |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                zoomIn |= kb.qKey.wasPressedThisFrame;
                zoomOut |= kb.eKey.wasPressedThisFrame;
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > StickDeadZone) move += stick;
                move += pad.dpad.ReadValue();
                fast |= pad.rightTrigger.ReadValue() > 0.5f;
                zoomIn |= pad.leftShoulder.wasPressedThisFrame;
                zoomOut |= pad.rightShoulder.wasPressedThisFrame;
            }
            if (zoomIn) screen.ZoomIn();
            if (zoomOut) screen.ZoomOut();
            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = MoveSpeed * (fast ? FastMultiplier : 1f);
            position += new Vector3(move.x, move.y, 0f) * speed * dt;   // up on the stick = up the field
        }

        static float Eval(Ease e, float t)
        {
            t = Mathf.Clamp01(t);
            switch (e)
            {
                case Ease.Linear: return t;
                case Ease.Out: return 1f - (1f - t) * (1f - t) * (1f - t);
                default: return t * t * t * (t * (t * 6f - 15f) + 10f);   // smootherstep: gentle start and stop
            }
        }

        void Apply()
        {
            if (screen == null) screen = GetComponent<PixelScreen>();
            // Keep the view over the field (center it when the view is bigger than the field).
            Vector2 half = screen.HalfExtents;
            float texHalfW = FieldSpace.TextureWidth * 0.5f / FieldSpace.PixelsPerUnit;
            float texHalfH = FieldSpace.TextureHeight * 0.5f / FieldSpace.PixelsPerUnit + 4f; // room for the top goal post
            position.x = half.x >= texHalfW ? 0f : Mathf.Clamp(position.x, -texHalfW + half.x, texHalfW - half.x);
            position.y = half.y >= texHalfH ? 0f : Mathf.Clamp(position.y, -texHalfH + half.y, texHalfH - half.y);
            // Snap to the render texture's pixel grid (denser than the logical grid when PixelScreen.Density > 1).
            float step = screen.WorldPerPixel;
            transform.position = new Vector3(Mathf.Round(position.x / step) * step, Mathf.Round(position.y / step) * step, transform.position.z);
        }
    }
}
