using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Code-drawn, animated football players (sandbox safe: no native Unity calls).
    ///
    /// Every frame is rendered from a posed skeleton (PlayerRigs) as a tiny 3D model: legs and arms are
    /// capsules, the torso is a tapered cylinder with shoulder pads, the helmet is a shell with stripe,
    /// face mask and ear hole, all z-buffered and projected into the 3/4 Legend Bowl style view
    /// (screen y = height + 0.5 x depth). Then the pixel art passes run: shading bands, dark lines where
    /// parts overlap, a 1 px silhouette outline and a soft ground shadow.
    ///
    /// Canvas 48x52, ground point between the feet at pixel (24, 18): use Pivot01.
    /// Results are cached: never modify a returned canvas.
    /// </summary>
    public static class PlayerArt
    {
        public const int W = 48, H = 52, PivotX = 24, PivotY = 18;
        public static readonly Vector2 Pivot01 = new Vector2(PivotX / (float)W, PivotY / (float)H);

        public static int FrameCount(PlayerPose p) => PlayerRigs.FrameCount(p);
        public static float FrameSeconds(PlayerPose p) => PlayerRigs.FrameSeconds(p);
        public static bool Loops(PlayerPose p) => PlayerRigs.Loops(p);

        static readonly Dictionary<string, PixelCanvas> cache = new Dictionary<string, PixelCanvas>();

        /// <summary>One animation frame for one uniform + jersey number. Cached; do not modify the result.</summary>
        public static PixelCanvas Frame(TeamColors colors, PlayerPose pose, PlayerFacing facing, int frame, int number, bool hasBall = false)
        {
            int n = PlayerRigs.FrameCount(pose);
            frame = ((frame % n) + n) % n;
            string key = Key(colors, pose, facing, frame, number, hasBall);
            if (cache.TryGetValue(key, out var c)) return c;
            c = Colorize(GetTemplate(pose, facing, frame, hasBall), colors, number);
            cache[key] = c;
            return c;
        }

        /// <summary>Same as Frame, also returns the pivot (0..1) for Sprite creation.</summary>
        public static PixelCanvas Frame(TeamColors colors, PlayerPose pose, PlayerFacing facing, int frame, int number, bool hasBall, out Vector2 pivot01)
        {
            pivot01 = Pivot01;
            return Frame(colors, pose, facing, frame, number, hasBall);
        }

        public static string Key(TeamColors c, PlayerPose pose, PlayerFacing facing, int frame, int number, bool ball) =>
            UniformKey(c) + "|" + (int)pose + "|" + (int)facing + "|" + frame + "|" + number + (ball ? "|b" : "");

        public static string UniformKey(TeamColors c) =>
            Hex(c.Helmet) + Hex(c.HelmetStripe) + Hex(c.Jersey) + Hex(c.JerseyTrim) + Hex(c.Pants) + Hex(c.Socks) + Hex(c.Skin) + ":" + c.Build + ":" + c.Appearance;

        static string Hex(Color32 c) => c.r.ToString("x2") + c.g.ToString("x2") + c.b.ToString("x2");

        public static void ClearCache() { cache.Clear(); templates.Clear(); }

        /// <summary>Facing from a velocity on the field (x = across to the right, y = up the screen).</summary>
        public static PlayerFacing FacingFrom(float vx, float vy, PlayerFacing fallback)
        {
            if (vx * vx + vy * vy < 1e-6f) return fallback;
            double a = Math.Atan2(vx, vy) * 180.0 / Math.PI;   // 0 = up, 90 = right
            if (a < 0) a += 360.0;
            int idx = (int)Math.Floor((a + 22.5) / 45.0) % 8;
            return (PlayerFacing)idx;
        }

        // ------------------------------------------------------------------ football

        static PixelCanvas ballAcross, ballAlong;

        /// <summary>A football lying on the field (for the spot / dead ball), 11x9 with its own soft shadow.
        /// pointsUp = laces running up the screen (ball spotted for the snap).</summary>
        public static PixelCanvas Football(bool pointsUp, out Vector2 pivot01)
        {
            pivot01 = new Vector2(0.5f, 2.5f / 9f);
            ref PixelCanvas slot = ref (pointsUp ? ref ballAlong : ref ballAcross);
            if (slot != null) return slot;
            var c = new PixelCanvas(11, 9, new Color32(0, 0, 0, 0));
            var sh = new Color32(0, 0, 0, 70);
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 11; x++)
                {
                    float dx = (x + 0.5f - 5.5f) / (pointsUp ? 3.2f : 5.0f), dy = (y + 0.5f - 2.2f) / 1.9f;
                    if (dx * dx + dy * dy <= 1f) c.Set(x, y, sh);
                }
            var brown = new Color32(132, 70, 34, 255); var dark = new Color32(84, 42, 20, 255);
            var hi = new Color32(176, 102, 54, 255); var lace = new Color32(240, 236, 226, 255); var ol = new Color32(30, 18, 12, 255);
            float rx = pointsUp ? 2.2f : 4.0f, ry = pointsUp ? 3.0f : 2.0f, cx = 5.5f, cy = 4.6f;
            var body = new bool[11, 9];
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 11; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    body[x, y] = dx * dx + dy * dy <= 1f;
                }
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 11; x++)
                {
                    if (!body[x, y]) continue;
                    bool edgeR = x + 1 >= 11 || !body[x + 1, y], edgeD = y - 1 < 0 || !body[x, y - 1];
                    bool edgeL = x - 1 < 0 || !body[x - 1, y], edgeU = y + 1 >= 9 || !body[x, y + 1];
                    Color32 col = brown;
                    if (edgeR || edgeD) col = dark; else if (edgeL || edgeU) col = hi;
                    c.Set(x, y, col);
                }
            if (pointsUp) { c.Set(5, 4, lace); c.Set(5, 5, lace); c.Set(5, 3, lace); c.Set(4, 4, lace); c.Set(6, 4, lace); c.Set(4, 5, lace); c.Set(6, 5, lace); }
            else { c.Set(4, 5, lace); c.Set(5, 5, lace); c.Set(6, 5, lace); c.Set(4, 6, lace); c.Set(6, 6, lace); c.Set(5, 6, lace); }
            // outline
            var copy = (Color32[])c.Pixels.Clone();
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 11; x++)
                {
                    if (body[x, y]) continue;
                    bool near = (x > 0 && body[x - 1, y]) || (x < 10 && body[x + 1, y]) || (y > 0 && body[x, y - 1]) || (y < 8 && body[x, y + 1]);
                    if (near) copy[y * 11 + x] = ol;
                }
            Array.Copy(copy, c.Pixels, copy.Length);
            slot = c;
            return c;
        }

        // ------------------------------------------------------------------ renderer
        //
        // Frames are rendered once per (pose, facing, frame, ball) into a uniform-independent TEMPLATE that stores,
        // per pixel, a material (helmet, jersey, skin...), a brightness and an outline mix, plus where the jersey
        // number decal falls. Colorize() then palette-swaps any uniform + number in a few microseconds, so 22
        // players with their own numbers and skin tones cost almost nothing.

        const float K = 0.36f;   // how much depth shows at shoulder height (3/4 view)

        public enum Mat : byte { None, Helmet, Stripe, Jersey, Trim, Pants, Socks, Skin, Shoe, Mask, Ball, Lace, Outline, Shadow, HelmetHole }

        public class Template
        {
            public readonly Mat[] mat = new Mat[W * H];
            public readonly byte[] k = new byte[W * H];      // brightness x100
            public readonly byte[] mix = new byte[W * H];    // outline mix 0..255
            public readonly sbyte[] nu = new sbyte[W * H];   // number decal: column offset from the centre line
            public readonly sbyte[] ngy = new sbyte[W * H];  // number decal: row from the top of the digits (-128 = none)
        }

        static readonly Dictionary<int, Template> templates = new Dictionary<int, Template>();

        public static Template GetTemplate(PlayerPose pose, PlayerFacing facing, int frame, bool hasBall)
        {
            int n = PlayerRigs.FrameCount(pose);
            frame = ((frame % n) + n) % n;
            int key = ((((int)pose * 8 + (int)facing) * 16 + frame) * 2) + (hasBall ? 1 : 0);
            if (templates.TryGetValue(key, out var t)) return t;
            t = RenderTemplate(pose, facing, frame, hasBall);
            templates[key] = t;
            return t;
        }

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 OutlineCol = new Color32(18, 16, 22, 255);
        static readonly Color32 ShadowCol = new Color32(0, 0, 0, 78);
        static readonly Color32 ShoeCol = new Color32(30, 30, 36, 255);
        static readonly Color32 MaskCol = new Color32(146, 148, 158, 255);
        static readonly Color32 MaskLight = new Color32(178, 180, 188, 255);
        static readonly Color32 BallBrown = new Color32(132, 70, 34, 255);
        static readonly Color32 LaceCol = new Color32(240, 236, 226, 255);

        /// <summary>Palette-swap a template into a finished canvas (uncached; Frame() caches).</summary>
        public static PixelCanvas Colorize(Template t, TeamColors tc, int number)
        {
            var c = new PixelCanvas(W, H, Clear);
            Colorize(t, tc, number, c.Pixels, 0, W);
            return c;
        }

        /// <summary>Palette-swap into any pixel buffer (bottom-up rows), at column offset x0 of a buffer with the given row stride.</summary>
        public static void Colorize(Template t, TeamColors tc, int number, Color32[] dst, int x0, int stride)
        {
            string num = number >= 0 ? Math.Min(99, number).ToString() : "";
            int shift = num.Length == 1 ? 1 : 3;
            Color32 numCol = Contrast(tc.JerseyTrim, tc.Jersey);
            Color32 mask = Lum(tc.Helmet) < 90 ? MaskLight : MaskCol;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    Mat m = t.mat[i];
                    Color32 col;
                    if (m == Mat.None) { dst[y * stride + x0 + x] = Clear; continue; }
                    if (m == Mat.Shadow) { dst[y * stride + x0 + x] = ShadowCol; continue; }
                    if (m == Mat.Outline) { dst[y * stride + x0 + x] = OutlineCol; continue; }
                    bool numPx = num.Length > 0 && t.ngy[i] != -128 && NumPixel(num, t.nu[i] + shift, t.ngy[i]);
                    if (numPx) col = numCol;
                    else
                    {
                        switch (m)
                        {
                            case Mat.Helmet: col = tc.Helmet; break;
                            case Mat.HelmetHole: col = Scale(tc.Helmet, 0.45f); break;
                            case Mat.Stripe: col = tc.HelmetStripe; break;
                            case Mat.Jersey: col = tc.Jersey; break;
                            case Mat.Trim: col = tc.JerseyTrim; break;
                            case Mat.Pants: col = tc.Pants; break;
                            case Mat.Socks: col = tc.Socks; break;
                            case Mat.Skin: col = tc.Skin; break;
                            case Mat.Shoe: col = ShoeCol; break;
                            case Mat.Mask: col = mask; break;
                            case Mat.Ball: col = BallBrown; break;
                            case Mat.Lace: col = LaceCol; break;
                            default: col = tc.Jersey; break;
                        }
                        int kk = t.k[i];
                        if (kk != 100)
                        {
                            float f = kk / 100f;
                            int add = kk > 140 ? 34 : 0;
                            if (kk > 140) f = 1.3f;
                            col = Scale(col, f, add);
                        }
                    }
                    if (t.mix[i] != 0) col = Mix(col, OutlineCol, t.mix[i] / 255f);
                    col.a = 255;
                    dst[y * stride + x0 + x] = col;
                }
        }

        struct Px
        {
            public Mat m; public float k;
            public Px(Mat m, float k = 1f) { this.m = m; this.k = k; }
            public Px Times(float f) => new Px(m, k * f);
        }

        enum G { None = 0, LegL, LegR, Torso, Head, ArmL, ArmR, Ball }

        class Ctx
        {
            public Mat[] mat = new Mat[W * H];
            public float[] kk = new float[W * H];
            public float[] zb = new float[W * H];
            public byte[] grp = new byte[W * H];
            public byte[] flat = new byte[W * H];     // 1 = gets right/bottom edge shading (capsules)
            public sbyte[] nu = new sbyte[W * H];
            public sbyte[] ngy = new sbyte[W * H];
            public float ca, sa;                       // facing rotation
        }

        // body -> world (wx east, wy north, z up)
        static void World(Ctx c, P3 p, out float wx, out float wy, out float z)
        {
            wx = p.x * c.ca + p.y * c.sa;
            wy = -p.x * c.sa + p.y * c.ca;
            z = p.z;
        }

        // Ground depth shows more near the turf (the field itself is drawn top-down), less up at the shoulders:
        // a player lying on the field covers his real length, a standing player keeps a compact 3/4 look.
        static float DepthScale(float z) => K + 0.5f * Math.Max(0f, 1f - z / 9f);

        static void Screen(Ctx c, P3 p, out float sx, out float sy, out float close)
        {
            World(c, p, out float wx, out float wy, out float z);
            sx = wx; sy = z + wy * DepthScale(z); close = -wy + z * K;
        }

        static void Plot(Ctx c, float sx, float sy, float close, Px px, G g, sbyte nu = 0, sbyte ngy = -128)
        {
            int x = (int)Math.Floor(sx + PivotX), y = (int)Math.Floor(sy + PivotY);
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            if (close <= c.zb[i]) return;
            c.zb[i] = close; c.mat[i] = px.m; c.kk[i] = px.k; c.grp[i] = (byte)g; c.flat[i] = 0;
            c.nu[i] = nu; c.ngy[i] = ngy;
        }

        // analytic capsule: z = closeness of the axis point + bulge
        static void Capsule(Ctx c, P3 a, P3 b, float r, G g, Func<float, Px> color)
        {
            Screen(c, a, out float ax, out float ay, out float az);
            Screen(c, b, out float bx, out float by, out float bz);
            int x0 = (int)Math.Floor(Math.Min(ax, bx) - r - 1) + PivotX, x1 = (int)Math.Ceiling(Math.Max(ax, bx) + r + 1) + PivotX;
            int y0 = (int)Math.Floor(Math.Min(ay, by) - r - 1) + PivotY, y1 = (int)Math.Ceiling(Math.Max(ay, by) + r + 1) + PivotY;
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            for (int py = Math.Max(0, y0); py <= Math.Min(H - 1, y1); py++)
                for (int px = Math.Max(0, x0); px <= Math.Min(W - 1, x1); px++)
                {
                    float sx = px + 0.5f - PivotX, sy = py + 0.5f - PivotY;
                    float t = len2 < 1e-6f ? 0f : ((sx - ax) * dx + (sy - ay) * dy) / len2;
                    t = Math.Max(0f, Math.Min(1f, t));
                    float qx = ax + dx * t - sx, qy = ay + dy * t - sy;
                    float d2 = qx * qx + qy * qy;
                    if (d2 > r * r) continue;
                    float close = az + (bz - az) * t + (float)Math.Sqrt(r * r - d2);
                    int i = py * W + px;
                    if (close <= c.zb[i]) continue;
                    Px p = color(t);
                    c.zb[i] = close; c.mat[i] = p.m; c.kk[i] = p.k; c.grp[i] = (byte)g; c.flat[i] = 1; c.ngy[i] = -128;
                }
        }

        static readonly P3 Light = new P3(-0.55f, -0.35f, 0.76f);   // world space, upper left, toward camera

        static Px Lit(Px p, float wnx, float wny, float wnz)
        {
            float d = wnx * Light.x + wny * Light.y + wnz * Light.z;
            if (d > 0.62f) return p.Times(1.16f);
            if (d < -0.05f) return p.Times(0.74f);
            return p;
        }

        static void WorldVec(Ctx c, P3 v, out float x, out float y, out float z)
        {
            x = v.x * c.ca + v.y * c.sa; y = -v.x * c.sa + v.y * c.ca; z = v.z;
        }

        static Template RenderTemplate(PlayerPose pose, PlayerFacing facing, int frame, bool hasBall)
        {
            bool left = facing == PlayerFacing.Left || facing == PlayerFacing.UpLeft || facing == PlayerFacing.DownLeft;
            // the ball is tucked in the arm nearer the camera: mirror the rig for left facings
            Rig r = PlayerRigs.Build(pose, frame, hasBall, true);
            if (left) Mirror(r);
            if (!hasBall && pose != PlayerPose.StanceCenter) r.Ball = false;

            var c = new Ctx();
            for (int i = 0; i < c.zb.Length; i++) { c.zb[i] = float.NegativeInfinity; c.ngy[i] = -128; }
            double ang = (int)facing * 45.0 * Math.PI / 180.0;
            c.ca = (float)Math.Cos(ang); c.sa = (float)Math.Sin(ang);

            float FarK(P3 p) { World(c, p, out _, out float wy, out _); return wy > 3.0f ? 0.84f : 1f; }

            // ---- legs
            void Leg(P3 hip, P3 knee, P3 foot, G g)
            {
                float fk = FarK(knee);
                P3 kneeLow = P3.Lerp(knee, foot, 0.22f);
                Capsule(c, hip, kneeLow, 2.0f, g, t => new Px(Mat.Pants, fk));
                Capsule(c, kneeLow, foot, 1.45f, g, t => t < 0.12f ? new Px(Mat.Pants, fk * 0.86f) : new Px(Mat.Socks, fk));
                // shoe: from the ankle a little forward along the ground
                P3 toe = foot + new P3(0, 1.7f, -0.4f);
                if (foot.z > 3.5f) toe = foot + new P3(0, 0.9f, -1.2f);
                Capsule(c, foot + new P3(0, -0.5f, -0.3f), toe, 1.35f, g, t => new Px(Mat.Shoe, t > 0.6f ? 2.4f : 1f));
            }
            Leg(r.HipL, r.KneeL, r.FootL, G.LegL);
            Leg(r.HipR, r.KneeR, r.FootR, G.LegR);

            // ---- torso frame
            P3 axis = (r.Chest - r.Pelvis).Normalized;
            P3 lat = new P3(1, 0, 0);
            P3 fwd = axis.Cross(lat).Normalized;     // standing: (0,1,0)

            // pants trunk
            Tube(c, r.Pelvis - axis * 1.6f, r.Pelvis + axis * 2.4f, 3.9f, 2.8f, 4.1f, 2.9f, lat, fwd, G.Torso, p => new Px(Mat.Pants), null);
            // jersey body + shoulder pads; the number is a decal in body coordinates so it never swims between frames
            P3 j0 = r.Pelvis + axis * 2.0f, j1 = r.Chest - axis * 0.4f;
            WorldVec(c, fwd, out float ffx, out float ffy, out float ffz);
            float frontness = -ffy + ffz * K;            // > 0: chest faces the camera
            bool showNum = Math.Abs(ffx) < 0.8f;
            P3 pel = r.Pelvis;
            float numTop = (r.Chest - r.Pelvis).Length - 2.6f;   // top row of the digits, measured along the body axis
            bool Decal(P3 p, out sbyte nu, out sbyte ngy)
            {
                nu = 0; ngy = -128;
                if (!showNum) return false;
                P3 d = p - pel;
                float depth = d.Dot(fwd);
                if (frontness >= 0 ? depth < 0.6f : depth > -0.6f) return false;
                float x = d.Dot(lat);
                float u = frontness >= 0 ? -x : x;            // screen-right positive on front and back
                int gy = (int)Math.Floor(numTop - d.Dot(axis));
                if (gy < 0 || gy > 4) return false;
                int q = (int)Math.Floor(u + 0.5f);
                if (q < -5 || q > 5) return false;
                nu = (sbyte)q; ngy = (sbyte)gy;
                return true;
            }
            Tube(c, j0, j1, 4.4f, 2.9f, 5.8f, 3.3f, lat, fwd, G.Torso, p => new Px(Mat.Jersey), Decal);
            Pads(c, r.Chest - axis * 0.8f, axis, lat, fwd, Decal);

            // ---- arms
            void Arm(P3 sh, P3 el, P3 hand, G g)
            {
                float fk = FarK(el);
                Capsule(c, sh, el, 1.75f, g, t => t < 0.52f ? new Px(Mat.Jersey, fk) : t < 0.68f ? new Px(Mat.Trim, fk) : new Px(Mat.Skin, fk));
                Capsule(c, el, hand, 1.4f, g, t => new Px(Mat.Skin, fk));
                Capsule(c, hand, hand, 1.55f, g, t => new Px(Mat.Skin, fk * 0.9f));
            }

            // ---- head, ball and arms (the z-buffer sorts them)
            Helmet(c, r);
            Arm(r.ShoulderL, r.ElbowL, r.HandL, G.ArmL);
            Arm(r.ShoulderR, r.ElbowR, r.HandR, G.ArmR);
            if (r.Ball) Ball(c, r.BallPos, r.BallAlongBody ? fwd : lat, r.BallAlongBody ? lat : fwd);

            return Finish(c, r);
        }

        static void Mirror(Rig r)
        {
            void M(ref P3 p) { p.x = -p.x; }
            M(ref r.Pelvis); M(ref r.Chest); M(ref r.Head); M(ref r.BallPos);
            // swap sides so the left limbs stay on the left of the mirrored body
            P3 t;
            t = r.FootL; r.FootL = r.FootR; r.FootR = t; M(ref r.FootL); M(ref r.FootR);
            t = r.HandL; r.HandL = r.HandR; r.HandR = t; M(ref r.HandL); M(ref r.HandR);
            t = r.KneeHintL; r.KneeHintL = r.KneeHintR; r.KneeHintR = t; M(ref r.KneeHintL); M(ref r.KneeHintR);
            t = r.ElbowHintL; r.ElbowHintL = r.ElbowHintR; r.ElbowHintR = t; M(ref r.ElbowHintL); M(ref r.ElbowHintR);
            r.Solve();
        }

        delegate bool DecalFn(P3 p, out sbyte nu, out sbyte ngy);

        // tapered elliptic tube between two centres
        static void Tube(Ctx c, P3 a, P3 b, float rl0, float rd0, float rl1, float rd1, P3 lat, P3 fwd, G g,
                         Func<P3, Px> color, DecalFn decal)
        {
            float len = (b - a).Length;
            P3 ax = (b - a).Normalized;
            int steps = Math.Max(2, (int)(len * 4));
            for (int s = 0; s <= steps; s++)
            {
                float v = len * s / steps, k = s / (float)steps;
                float rl = rl0 + (rl1 - rl0) * k, rd = rd0 + (rd1 - rd0) * k;
                P3 cen = a + ax * v;
                const int ring = 96;
                for (int q = 0; q < ring; q++)
                {
                    float psi = q * (float)(Math.PI * 2) / ring;
                    float cs = (float)Math.Cos(psi), sn = (float)Math.Sin(psi);
                    P3 p = cen + fwd * (rd * cs) + lat * (rl * sn);
                    P3 n = (fwd * (cs / rd) + lat * (sn / rl)).Normalized;
                    WorldVec(c, n, out float nx, out float ny, out float nz);
                    if (-ny + nz * K < -0.25f) continue;
                    sbyte nu = 0, ngy = -128;
                    if (decal != null) decal(p, out nu, out ngy);
                    Screen(c, p, out float sx, out float sy, out float close);
                    Plot(c, sx, sy, close, Lit(color(p), nx, ny, nz), g, nu, ngy);
                }
            }
        }

        static float Sq(float v) => Math.Sign(v) * (float)Math.Pow(Math.Abs(v), 0.7);

        static void Pads(Ctx c, P3 cen, P3 axis, P3 lat, P3 fwd, DecalFn decal)
        {
            // squarish ellipsoid: lateral 7.3, depth 3.6, height 2.0
            for (int i = 0; i <= 28; i++)
            {
                float th = (float)(Math.PI * i / 28.0) - (float)(Math.PI / 2);   // latitude
                for (int j = 0; j < 80; j++)
                {
                    float ph = (float)(Math.PI * 2 * j / 80.0);
                    float ct = (float)Math.Cos(th), st = (float)Math.Sin(th);
                    float cp = (float)Math.Cos(ph), sp = (float)Math.Sin(ph);
                    float ex = Sq(ct) * Sq(sp), ey = Sq(ct) * Sq(cp), ez = Sq(st);
                    P3 p = cen + lat * (7.3f * ex) + fwd * (3.6f * ey) + axis * (2.0f * ez);
                    P3 n = (lat * (ct * sp / 7.3f) + fwd * (ct * cp / 3.6f) + axis * (st / 2.0f)).Normalized;
                    WorldVec(c, n, out float nx, out float ny, out float nz);
                    if (-ny + nz * K < -0.3f) continue;
                    decal(p, out sbyte nu, out sbyte ngy);
                    Screen(c, p, out float sx, out float sy, out float close);
                    Plot(c, sx, sy, close, Lit(new Px(Mat.Jersey), nx, ny, nz), G.Torso, nu, ngy);
                }
            }
        }

        static void Helmet(Ctx c, Rig r)
        {
            P3 bodyAxis = (r.Chest - r.Pelvis).Normalized;
            P3 up = (bodyAxis + new P3(0, 0, 1) * 1.4f).Normalized;     // keep the head looking up the field
            P3 lat = new P3(1, 0, 0);
            P3 fwd = up.Cross(lat).Normalized;
            P3 cen = r.Head + up * 0.9f;
            const float rx = 4.7f, ry = 4.9f, rz = 4.1f;
            for (int i = 0; i <= 40; i++)
            {
                float th = (float)(Math.PI * i / 40.0) - (float)(Math.PI / 2);
                for (int j = 0; j < 120; j++)
                {
                    float ph = (float)(Math.PI * 2 * j / 120.0);
                    float ct = (float)Math.Cos(th), st = (float)Math.Sin(th);
                    float nxl = ct * (float)Math.Sin(ph), nyf = ct * (float)Math.Cos(ph), nzu = st;  // unit sphere, local
                    if (nzu < -0.62f && nyf < 0.35f) continue;   // open at the neck
                    P3 p = cen + lat * (rx * nxl) + fwd * (ry * nyf) + up * (rz * nzu);
                    P3 n = (lat * (nxl / rx) + fwd * (nyf / ry) + up * (nzu / rz)).Normalized;
                    WorldVec(c, n, out float wx, out float wy, out float wz);
                    if (-wy + wz * K < -0.2f) continue;
                    Screen(c, p, out float sx, out float sy, out float close);
                    bool faceZone = nyf > 0.4f && nzu < 0.3f && nzu > -0.8f && Math.Abs(nxl) < 0.7f;
                    if (faceZone)
                    {
                        // shadow under the brim, then the face
                        Plot(c, sx, sy, close, new Px(Mat.Skin, nzu > -0.08f ? 0.55f : 1f), G.Head);
                        continue;
                    }
                    Px col;
                    if (Math.Abs(nxl) < 0.17f) col = new Px(Mat.Stripe);
                    else if (Math.Abs(nxl) > 0.9f && Math.Abs(nyf) < 0.22f && nzu < 0.05f && nzu > -0.4f) col = new Px(Mat.HelmetHole);
                    else col = new Px(Mat.Helmet);
                    Px lit = Lit(col, wx, wy, wz);
                    float d = wx * Light.x + wy * Light.y + wz * Light.z;
                    if (d > 0.9f && col.m == Mat.Helmet) lit = new Px(Mat.Helmet, 1.5f);   // specular glint
                    Plot(c, sx, sy, close, lit, G.Head);
                }
            }
            // face mask bars: thin capsules floating just in front of the face opening
            P3 S(float nx, float nz)
            {
                float ny = (float)Math.Sqrt(Math.Max(0.0, 1.0 - nx * nx - nz * nz));
                return cen + lat * (rx * nx * 1.12f) + fwd * (ry * ny * 1.12f) + up * (rz * nz * 1.12f);
            }
            Capsule(c, S(-0.62f, -0.34f), S(0.62f, -0.34f), 0.55f, G.Head, t => new Px(Mat.Mask));
            Capsule(c, S(0f, -0.3f), S(0f, -0.82f), 0.55f, G.Head, t => new Px(Mat.Mask));
            Capsule(c, S(-0.72f, -0.05f), S(-0.62f, -0.6f), 0.55f, G.Head, t => new Px(Mat.Mask));
            Capsule(c, S(0.72f, -0.05f), S(0.62f, -0.6f), 0.55f, G.Head, t => new Px(Mat.Mask));
        }

        static void Ball(Ctx c, P3 cen, P3 along, P3 side)
        {
            P3 up = along.Cross(side).Normalized;
            if (up.z < 0) up = up * -1f;
            for (int i = 0; i <= 16; i++)
            {
                float th = (float)(Math.PI * i / 16.0) - (float)(Math.PI / 2);
                for (int j = 0; j < 40; j++)
                {
                    float ph = (float)(Math.PI * 2 * j / 40.0);
                    float ct = (float)Math.Cos(th), st = (float)Math.Sin(th);
                    float a = st, s = ct * (float)Math.Cos(ph), u = ct * (float)Math.Sin(ph);
                    P3 p = cen + along * (2.9f * a) + side * (1.8f * s) + up * (1.9f * u);
                    P3 n = (along * (a / 2.9f) + side * (s / 1.8f) + up * (u / 1.9f)).Normalized;
                    WorldVec(c, n, out float wx, out float wy, out float wz);
                    bool lace = u > 0.8f && Math.Abs(a) < 0.45f;
                    Screen(c, p + n * 0.3f, out float sx, out float sy, out float close);
                    Plot(c, sx, sy, close + 0.6f, lace ? new Px(Mat.Lace) : Lit(new Px(Mat.Ball), wx, wy, wz), G.Ball);
                }
            }
        }

        static Template Finish(Ctx c, Rig r)
        {
            var grp = c.grp;
            var k = (float[])c.kk.Clone();
            // 1) capsule parts: shade right/bottom edges, light the upper left (light comes from the upper left)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (grp[i] == 0 || c.flat[i] == 0) continue;
                    bool rEdge = x + 1 >= W || grp[i + 1] != grp[i];
                    bool dEdge = y == 0 || grp[i - W] != grp[i];
                    bool lEdge = x == 0 || grp[i - 1] != grp[i];
                    bool uEdge = y + 1 >= H || grp[i + W] != grp[i];
                    if (rEdge || dEdge) k[i] = c.kk[i] * 0.76f;
                    else if ((lEdge || uEdge) && !(lEdge && uEdge)) k[i] = c.kk[i] * 1.1f;
                }
            var t = new Template();
            // 2) dark line where a nearer part overlaps a farther one (drawn on the farther part's pixel)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (grp[i] == 0) continue;
                    for (int q = 0; q < 4; q++)
                    {
                        int nx = x + (q == 0 ? 1 : q == 1 ? -1 : 0), ny = y + (q == 2 ? 1 : q == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int j = ny * W + nx;
                        if (grp[j] == 0 || grp[j] == grp[i]) continue;
                        if (c.zb[j] > c.zb[i] + 1.2f) { t.mix[i] = 158; break; }
                    }
                }
            // 3) ground shadow, silhouette outline, body
            Shadow(t, c, r);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (grp[i] != 0) continue;
                    bool near = (x > 0 && grp[i - 1] != 0) || (x < W - 1 && grp[i + 1] != 0) ||
                                (y > 0 && grp[i - W] != 0) || (y < H - 1 && grp[i + W] != 0);
                    if (near) t.mat[i] = Mat.Outline;
                }
            for (int i = 0; i < W * H; i++)
            {
                t.ngy[i] = -128;
                if (grp[i] == 0) continue;
                t.mat[i] = c.mat[i];
                t.k[i] = (byte)Math.Max(1, Math.Min(255, (int)Math.Round(k[i] * 100f)));
                t.nu[i] = c.nu[i]; t.ngy[i] = c.ngy[i];
            }
            return t;
        }

        static void Shadow(Template t, Ctx c, Rig r)
        {
            void Blob(P3 p, float rx, float ry)
            {
                World(c, new P3(p.x, p.y, 0), out float wx, out float wy, out _);
                float sx = wx, sy = wy * DepthScale(0f);
                int x0 = Math.Max(0, (int)(sx - rx - 1) + PivotX), x1 = Math.Min(W - 1, (int)(sx + rx + 1) + PivotX);
                int y0 = Math.Max(0, (int)(sy - ry - 1) + PivotY), y1 = Math.Min(H - 1, (int)(sy + ry + 1) + PivotY);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f - PivotX - sx) / rx, dy = (y + 0.5f - PivotY - sy) / ry;
                        if (dx * dx + dy * dy <= 1f) t.mat[y * W + x] = Mat.Shadow;
                    }
            }
            Blob(r.Pelvis, 6.6f, 2.7f);
            Blob(P3.Lerp(r.Pelvis, r.Chest, 0.5f), 6.2f, 2.6f);
            Blob(r.Chest, 6.0f, 2.6f);
            Blob(r.FootL, 2.6f, 1.6f); Blob(r.FootR, 2.6f, 1.6f);
            if (r.Head.z < 12f) Blob(r.Head, 4.4f, 2.2f);
        }

        // ------------------------------------------------------------------ jersey numbers (3x5 digits)

        static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
            "111100111001111", "111100111101111", "111001001010010", "111101111101111", "111101111001111",
        };

        static int NumWidth(string s) => s.Length * 4 - 1;

        static bool NumPixel(string s, int gx, int gy)
        {
            // gy counts down from the top of the digits
            if (gy < 0 || gy >= 5 || gx < 0) return false;
            int d = gx / 4, col = gx % 4;
            if (d >= s.Length || col == 3) return false;
            int digit = s[d] - '0';
            return Digits[digit][gy * 3 + col] == '1';
        }


        // ------------------------------------------------------------------ colour helpers

        public static Color32 Scale(Color32 c, float f, int add = 0) =>
            new Color32((byte)Math.Min(255, c.r * f + add), (byte)Math.Min(255, c.g * f + add), (byte)Math.Min(255, c.b * f + add), c.a);

        static Color32 Mix(Color32 a, Color32 b, float t) =>
            new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);

        static float Lum(Color32 c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        /// <summary>Number colour: the trim colour unless it is too close to the jersey, then white or near black.</summary>
        static Color32 Contrast(Color32 trim, Color32 jersey)
        {
            if (Math.Abs(Lum(trim) - Lum(jersey)) >= 70f) return trim;
            return Lum(jersey) > 140f ? new Color32(28, 28, 34, 255) : new Color32(244, 244, 238, 255);
        }
    }
}
