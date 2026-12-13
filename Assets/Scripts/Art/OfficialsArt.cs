using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Referee poses used by the coin toss (and later by the game officials).</summary>
    public enum RefPose
    {
        Stand, TalkA, TalkB, Hold, Flip, Watch, PointLeft, PointRight, Receive, Kick, WalkA, WalkB
    }

    /// <summary>
    /// Code-drawn officials and coin toss art in the same chunky 3/4 style as the players:
    /// head referee (stripes, white cap, black pants), field cameramen and the toss coin
    /// (small in-world spin frames and a large 32 px coin with original faces for the dialogue box).
    /// Everything is cached; never modify a returned canvas. Sandbox-safe (no native Unity calls).
    /// y = 0 is the bottom row; sprites stand on their pivot (feet).
    /// </summary>
    public static class OfficialsArt
    {
        // ---- sizes / pivots ----
        public const int RefW = 36, RefH = 38;
        public static Vector2 RefPivot => new Vector2(18f / RefW, 2f / RefH);
        public const int CamW = 36, CamH = 38;
        public static Vector2 CamPivot => new Vector2(15f / CamW, 2f / CamH);
        public const int CoinSmallSize = 8;
        public const int CoinSpinFrames = 8;
        public const int CoinLargeSize = 32;

        static readonly Dictionary<string, PixelCanvas> cache = new Dictionary<string, PixelCanvas>();

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Outline = new Color32(20, 20, 26, 255);
        static readonly Color32 Shadow = new Color32(0, 0, 0, 90);
        static readonly Color32 StripeW = new Color32(238, 238, 232, 255);
        static readonly Color32 StripeB = new Color32(30, 30, 34, 255);
        static readonly Color32 Pants = new Color32(34, 34, 40, 255);
        static readonly Color32 PantsHi = new Color32(62, 62, 72, 255);
        static readonly Color32 Shoe = new Color32(16, 16, 20, 255);
        static readonly Color32 Cap = new Color32(246, 246, 240, 255);
        static readonly Color32 CapShade = new Color32(196, 198, 196, 255);
        static readonly Color32 Skin = new Color32(204, 146, 104, 255);
        static readonly Color32 SkinHi = new Color32(226, 172, 128, 255);
        static readonly Color32 SkinLo = new Color32(164, 110, 76, 255);
        static readonly Color32 Eye = new Color32(36, 26, 26, 255);
        static readonly Color32 Hair = new Color32(70, 52, 40, 255);
        static readonly Color32 Whistle = new Color32(250, 210, 60, 255);

        // Gold
        public static readonly Color32 GoldDark = new Color32(112, 74, 18, 255);
        public static readonly Color32 GoldLo = new Color32(166, 118, 34, 255);
        public static readonly Color32 GoldMid = new Color32(214, 168, 58, 255);
        public static readonly Color32 GoldHi = new Color32(244, 210, 106, 255);
        public static readonly Color32 GoldShine = new Color32(255, 244, 184, 255);

        static PixelCanvas Cached(string key, System.Func<PixelCanvas> make)
        {
            if (!cache.TryGetValue(key, out var c)) { c = make(); cache[key] = c; }
            return c;
        }

        // =====================================================================
        // Referee
        // =====================================================================

        public static PixelCanvas Referee(RefPose pose)
        {
            if (pose == RefPose.PointLeft)
                return Cached("ref_" + pose, () => FlipX(Referee(RefPose.PointRight)));
            return Cached("ref_" + pose, () => PaintReferee(pose));
        }

        struct Arm { public Vector2Int S, E, H; public Arm(int sx, int sy, int ex, int ey, int hx, int hy) { S = new Vector2Int(sx, sy); E = new Vector2Int(ex, ey); H = new Vector2Int(hx, hy); } }

        static PixelCanvas PaintReferee(RefPose pose)
        {
            // Drawn at player scale (~32 px tall incl. cap) so he reads next to PlayerArt captains.
            var b = new PixelCanvas(RefW, RefH, Clear);
            const int cx = RefCx;

            // ---- legs ----
            int lLift = 0, rLift = 0; bool kick = pose == RefPose.Kick;
            if (pose == RefPose.WalkA) lLift = 1;
            if (pose == RefPose.WalkB) rLift = 1;
            DrawLeg(b, cx - 5, lLift);
            if (kick)
            {
                // Right leg swings forward toward the camera: short thigh, big shoe higher up.
                b.FillRect(cx + 1, 8, 4, 5, Pants);
                b.FillRect(cx + 1, 7, 5, 1, Pants);
                b.FillRect(cx + 1, 5, 5, 2, Shoe);
                b.FillRect(cx + 1, 8, 1, 5, PantsHi);
            }
            else DrawLeg(b, cx + 1, rLift);
            b.FillRect(cx - 3, 10, 6, 3, Pants);             // hips
            b.FillRect(cx - 5, 13, 10, 1, StripeB);          // belt
            b.FillRect(cx - 1, 13, 2, 1, CapShade);          // buckle

            // ---- torso (stripes, 2 px each, black centre stripe) ----
            for (int y = 14; y <= 22; y++)
                for (int x = cx - 7; x <= cx + 6; x++)
                {
                    int inset = y < 17 ? 2 : (y < 19 ? 1 : 0);   // waist narrower than shoulders
                    if (x < cx - 7 + inset || x > cx + 6 - inset) continue;
                    if (y == 22 && (x == cx - 7 || x == cx + 6)) continue;   // rounded shoulders
                    int col = x - (cx - 7);
                    b.Set(x, y, (col % 4) < 2 ? StripeW : StripeB);
                }
            b.FillRect(cx - 2, 21, 4, 2, StripeB);            // collar
            b.Set(cx - 1, 20, StripeB);
            b.FillRect(cx, 18, 1, 2, StripeB);                // lanyard
            b.FillRect(cx, 17, 2, 1, Whistle);                // whistle

            // ---- head ----
            bool lookUp = pose == RefPose.Watch || pose == RefPose.Flip;
            b.FillRect(cx - 2, 23, 4, 1, SkinLo);             // neck
            b.FillRect(cx - 4, 24, 8, 6, Skin);               // face
            b.FillRect(cx - 3, 23, 6, 1, SkinLo);             // chin shade
            b.FillRect(cx - 5, 26, 1, 3, SkinLo);             // ears
            b.FillRect(cx + 4, 26, 1, 3, SkinLo);
            b.FillRect(cx - 4, 26, 1, 3, SkinHi);
            int eyeY = lookUp ? 28 : 27;
            b.Set(cx - 2, eyeY, Eye); b.Set(cx + 1, eyeY, Eye);
            b.Set(cx - 3, eyeY + 1, Hair); b.Set(cx + 2, eyeY + 1, Hair);   // brows
            b.Set(cx - 1, 26, SkinLo);                        // nose
            if (lookUp) b.FillRect(cx - 1, 25, 2, 1, SkinLo);
            else if (pose == RefPose.TalkA) { b.FillRect(cx - 1, 24, 2, 2, Eye); }
            else b.FillRect(cx - 1, 25, 2, 1, SkinLo);
            b.Set(cx - 5, 29, Hair); b.Set(cx + 4, 29, Hair);
            // White cap, brim toward the camera.
            b.FillRect(cx - 4, 30, 8, 3, Cap);
            b.FillRect(cx - 3, 33, 6, 1, Cap);
            b.FillRect(cx - 4, 30, 8, 1, CapShade);           // band shadow under the crown
            b.FillRect(cx + 2, 31, 2, 2, CapShade);
            int brimY = lookUp ? 30 : 29;
            b.FillRect(cx - 5, brimY, 10, 1, Cap);            // brim
            b.FillRect(cx + 3, brimY, 2, 1, CapShade);
            b.Set(cx - 1, 33, CapShade);                      // button on top

            // ---- arms (coordinates in the old 24 px layout, scaled up) ----
            Arm L = A(-7, 15, -7, 12, -7, 9);
            Arm R = A(5, 15, 5, 12, 5, 9);
            bool coinInHand = false;
            switch (pose)
            {
                case RefPose.TalkA: R = A(5, 15, 6, 12, 8, 14); break;
                case RefPose.TalkB: R = A(5, 15, 6, 12, 7, 12); L = A(-7, 15, -8, 12, -9, 12); break;
                case RefPose.Hold: R = A(5, 15, 6, 12, 3, 12); coinInHand = true; break;
                case RefPose.Flip: R = A(5, 15, 6, 19, 6, 23); break;
                case RefPose.Watch: L = A(-7, 15, -8, 12, -9, 10); R = A(5, 15, 6, 12, 7, 10); break;
                case RefPose.PointRight: R = A(5, 15, 7, 15, 10, 15); break;
                case RefPose.Receive: L = A(-7, 15, -7, 12, -3, 12); R = A(5, 15, 5, 12, 1, 12); break;
                case RefPose.Kick: L = A(-7, 15, -9, 14, -11, 14); R = A(5, 15, 7, 14, 9, 14); break;
                case RefPose.WalkA: R = A(5, 15, 5, 12, 6, 10); L = A(-7, 15, -7, 12, -7, 8); break;
                case RefPose.WalkB: L = A(-7, 15, -7, 12, -8, 10); R = A(5, 15, 5, 12, 5, 8); break;
            }
            DrawArm(b, L);
            DrawArm(b, R);
            if (coinInHand) { b.FillRect(R.H.x + 1, R.H.y + 3, 2, 1, GoldHi); b.Set(R.H.x, R.H.y + 3, GoldMid); }

            return Finish(b, cx, true);
        }

        const int RefCx = 18;
        static int SX(int dx) => RefCx + Mathf.RoundToInt(dx * 1.4f);
        static int SY(int y) => Mathf.RoundToInt(y * 4f / 3f);
        static Arm A(int sx, int sy, int ex, int ey, int hx, int hy) =>
            new Arm(SX(sx), SY(sy), SX(ex), SY(ey), SX(hx), SY(hy));

        static void DrawLeg(PixelCanvas b, int x, int lift)
        {
            b.FillRect(x, 2 + lift, 4, 2, Shoe);
            b.FillRect(x, 4 + lift, 4, 9 - lift, Pants);
            b.FillRect(x, 4 + lift, 1, 9 - lift, PantsHi);
            b.FillRect(x, 4 + lift, 4, 2, StripeB);           // black socks
        }

        static void DrawArm(PixelCanvas b, Arm a)
        {
            // Striped sleeve on the upper arm, then skin forearm and hand. Points are bottom-left of a 3x3 brush.
            b.Line(a.S.x, a.S.y, a.E.x, a.E.y, StripeW, 3);
            int mx = (a.S.x + a.E.x) / 2, my = (a.S.y + a.E.y) / 2;
            b.Line(mx, my, a.E.x, a.E.y, Skin, 3);
            b.FillRect(a.S.x, a.S.y + 1, 3, 1, StripeB);
            b.Line(a.E.x, a.E.y, a.H.x, a.H.y, Skin, 3);
            b.FillRect(a.H.x, a.H.y, 3, 3, SkinHi);
            b.FillRect(a.H.x + 2, a.H.y, 1, 3, Skin);
        }

        /// <summary>Right-edge shading, 1 px outline and ground shadow, like PlayerPainter.</summary>
        static PixelCanvas Finish(PixelCanvas body, int cx, bool shade)
        {
            int w = body.Width, h = body.Height;
            if (shade)
                for (int y = 2; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var p = body.Get(x, y);
                        if (p.a != 0 && body.Get(x + 1, y).a == 0) body.Set(x, y, Darken(p, 0.8f));
                    }
            var c = new PixelCanvas(w, h, Clear);
            for (int y = 0; y <= 3; y++)
                for (int x = -8; x <= 8; x++)
                    if (x * x / 64f + (y - 1.5f) * (y - 1.5f) / 3f <= 1f) c.Set(cx + x, y, Shadow);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (body.Get(x, y).a != 0) continue;
                    if (body.Get(x + 1, y).a != 0 || body.Get(x - 1, y).a != 0 ||
                        body.Get(x, y + 1).a != 0 || body.Get(x, y - 1).a != 0)
                        c.Set(x, y, Outline);
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (body.Get(x, y).a != 0) c.Set(x, y, body.Get(x, y));
            return c;
        }

        // =====================================================================
        // Cameraman (shoulder camera, 3/4 view facing right; flip for left)
        // =====================================================================

        public static PixelCanvas Cameraman(bool facingRight, int frame)
        {
            frame = ((frame % 2) + 2) % 2;
            if (!facingRight) return Cached("cam_l" + frame, () => FlipXAround(Cameraman(true, frame), CamCx));
            return Cached("cam_r" + frame, () => PaintCameraman(frame));
        }

        // Cameraman layout was authored at 24 px scale; these map it to player scale (x1.4 wide, x1.33 tall).
        const int CamCx = 15;
        static int CX(int dx) => CamCx + Mathf.RoundToInt(dx * 1.4f);
        static void CR(PixelCanvas b, int x, int y, int w, int h, Color32 c)
        {
            int x0 = CX(x), x1 = CX(x + w), y0 = SY(y), y1 = SY(y + h);
            b.FillRect(x0, y0, Mathf.Max(1, x1 - x0), Mathf.Max(1, y1 - y0), c);
        }
        static void CS(PixelCanvas b, int x, int y, Color32 c) => CR(b, x, y, 1, 1, c);
        static void CL(PixelCanvas b, int x0, int y0, int x1, int y1, Color32 c, int t) =>
            b.Line(CX(x0), SY(y0), CX(x1), SY(y1), c, 3);

        static void PaintCameramanBody(PixelCanvas b, int frame)
        {
            const int cx = 0;   // coordinates relative to the body centre; scaled to player size by CR/CL/CS
            var jeans = new Color32(58, 78, 118, 255);
            var jeansHi = new Color32(84, 106, 148, 255);
            var jacket = new Color32(70, 74, 86, 255);
            var jacketHi = new Color32(98, 104, 118, 255);
            var cam = new Color32(38, 38, 44, 255);
            var camHi = new Color32(78, 80, 90, 255);
            var lens = new Color32(110, 140, 182, 255);
            var cap = new Color32(28, 30, 36, 255);
            var skin = new Color32(170, 116, 80, 255);
            var tally = new Color32(232, 52, 52, 255);
            int bob = frame == 1 ? -1 : 0;

            // Legs in a wide, steady stance.
            CR(b, cx - 5, 2, 3, 1, Shoe); CR(b, cx + 2, 2, 3, 1, Shoe);
            CR(b, cx - 4, 3, 3, 6, jeans); CR(b, cx + 1, 3, 3, 6, jeans);
            CR(b, cx - 4, 3, 1, 6, jeansHi);
            CR(b, cx - 2, 8, 4, 2, jeans);
            // Jacket
            CR(b, cx - 4, 10 + bob, 8, 7, jacket);
            CR(b, cx - 5, 14 + bob, 10, 3, jacket);
            CR(b, cx - 4, 10 + bob, 1, 6, jacketHi);
            CR(b, cx - 4, 10 + bob, 8, 1, cam);          // jacket hem
            // Left (far) arm reaching forward to the lens grip.
            CL(b, cx - 4, 13 + bob, cx + 4, 14 + bob, jacketHi, 2);
            // Camera on the right shoulder, pointing right.
            int cy = 16 + bob;
            CR(b, cx + 2, cy, 8, 4, cam);
            CR(b, cx + 2, cy + 3, 8, 1, camHi);
            CR(b, cx + 10, cy, 3, 4, cam);               // lens barrel
            CR(b, cx + 13, cy, 1, 4, camHi);
            CR(b, cx + 13, cy + 1, 1, 2, lens);
            CR(b, cx + 4, cy + 4, 4, 1, cam);            // handle
            CS(b, cx + 3, cy + 4, cam); CS(b, cx + 8, cy + 4, cam);
            CS(b, cx + 8, cy + 2, tally);                     // recording light
            // Head turned to the right, eye pressed to the viewfinder.
            CR(b, cx - 3, 17 + bob, 5, 5, skin);
            CR(b, cx - 4, 18 + bob, 1, 2, skin);         // ear
            CS(b, cx - 3, 17 + bob, Darken(skin, 0.8f));
            CR(b, cx - 3, 21 + bob, 5, 2, cap);          // cap worn backwards
            CR(b, cx - 5, 21 + bob, 2, 1, cap);
            CR(b, cx + 1, cy + 1, 2, 2, cam);            // viewfinder at the eye
            // Right (near) arm up to the handle.
            CL(b, cx + 4, 14 + bob, cx + 5, 16 + bob, jacket, 2);
            CR(b, cx + 4, 16 + bob, 2, 1, skin);
        }

        static PixelCanvas PaintCameraman(int frame)
        {
            var b = new PixelCanvas(CamW, CamH, Clear);
            PaintCameramanBody(b, frame);
            return Finish(b, CamCx, true);
        }

        // =====================================================================
        // Coin
        // =====================================================================

        /// <summary>Small in-world coin, 8x8, spin frame 0..7 (0 = heads flat-on, 4 = tails flat-on).</summary>
        public static PixelCanvas CoinSmall(int frame)
        {
            frame = ((frame % CoinSpinFrames) + CoinSpinFrames) % CoinSpinFrames;
            return Cached("coin_s" + frame, () =>
            {
                var c = new PixelCanvas(CoinSmallSize, CoinSmallSize, Clear);
                float s = Mathf.Cos(frame * Mathf.PI * 2f / CoinSpinFrames);
                bool heads = s >= 0f;
                float a = Mathf.Abs(s);
                float rx = Mathf.Max(0.6f, 3f * a);
                const float cxf = 3.5f, cyf = 3.5f, ry = 3f;
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float dx = (x + 0.5f - 4f) / rx, dy = (y + 0.5f - 4f) / ry;
                        float d = dx * dx + dy * dy;
                        if (d > 1.05f) continue;
                        Color32 col;
                        if (a < 0.3f) col = (y % 2 == 0) ? GoldLo : GoldMid;      // edge-on: reeded rim
                        else if (d > 0.6f) col = heads ? GoldLo : GoldDark;
                        else col = heads ? GoldMid : GoldLo;
                        if (a >= 0.3f && d <= 0.6f && x + 0.5f < 4f && y + 0.5f > 4f) col = heads ? GoldHi : GoldMid;
                        c.Set(x, y, col);
                    }
                // sparkle on the flat faces
                if (a > 0.9f) c.Set(3, 5, GoldShine);
                return c;
            });
        }

        /// <summary>Small coin lying on the grass after landing (seen from the 3/4 camera).</summary>
        public static PixelCanvas CoinSmallFlat(bool heads)
        {
            return Cached("coin_flat" + heads, () =>
            {
                var c = new PixelCanvas(CoinSmallSize, 5, Clear);
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float dx = (x + 0.5f - 4f) / 3.6f, dy = (y + 0.5f - 2.5f) / 2.1f;
                        float d = dx * dx + dy * dy;
                        if (d > 0.85f) continue;
                        c.Set(x, y, d > 0.5f ? GoldLo : (heads ? GoldHi : GoldMid));
                    }
                c.FillRect(1, 0, 6, 1, GoldDark);
                c.Set(3, 3, GoldShine);
                return c;
            });
        }

        /// <summary>Soft ground shadow for the coin; size 0 (coin high up, small and faint) .. 3 (on the ground).</summary>
        public static PixelCanvas CoinShadow(int size)
        {
            size = Mathf.Clamp(size, 0, 3);
            return Cached("coin_sh" + size, () =>
            {
                var c = new PixelCanvas(8, 3, Clear);
                float rx = 1.5f + size * 0.8f;
                byte alpha = (byte)(50 + size * 20);
                for (int y = 0; y < 3; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float dx = (x + 0.5f - 4f) / rx, dy = (y + 0.5f - 1.5f) / 1.4f;
                        if (dx * dx + dy * dy <= 1f) c.Set(x, y, new Color32(0, 0, 0, alpha));
                    }
                return c;
            });
        }

        // ---- Large coin (dialogue box) ----

        static readonly string[] HelmetMask =
        {
            "......XXXXXXX.........",
            "....XXXXXXXXXXX.......",
            "...XXXXXXXXXXXXXX.....",
            "..XXXXXXXXXXXXXXXX....",
            ".XXXXXXXXXXXXXXXXXX...",
            ".XXXXXXXXXXXXXXXXXXX..",
            "XXXXXXXXXXXXXXXXXXXX..",
            "XXXXXX..XXXXXXXXXXX...",
            "XXXXX....XXXXXXXX.....",
            "XXXXXX..XXXXXXXXXXXXXX",
            "XXXXXXXXXXXXXXX.....XX",
            ".XXXXXXXXXXXXXXXXXXXXX",
            "..XXXXXXXXXXXXX.....XX",
            "....XXXXXXXXXX.XXXXXX.",
        };

        static readonly string[] PostMask =
        {
            "X............X",
            "X............X",
            "X....XXXX....X",
            "X...XX..XX...X",
            "X...XXXXXX...X",
            "X....XXXX....X",
            "XXXXXXXXXXXXXX",
            "......XX......",
            "......XX......",
            "......XX......",
            "......XX......",
            ".....XXXX.....",
        };

        /// <summary>Large coin, 32x32, heads (helmet) or tails (goal post), seen flat-on.</summary>
        public static PixelCanvas CoinLarge(bool heads)
        {
            return Cached("coin_L" + heads, () => PaintCoinFace(heads));
        }

        static PixelCanvas PaintCoinFace(bool heads)
        {
            const int N = CoinLargeSize;
            var c = new PixelCanvas(N, N, Clear);
            const float cc = 15.5f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - cc, dy = y - cc;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 15.6f) continue;
                    // light from the top-left
                    float lit = (-dx + dy) / 22f;
                    Color32 col;
                    if (r > 14.6f) col = GoldDark;                               // outer edge
                    else if (r > 12.6f)                                          // raised rim with reeding
                    {
                        col = lit > 0.2f ? GoldHi : lit < -0.3f ? GoldLo : GoldMid;
                        float ang = Mathf.Atan2(dy, dx);
                        if (r > 13.6f && Mathf.FloorToInt((ang + Mathf.PI) / (Mathf.PI * 2f) * 48f) % 2 == 0) col = Darken(col, 0.86f);
                    }
                    else if (r > 11.8f) col = lit > 0f ? GoldLo : GoldHi;        // inner bevel (inverse light)
                    else col = lit > 0.55f ? GoldHi : lit < -0.45f ? GoldLo : GoldMid; // field
                    c.Set(x, y, col);
                }
            // Emblem, raised: dark outline, bright fill, lit top-left inner edge, shaded bottom-right inner edge.
            string[] mask = heads ? HelmetMask : PostMask;
            int mw = mask[0].Length, mh = mask.Length;
            int ox = 16 - mw / 2, oy = 15 + mh / 2;
            bool M(int mx, int my) => mx >= 0 && my >= 0 && mx < mw && my < mh && mask[my][mx] == 'X';
            for (int my = -1; my <= mh; my++)
                for (int mx = -1; mx <= mw; mx++)
                {
                    int px = ox + mx, py = oy - my;
                    if (M(mx, my))
                    {
                        Color32 col = GoldHi;
                        if (!M(mx - 1, my) || !M(mx, my - 1)) col = GoldShine;
                        else if (!M(mx + 1, my) || !M(mx, my + 1)) col = GoldMid;
                        c.Set(px, py, col);
                    }
                    else if (M(mx - 1, my) || M(mx + 1, my) || M(mx, my - 1) || M(mx, my + 1) || M(mx - 1, my - 1))
                        c.Set(px, py, GoldDark);
                }
            if (heads)
            {
                // racing stripe along the shell
                for (int mx = 5; mx <= 15; mx++) { int my = mx < 8 ? 2 : mx < 13 ? 1 : 2; if (M(mx, my)) c.Set(ox + mx, oy - my - 1, GoldLo); }
            }
            // Five small stars around the bottom of the field (tails) / top (heads) as a mint mark.
            int sy = heads ? 4 : 27;
            for (int i = -2; i <= 2; i++)
            {
                int sx = 16 + i * 3;
                int yy = sy + (heads ? (i * i) / 2 : -(i * i) / 2);
                c.Set(sx, yy, GoldShine); c.Set(sx + 1, yy, GoldLo);
            }
            // highlight glint
            c.Set(9, 24, GoldShine); c.Set(8, 23, GoldShine); c.Set(10, 25, GoldShine);
            return c;
        }

        /// <summary>
        /// Large coin spinning end over end around its horizontal axis (like a real toss seen from the side):
        /// frame 0..7, 0 = starting face flat-on, 4 = the other face flat-on.
        /// </summary>
        public static PixelCanvas CoinLargeSpin(int frame, bool startHeads)
        {
            frame = ((frame % CoinSpinFrames) + CoinSpinFrames) % CoinSpinFrames;
            if (frame == 0) return CoinLarge(startHeads);
            if (frame == 4) return CoinLarge(!startHeads);
            return Cached("coin_Ls" + frame + startHeads, () =>
            {
                const int N = CoinLargeSize;
                float ang = frame * Mathf.PI * 2f / CoinSpinFrames;
                float s = Mathf.Cos(ang);
                bool heads = s >= 0f ? startHeads : !startHeads;
                float a = Mathf.Abs(s);
                var face = CoinLarge(heads);
                var c = new PixelCanvas(N, N, Clear);
                // Edge thickness: the side of the coin shows below or above the face as it tips.
                int thick = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(ang)) * 3f);
                int edgeDir = Mathf.Sin(ang) > 0 ? -1 : 1;
                float hh = Mathf.Max(1f, 15.6f * a);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = x - 15.5f;
                        float half = Mathf.Sqrt(Mathf.Max(0f, 15.6f * 15.6f - dx * dx)) / 15.6f; // 0..1 across
                        float dy = y - 15.5f;
                        // face ellipse
                        if (Mathf.Abs(dy) <= hh * half)
                        {
                            float fy = a > 0.05f ? 15.5f + dy / a : 15.5f;
                            var p = face.Get(x, Mathf.Clamp(Mathf.RoundToInt(fy), 0, N - 1));
                            if (p.a != 0) { c.Set(x, y, a < 0.5f ? Darken(p, 0.85f) : p); continue; }
                        }
                        // edge band
                        float ey = dy - edgeDir * thick;
                        if (thick > 0 && Mathf.Abs(ey) <= hh * half && half > 0.02f)
                            c.Set(x, y, (x % 2 == 0) ? GoldDark : GoldLo);
                    }
                return c;
            });
        }

        // =====================================================================
        // helpers
        // =====================================================================

        static PixelCanvas FlipX(PixelCanvas src)
        {
            var c = new PixelCanvas(src.Width, src.Height, Clear);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                    c.Set(src.Width - 1 - x, y, src.Get(x, y));
            return c;
        }

        /// <summary>Mirror around a pivot column so the feet stay on the same pixel.</summary>
        static PixelCanvas FlipXAround(PixelCanvas src, int pivotX)
        {
            var c = new PixelCanvas(src.Width, src.Height, Clear);
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                {
                    int nx = 2 * pivotX - x;
                    c.Set(nx, y, src.Get(x, y));
                }
            return c;
        }

        static Color32 Darken(Color32 c, float f) =>
            new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
    }
}
