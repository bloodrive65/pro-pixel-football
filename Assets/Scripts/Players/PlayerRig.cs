using System;

namespace ProPixelFootball
{
    /// <summary>What a player's body is doing. Each pose has its own frame strip (see PlayerArt.FrameCount).</summary>
    public enum PlayerPose
    {
        Idle,          // standing, breathing
        Walk,          // walking back to the huddle / line
        Jog,           // easy jog
        Run,           // full speed
        Backpedal,     // defensive back drop, moving opposite to facing
        StanceThree,   // lineman 3-point stance, one hand on the ground
        StanceCenter,  // center over the ball, both hands down
        StanceTwo,     // 2-point ready stance (receivers, backs, linebackers, DBs)
        StanceQB,      // quarterback in shotgun, hands out for the snap
        Block,         // engaged with a blocker, driving the legs
        Dive,          // tackle dive (one-shot)
        Fall,          // going down after a hit (one-shot)
        Ground,        // lying face down
        GetUp,         // ground to standing (one-shot)
        Celebrate,     // arms up, hopping
        Handoff,       // QB holding the ball out to the side
    }

    /// <summary>Eight screen directions. Up = toward the top of the screen (the direction the offense attacks).</summary>
    public enum PlayerFacing { Up, UpRight, Right, DownRight, Down, DownLeft, Left, UpLeft }

    /// <summary>Tiny 3D vector (pixels) used by the rig. x = player's right, y = player's forward, z = up.</summary>
    public struct P3
    {
        public float x, y, z;
        public P3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static P3 operator +(P3 a, P3 b) => new P3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static P3 operator *(P3 a, float s) => new P3(a.x * s, a.y * s, a.z * s);
        public float Dot(P3 b) => x * b.x + y * b.y + z * b.z;
        public P3 Cross(P3 b) => new P3(y * b.z - z * b.y, z * b.x - x * b.z, x * b.y - y * b.x);
        public float Length => (float)Math.Sqrt(x * x + y * y + z * z);
        public P3 Normalized { get { float l = Length; return l < 1e-5f ? new P3(0, 0, 1) : this * (1f / l); } }
        public static P3 Lerp(P3 a, P3 b, float t) => a + (b - a) * t;
    }

    /// <summary>One posed skeleton in body space (pixels, ground = z 0, pivot = 0,0).</summary>
    public class Rig
    {
        public P3 Pelvis, Chest, Head;
        public P3 FootL, FootR, HandL, HandR;
        public P3 KneeHintL = new P3(0, 1, 0.2f), KneeHintR = new P3(0, 1, 0.2f);
        public P3 ElbowHintL = new P3(-0.4f, -1, -0.2f), ElbowHintR = new P3(0.4f, -1, -0.2f);
        public bool Ball;           // draw the football at BallPos
        public P3 BallPos;
        public bool BallAlongBody;  // ball long axis follows the forward direction (tucked) instead of across
        public float HeadTilt;      // not used for drawing details yet, reserved

        // Solved joints
        public P3 HipL, HipR, KneeL, KneeR, ShoulderL, ShoulderR, ElbowL, ElbowR;

        public const float Thigh = 4.8f, Shin = 4.4f, UpperArm = 4.2f, ForeArm = 4.2f;
        public const float HipHalf = 2.5f, ShoulderHalf = 5.4f;

        public void Solve()
        {
            P3 axis = (Chest - Pelvis).Normalized;
            P3 lat = new P3(1, 0, 0);
            HipL = Pelvis + lat * -HipHalf; HipR = Pelvis + lat * HipHalf;
            P3 sh = Chest - axis * 1.2f;
            ShoulderL = sh + lat * -ShoulderHalf; ShoulderR = sh + lat * ShoulderHalf;
            KneeL = Ik(HipL, FootL, Thigh, Shin, KneeHintL);
            KneeR = Ik(HipR, FootR, Thigh, Shin, KneeHintR);
            ElbowL = Ik(ShoulderL, HandL, UpperArm, ForeArm, ElbowHintL);
            ElbowR = Ik(ShoulderR, HandR, UpperArm, ForeArm, ElbowHintR);
        }

        static P3 Ik(P3 a, P3 c, float l1, float l2, P3 hint)
        {
            P3 d = c - a;
            float dist = d.Length;
            if (dist < 1e-4f) return a + hint.Normalized * l1;
            P3 u = d * (1f / dist);
            if (dist >= l1 + l2 - 0.01f) return a + u * (l1 * dist / (l1 + l2));
            float along = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = (float)Math.Sqrt(Math.Max(0f, l1 * l1 - along * along));
            P3 n = hint - u * hint.Dot(u);
            if (n.Length < 1e-4f) n = new P3(0, 1, 0) - u * u.y;
            n = n.Normalized;
            return a + u * along + n * h;
        }
    }

    /// <summary>Key poses and cycles for every PlayerPose. Pure math, sandbox safe.</summary>
    public static class PlayerRigs
    {
        public static int FrameCount(PlayerPose p)
        {
            switch (p)
            {
                case PlayerPose.Idle: return 4;
                case PlayerPose.Walk: return 8;
                case PlayerPose.Jog: return 8;
                case PlayerPose.Run: return 8;
                case PlayerPose.Backpedal: return 6;
                case PlayerPose.StanceThree: return 2;
                case PlayerPose.StanceCenter: return 2;
                case PlayerPose.StanceTwo: return 2;
                case PlayerPose.StanceQB: return 2;
                case PlayerPose.Block: return 4;
                case PlayerPose.Dive: return 5;
                case PlayerPose.Fall: return 5;
                case PlayerPose.Ground: return 2;
                case PlayerPose.GetUp: return 5;
                case PlayerPose.Celebrate: return 4;
                case PlayerPose.Handoff: return 1;
            }
            return 1;
        }

        public static bool Loops(PlayerPose p) =>
            p != PlayerPose.Dive && p != PlayerPose.Fall && p != PlayerPose.GetUp && p != PlayerPose.Handoff;

        /// <summary>Seconds per frame for time-driven poses (locomotion poses are driven by distance instead).</summary>
        public static float FrameSeconds(PlayerPose p)
        {
            switch (p)
            {
                case PlayerPose.Idle: return 0.32f;
                case PlayerPose.StanceThree: case PlayerPose.StanceCenter:
                case PlayerPose.StanceTwo: case PlayerPose.StanceQB: return 0.55f;
                case PlayerPose.Block: return 0.13f;
                case PlayerPose.Dive: return 0.09f;
                case PlayerPose.Fall: return 0.1f;
                case PlayerPose.Ground: return 0.6f;
                case PlayerPose.GetUp: return 0.16f;
                case PlayerPose.Celebrate: return 0.15f;
                case PlayerPose.Walk: return 0.13f;
                case PlayerPose.Jog: return 0.095f;
                case PlayerPose.Run: return 0.075f;
                case PlayerPose.Backpedal: return 0.09f;
            }
            return 0.2f;
        }

        /// <summary>Yards travelled per full locomotion cycle (so the feet never slide). 0 = time driven.</summary>
        public static float CycleYards(PlayerPose p)
        {
            switch (p)
            {
                case PlayerPose.Walk: return 1.5f;
                case PlayerPose.Jog: return 2.0f;
                case PlayerPose.Run: return 2.6f;
                case PlayerPose.Backpedal: return 1.3f;
                case PlayerPose.Block: return 0f;
            }
            return 0f;
        }

        const float TwoPi = (float)(Math.PI * 2);
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);

        static Rig Standing()
        {
            return new Rig
            {
                Pelvis = new P3(0, 0, 9.8f),
                Chest = new P3(0, 0, 19.2f),
                Head = new P3(0, 0.3f, 24.0f),
                FootL = new P3(-2.7f, 0, 1.2f),
                FootR = new P3(2.7f, 0, 1.2f),
                HandL = new P3(-6.9f, 0.4f, 11.2f),
                HandR = new P3(6.9f, 0.4f, 11.2f),
            };
        }

        static void Lean(Rig r, float forward, float drop)
        {
            r.Pelvis.z -= drop;
            r.Chest.z -= drop + forward * 0.35f; r.Chest.y += forward;
            r.Head.z -= drop + forward * 0.42f; r.Head.y += forward * 1.25f;
        }

        static void Tuck(Rig r, bool rightArm)
        {
            float s = rightArm ? 1f : -1f;
            P3 hand = new P3(3.3f * s, r.Chest.y + 2.6f, r.Chest.z - 4.0f);
            if (rightArm) { r.HandR = hand; r.ElbowHintR = new P3(1, -0.6f, -0.3f); }
            else { r.HandL = hand; r.ElbowHintL = new P3(-1, -0.6f, -0.3f); }
            r.Ball = true;
            r.BallAlongBody = true;
            r.BallPos = new P3(4.6f * s, r.Chest.y + 1.2f, r.Chest.z - 3.6f);
        }

        /// <summary>Build the skeleton for one frame. ballArmRight: which arm tucks the ball.</summary>
        public static Rig Build(PlayerPose pose, int frame, bool carry, bool ballArmRight = true)
        {
            int n = FrameCount(pose);
            frame = ((frame % n) + n) % n;
            float t = Loops(pose) ? frame / (float)n : (n <= 1 ? 1f : frame / (float)(n - 1));
            Rig r = Standing();
            switch (pose)
            {
                case PlayerPose.Idle:
                {
                    // breathing: shoulders and head rise one pixel, hands sway a hair
                    float b = frame == 1 || frame == 2 ? 0.9f : 0f;
                    r.Chest.z += b; r.Head.z += b;
                    r.HandL.z += b * 0.5f; r.HandR.z += b * 0.5f;
                    r.FootL.x = -3.0f; r.FootR.x = 3.0f;
                    if (carry) Tuck(r, ballArmRight);
                    break;
                }
                case PlayerPose.Walk:
                case PlayerPose.Jog:
                case PlayerPose.Run:
                {
                    bool run = pose == PlayerPose.Run, jog = pose == PlayerPose.Jog;
                    float stride = run ? 6.4f : jog ? 4.6f : 2.8f;
                    float lift = run ? 3.4f : jog ? 2.4f : 1.2f;
                    float armSwing = run ? 4.2f : jog ? 3.2f : 2.0f;
                    float ph = t * TwoPi;
                    // left foot forward at ph = pi/2; foot in the air while it swings forward (cos > 0)
                    float fl = Sin(ph), fr = Sin(ph + (float)Math.PI);
                    r.FootL = new P3(-2.3f, fl * stride, 1.2f + Math.Max(0f, Cos(ph + 0.5f)) * lift);
                    r.FootR = new P3(2.3f, fr * stride, 1.2f + Math.Max(0f, Cos(ph + 0.5f + (float)Math.PI)) * lift);
                    // body bob: lowest at contact (feet apart), highest mid-stride
                    float bob = Math.Abs(Cos(ph)) * (run ? 1.3f : jog ? 1.0f : 0.5f);
                    Lean(r, run ? 3.2f : jog ? 1.8f : 0.6f, (run ? 1.6f : jog ? 1.0f : 0.3f) - bob);
                    // arms opposite to legs, elbows bent ~90 degrees
                    float chestY = r.Chest.y, chestZ = r.Chest.z;
                    r.HandL = new P3(-5.6f, chestY - fl * armSwing + 1.0f, chestZ - 6.2f + Math.Max(0f, -fl) * 1.6f);
                    r.HandR = new P3(5.6f, chestY - fr * armSwing + 1.0f, chestZ - 6.2f + Math.Max(0f, -fr) * 1.6f);
                    r.ElbowHintL = new P3(-0.5f, -1, 0); r.ElbowHintR = new P3(0.5f, -1, 0);
                    if (carry) Tuck(r, ballArmRight);
                    break;
                }
                case PlayerPose.Backpedal:
                {
                    // short choppy steps backward, hips low, chest over the toes, arms bent in front
                    float ph = t * TwoPi;
                    float fl = -Sin(ph), fr = -Sin(ph + (float)Math.PI);
                    r.FootL = new P3(-3.0f, fl * 2.4f, 1.2f + Math.Max(0f, -Cos(ph)) * 1.6f);
                    r.FootR = new P3(3.0f, fr * 2.4f, 1.2f + Math.Max(0f, -Cos(ph + (float)Math.PI)) * 1.6f);
                    Lean(r, 2.4f, 2.0f - Math.Abs(Cos(ph)) * 0.6f);
                    r.HandL = new P3(-5.4f, r.Chest.y + 2.4f + fl * 0.8f, r.Chest.z - 6.0f);
                    r.HandR = new P3(5.4f, r.Chest.y + 2.4f + fr * 0.8f, r.Chest.z - 6.0f);
                    r.ElbowHintL = new P3(-0.6f, -1, -0.3f); r.ElbowHintR = new P3(0.6f, -1, -0.3f);
                    break;
                }
                case PlayerPose.StanceThree:
                case PlayerPose.StanceCenter:
                {
                    bool center = pose == PlayerPose.StanceCenter;
                    float b = frame == 1 ? 0.6f : 0f;
                    r.FootL = new P3(-4.0f, center ? -1.5f : -2.4f, 1.2f);
                    r.FootR = new P3(4.0f, center ? -1.5f : -3.8f, 1.2f);
                    r.Pelvis = new P3(0, -1.6f, 7.4f + b * 0.3f);
                    r.Chest = new P3(0, 5.4f, 9.6f + b);
                    r.Head = new P3(0, 9.6f, 10.6f + b);
                    r.KneeHintL = new P3(-0.4f, 1, 0.2f); r.KneeHintR = new P3(0.4f, 1, 0.2f);
                    if (center)
                    {
                        r.HandL = new P3(-1.4f, 9.6f, 1.2f); r.HandR = new P3(1.4f, 9.6f, 1.2f);
                        r.ElbowHintL = new P3(-1, 0, 0); r.ElbowHintR = new P3(1, 0, 0);
                        r.Ball = true; r.BallAlongBody = false; r.BallPos = new P3(0, 10.4f, 1.6f);
                    }
                    else
                    {
                        r.HandR = new P3(3.0f, 9.0f, 0.8f);                    // down hand on the turf
                        r.HandL = new P3(-4.6f, 2.6f, 6.6f + b);                // off hand resting by the knee
                        r.ElbowHintR = new P3(0.6f, -0.3f, 0); r.ElbowHintL = new P3(-1, -0.2f, 0.4f);
                    }
                    break;
                }
                case PlayerPose.StanceTwo:
                {
                    float b = frame == 1 ? 0.7f : 0f;
                    r.FootL = new P3(-3.4f, 1.4f, 1.2f);
                    r.FootR = new P3(3.4f, -1.4f, 1.2f);
                    r.Pelvis = new P3(0, -0.6f, 8.0f + b * 0.3f);
                    r.Chest = new P3(0, 2.8f, 15.4f + b);
                    r.Head = new P3(0, 4.4f, 20.0f + b);
                    r.KneeHintL = new P3(-0.4f, 1, 0); r.KneeHintR = new P3(0.4f, 1, 0);
                    r.HandL = new P3(-5.2f, 5.0f, 10.4f + b); r.HandR = new P3(5.2f, 5.0f, 10.4f + b);
                    r.ElbowHintL = new P3(-1, -0.4f, 0); r.ElbowHintR = new P3(1, -0.4f, 0);
                    break;
                }
                case PlayerPose.StanceQB:
                {
                    float b = frame == 1 ? 0.6f : 0f;
                    r.FootL = new P3(-3.2f, 0.4f, 1.2f); r.FootR = new P3(3.2f, -0.4f, 1.2f);
                    r.Pelvis = new P3(0, -0.4f, 9.0f);
                    r.Chest = new P3(0, 1.4f, 17.2f + b);
                    r.Head = new P3(0, 2.2f, 22.0f + b);
                    r.HandL = new P3(-2.0f, 5.4f, 13.2f + b); r.HandR = new P3(2.0f, 5.4f, 13.2f + b);
                    r.ElbowHintL = new P3(-1, -0.3f, -0.3f); r.ElbowHintR = new P3(1, -0.3f, -0.3f);
                    if (carry) { r.Ball = true; r.BallPos = new P3(0, 6.0f, 13.6f); }
                    break;
                }
                case PlayerPose.Handoff:
                {
                    Lean(r, 1.6f, 1.0f);
                    r.FootL = new P3(-3.0f, 1.6f, 1.2f); r.FootR = new P3(3.0f, -1.6f, 1.2f);
                    float s = ballArmRight ? 1 : -1;
                    r.HandR = new P3(6.4f * s, 4.4f, 12.6f); r.HandL = new P3(3.0f * s, 4.8f, 12.8f);
                    if (!ballArmRight) { var tmp = r.HandR; r.HandR = r.HandL; r.HandL = tmp; }
                    r.ElbowHintL = new P3(-1, -0.5f, 0); r.ElbowHintR = new P3(1, -0.5f, 0);
                    if (carry) { r.Ball = true; r.BallPos = new P3(5.4f * s, 5.2f, 13.0f); }
                    break;
                }
                case PlayerPose.Block:
                {
                    // low, leaning into the man, arms locked out, choppy feet
                    float ph = t * TwoPi;
                    float fl = Sin(ph) * 1.6f, fr = Sin(ph + (float)Math.PI) * 1.6f;
                    r.FootL = new P3(-3.6f, -2.6f + fl, 1.2f + Math.Max(0f, Cos(ph)) * 1.4f);
                    r.FootR = new P3(3.6f, -2.6f + fr, 1.2f + Math.Max(0f, -Cos(ph)) * 1.4f);
                    float push = frame % 2 == 0 ? 0f : 0.7f;
                    r.Pelvis = new P3(0, -1.0f, 8.4f);
                    r.Chest = new P3(0, 4.0f + push, 15.0f);
                    r.Head = new P3(0, 6.6f + push, 19.0f);
                    r.HandL = new P3(-3.4f, 10.0f + push, 15.0f); r.HandR = new P3(3.4f, 10.0f + push, 15.0f);
                    r.ElbowHintL = new P3(-1, 0, -0.6f); r.ElbowHintR = new P3(1, 0, -0.6f);
                    break;
                }
                case PlayerPose.Dive:
                {
                    // 0 launch, 1-2 flying flat with arms out, 3 hit the ground, 4 sliding flat
                    P3[] pel = { new P3(0, 0, 8.2f), new P3(0, 2, 8.0f), new P3(0, 4, 6.6f), new P3(0, 5, 3.6f), new P3(0, 5.5f, 2.6f) };
                    P3[] che = { new P3(0, 5, 14f), new P3(0, 10, 9.4f), new P3(0, 12.4f, 7.2f), new P3(0, 13, 3.6f), new P3(0, 13.5f, 2.8f) };
                    P3[] hea = { new P3(0, 8, 17.6f), new P3(0, 14.5f, 10.4f), new P3(0, 17, 8.2f), new P3(0, 17.5f, 4.4f), new P3(0, 18, 3.4f) };
                    P3[] ft = { new P3(0, -4, 1.2f), new P3(0, -5, 5.4f), new P3(0, -4.6f, 6.4f), new P3(0, -3.6f, 3.0f), new P3(0, -3.2f, 1.6f) };
                    P3[] hd = { new P3(0, 11, 15.6f), new P3(0, 19, 10.4f), new P3(0, 20.5f, 8.4f), new P3(0, 20.5f, 3.2f), new P3(0, 20.5f, 2.0f) };
                    r.Pelvis = pel[frame]; r.Chest = che[frame]; r.Head = hea[frame];
                    r.FootL = ft[frame] + new P3(-2.8f, frame == 0 ? 3.4f : -0.6f, frame == 0 ? 0 : 0.6f);
                    r.FootR = ft[frame] + new P3(2.8f, 0, 0);
                    r.HandL = hd[frame] + new P3(-4.4f, 0, 0); r.HandR = hd[frame] + new P3(4.4f, 0, 0);
                    r.KneeHintL = new P3(0, frame == 0 ? 1 : 0.2f, -1); r.KneeHintR = r.KneeHintL;
                    r.ElbowHintL = new P3(-1, 0, 0.3f); r.ElbowHintR = new P3(1, 0, 0.3f);
                    break;
                }
                case PlayerPose.Fall:
                {
                    // hit while running: knees buckle, body pitches forward, lands face down
                    float k = t;
                    r.Pelvis = P3.Lerp(new P3(0, 0, 8.6f), new P3(0, 1.0f, 2.6f), k);
                    r.Chest = P3.Lerp(new P3(0, 3.6f, 16.4f), new P3(0, 9.6f, 2.8f), k * k * 0.4f + k * 0.6f);
                    r.Head = P3.Lerp(new P3(0, 5.4f, 21.0f), new P3(0, 14.0f, 3.6f), k * k * 0.4f + k * 0.6f);
                    r.FootL = P3.Lerp(new P3(-2.6f, 2.0f, 1.2f), new P3(-2.6f, -7.6f, 1.4f), k);
                    r.FootR = P3.Lerp(new P3(2.6f, -1.6f, 1.4f), new P3(2.8f, -7.2f, 1.6f), k);
                    r.KneeHintL = new P3(0, 1, -0.2f - k); r.KneeHintR = r.KneeHintL;
                    P3 hands = P3.Lerp(new P3(0, 6.0f, 14.0f), new P3(0, 15.0f, 2.0f), k);
                    r.HandL = hands + new P3(-5.6f, 0, 0); r.HandR = hands + new P3(5.6f, 0, 0);
                    r.ElbowHintL = new P3(-1, -0.2f, 0); r.ElbowHintR = new P3(1, -0.2f, 0);
                    if (carry) { r.Ball = true; r.BallAlongBody = true; r.BallPos = r.Chest + new P3(ballArmRight ? 4.4f : -4.4f, 0.6f, -1.4f); }
                    break;
                }
                case PlayerPose.Ground:
                {
                    float b = frame == 1 ? 0.5f : 0f;
                    r.Pelvis = new P3(0, 1.0f, 2.6f);
                    r.Chest = new P3(0, 9.6f, 2.8f + b);
                    r.Head = new P3(0, 14.0f, 3.6f + b);
                    r.FootL = new P3(-2.8f, -7.6f, 1.4f); r.FootR = new P3(3.0f, -7.0f, 1.8f);
                    r.KneeHintL = new P3(0, 0.2f, -1); r.KneeHintR = r.KneeHintL;
                    r.HandL = new P3(-6.4f, 12.6f, 1.6f); r.HandR = new P3(6.0f, 13.4f, 1.6f);
                    r.ElbowHintL = new P3(-1, -0.4f, 0.2f); r.ElbowHintR = new P3(1, -0.4f, 0.2f);
                    if (carry) { r.Ball = true; r.BallAlongBody = true; r.BallPos = r.Chest + new P3(ballArmRight ? 4.6f : -4.6f, 0.4f, -0.6f); }
                    break;
                }
                case PlayerPose.GetUp:
                {
                    // 0 push-up, 1 knee, 2 crouch, 3 rising, 4 standing
                    P3[] pel = { new P3(0, 1.0f, 3.6f), new P3(0, 0, 5.4f), new P3(0, -0.6f, 7.2f), new P3(0, -0.3f, 8.8f), new P3(0, 0, 9.8f) };
                    P3[] che = { new P3(0, 8.6f, 6.6f), new P3(0, 5.4f, 11.6f), new P3(0, 3.4f, 14.6f), new P3(0, 1.4f, 17.2f), new P3(0, 0, 18.6f) };
                    P3[] hea = { new P3(0, 12.4f, 8.8f), new P3(0, 8.6f, 15.6f), new P3(0, 5.6f, 19.0f), new P3(0, 2.2f, 22.2f), new P3(0, 0.3f, 23.4f) };
                    P3[] fl = { new P3(-2.8f, -7.4f, 1.4f), new P3(-3.0f, -4.6f, 1.2f), new P3(-3.0f, 1.6f, 1.2f), new P3(-2.9f, 0.6f, 1.2f), new P3(-2.7f, 0, 1.2f) };
                    P3[] fr = { new P3(2.8f, -7.0f, 1.6f), new P3(3.0f, 3.0f, 1.2f), new P3(3.0f, -1.4f, 1.2f), new P3(2.9f, -0.4f, 1.2f), new P3(2.7f, 0, 1.2f) };
                    P3[] hd = { new P3(0, 10.6f, 1.2f), new P3(0, 7.6f, 6.2f), new P3(0, 4.6f, 8.6f), new P3(0, 1.6f, 10.4f), new P3(0, 0.4f, 11.2f) };
                    r.Pelvis = pel[frame]; r.Chest = che[frame]; r.Head = hea[frame];
                    r.FootL = fl[frame]; r.FootR = fr[frame];
                    if (frame == 1) r.KneeHintL = new P3(0, 0.3f, -1);
                    r.HandL = hd[frame] + new P3(-5.8f - (frame == 4 ? 1.1f : 0), 0, 0);
                    r.HandR = hd[frame] + new P3(5.8f + (frame == 4 ? 1.1f : 0), frame == 1 ? -2.6f : 0, frame == 1 ? 1.4f : 0);
                    r.ElbowHintL = new P3(-1, -0.3f, 0); r.ElbowHintR = new P3(1, -0.3f, 0);
                    break;
                }
                case PlayerPose.Celebrate:
                {
                    // hop with both fists up; frames 1 and 3 in the air
                    float air = frame == 1 ? 2.6f : frame == 3 ? 1.6f : 0f;
                    float crouch = frame == 0 || frame == 2 ? 1.0f : 0f;
                    P3 up = new P3(0, 0, air - crouch);
                    r.Pelvis += up; r.Chest += up; r.Head += up;
                    r.FootL = new P3(-2.8f, 0, 1.2f + air); r.FootR = new P3(2.8f, 0, 1.2f + air);
                    float wave = frame % 2 == 0 ? 0f : 1.0f;
                    r.HandL = new P3(-6.6f - wave, 0.6f, r.Chest.z + 7.6f + wave);
                    r.HandR = new P3(6.6f + wave, 0.6f, r.Chest.z + 7.6f + wave);
                    r.ElbowHintL = new P3(-1, 0, -0.3f); r.ElbowHintR = new P3(1, 0, -0.3f);
                    if (carry) { r.Ball = true; r.BallAlongBody = false; r.BallPos = r.HandR + new P3(0.6f, 0, 1.6f); }
                    break;
                }
            }
            r.Solve();
            return r;
        }
    }
}
