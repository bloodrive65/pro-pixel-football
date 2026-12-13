using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// One animated player on the field. Give it a field position every frame (MoveTo, in yards:
    /// x = across from the left sideline, y = along from the bottom end line) and either an explicit
    /// pose (Play) or let it pick walk / jog / run / backpedal from its own speed (Locomote).
    /// Locomotion frames advance with distance travelled so the feet never slide; other poses advance on time.
    /// The sprite is pixel-snapped; a YSort on the same object keeps the 3/4 draw order.
    ///
    /// Manual = true: the owner calls Tick(dt) (so a paused play freezes the animation too).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerActor : MonoBehaviour
    {
        public TeamColors Colors = TeamColors.Home();
        public int Number = -1;
        public bool HasBall;
        public bool Manual;
        public bool AutoFace = true;
        public PlayerFacing Facing = PlayerFacing.Up;

        public PlayerPose Pose { get; private set; } = PlayerPose.Idle;
        public Vector2 Yards { get; private set; }
        public Vector2 Velocity { get; private set; }   // smoothed, yards per second
        public float Speed => Velocity.magnitude;
        public int Frame { get; private set; }
        /// <summary>One-shot poses (Dive, Fall, GetUp, Handoff): true once the last frame has been shown for its full time.</summary>
        public bool AnimationDone { get; private set; }

        bool locomote = true;
        PlayerFacing? look;          // keep facing this way while moving (backpedal / shuffle)
        float phase, timer, faceHold;
        Vector2 lastYards;
        bool hasLast;
        SpriteRenderer sr;
        Sprite[] strip;
        PlayerPose stripPose; PlayerFacing stripFacing; bool stripBall; string stripUniform; int stripNumber;

        public static PlayerActor Create(Transform parent, string name, TeamColors colors, int number)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<SpriteRenderer>();
            var a = go.AddComponent<PlayerActor>();
            a.Colors = colors; a.Number = number;
            go.AddComponent<YSort>();
            return a;
        }

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        public void SetUniform(TeamColors colors, int number) { Colors = colors; Number = number; strip = null; }

        /// <summary>Jump straight to a spot (no velocity, no animation from the move).</summary>
        public void Teleport(Vector2 yards)
        {
            Yards = yards; lastYards = yards; hasLast = true; Velocity = Vector2.zero;
            Apply();
        }

        /// <summary>New position this frame; velocity (and so facing and locomotion speed) follow from it.</summary>
        public void MoveTo(Vector2 yards, float dt)
        {
            Yards = yards;
            if (!hasLast) { lastYards = yards; hasLast = true; }
            if (dt > 1e-5f)
            {
                Vector2 raw = (yards - lastYards) / dt;
                float k = 1f - Mathf.Exp(-dt / 0.07f);
                Velocity = Vector2.Lerp(Velocity, raw, k);
            }
            lastYards = yards;
        }

        /// <summary>Play an explicit pose (stances, block, dive, fall, ground, get up, celebrate, handoff).</summary>
        public void Play(PlayerPose pose, bool restart = false)
        {
            bool changed = pose != Pose || locomote;
            locomote = false; look = null;
            if (changed || restart) { Pose = pose; Frame = 0; timer = 0f; AnimationDone = false; }
        }

        /// <summary>Pick idle / walk / jog / run from the speed. lookFacing: keep facing that way (moving backwards = backpedal).</summary>
        public void Locomote(PlayerFacing? lookFacing = null)
        {
            if (!locomote) { locomote = true; AnimationDone = false; }
            look = lookFacing;
        }

        public bool IsLocomoting => locomote;

        public void Tick(float dt)
        {
            float speed = Velocity.magnitude;
            if (locomote) ChooseLocomotion(speed);
            if (AutoFace) UpdateFacing(speed, dt);

            int n = PlayerArt.FrameCount(Pose);
            float cycle = PlayerRigs.CycleYards(Pose);
            if (locomote && cycle > 0f)
            {
                phase = (phase + speed * dt / cycle) % 1f;
                Frame = Mathf.Clamp((int)(phase * n), 0, n - 1);
            }
            else
            {
                timer += dt;
                float fs = PlayerArt.FrameSeconds(Pose);
                if (PlayerArt.Loops(Pose))
                {
                    while (timer >= fs) { timer -= fs; Frame = (Frame + 1) % n; }
                }
                else
                {
                    while (timer >= fs && Frame < n - 1) { timer -= fs; Frame++; }
                    if (Frame >= n - 1 && timer >= fs) AnimationDone = true;
                }
            }
            Apply();
        }

        void Update() { if (!Manual) Tick(Time.deltaTime); }

        void ChooseLocomotion(float speed)
        {
            PlayerPose p = Pose;
            bool backwards = false;
            if (look.HasValue && speed > 0.5f)
            {
                Vector2 f = Dir(look.Value);
                backwards = Vector2.Dot(Velocity / speed, f) < -0.35f;
            }
            if (backwards) p = PlayerPose.Backpedal;
            else
            {
                // hysteresis so a player at a borderline speed does not flicker between gaits
                bool wasMoving = Pose == PlayerPose.Walk || Pose == PlayerPose.Jog || Pose == PlayerPose.Run || Pose == PlayerPose.Backpedal;
                float idleCut = wasMoving ? 0.25f : 0.5f;
                if (speed < idleCut) p = PlayerPose.Idle;
                else if (speed < (Pose == PlayerPose.Jog ? 2.0f : 2.4f)) p = PlayerPose.Walk;
                else if (speed < (Pose == PlayerPose.Run ? 4.6f : 5.2f)) p = PlayerPose.Jog;
                else p = PlayerPose.Run;
            }
            if (p != Pose) { Pose = p; timer = 0f; AnimationDone = false; if (p == PlayerPose.Idle) Frame = 0; }
        }

        void UpdateFacing(float speed, float dt)
        {
            if (look.HasValue && (!locomote || Pose == PlayerPose.Backpedal || speed < 0.5f)) { Facing = look.Value; return; }
            if (!locomote) return;
            if (speed < 0.6f) return;
            float ang = Mathf.Atan2(Velocity.x, Velocity.y) * Mathf.Rad2Deg;
            float cur = (int)Facing * 45f;
            float diff = Mathf.Abs(Mathf.DeltaAngle(ang, cur));
            if (diff < 30f) { faceHold = 0f; return; }
            faceHold += dt;
            if (diff > 60f || faceHold > 0.06f) { Facing = PlayerArt.FacingFrom(Velocity.x, Velocity.y, Facing); faceHold = 0f; }
        }

        public static Vector2 Dir(PlayerFacing f)
        {
            float a = (int)f * 45f * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        void Apply()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            string uni = PlayerArt.UniformKey(Colors);
            if (strip == null || stripPose != Pose || stripFacing != Facing || stripBall != HasBall || stripNumber != Number || stripUniform != uni)
            {
                strip = PlayerSprites.Strip(Colors, Pose, Facing, Number, HasBall);
                stripPose = Pose; stripFacing = Facing; stripBall = HasBall; stripNumber = Number; stripUniform = uni;
            }
            sr.sprite = strip[Mathf.Clamp(Frame, 0, strip.Length - 1)];
            transform.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(Yards.y, Yards.x));
        }
    }
}
