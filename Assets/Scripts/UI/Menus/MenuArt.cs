using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Menu backdrops and the PRO PIXEL FOOTBALL wordmark, drawn by code. Static layers are painted once
    /// and cached; the screens only add the cheap animated bits (light cones, glow) every frame.
    /// Sandbox-safe.
    /// </summary>
    public static class MenuArt
    {
        const int W = PixelUI.W, H = PixelUI.H;
        static PixelCanvas stadium;     // main menu: dark stadium, light towers, perspective field
        static PixelCanvas plain;       // inner screens: dark gradient + faint field lines

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        // ---- helpers on a y-up canvas but with y measured from the top ----
        static void Px(PixelCanvas c, int x, int yTop, Color32 col) => c.Set(x, H - 1 - yTop, col);
        static void BlendPx(PixelCanvas c, int x, int yTop, Color32 col)
        {
            if (x < 0 || x >= c.Width || yTop < 0 || yTop >= c.Height) return;
            c.Blend(x, c.Height - 1 - yTop, col);
        }
        static void Rect(PixelCanvas c, int x, int yTop, int w, int h, Color32 col)
        {
            for (int yy = yTop; yy < yTop + h; yy++) for (int xx = x; xx < x + w; xx++) Px(c, xx, yy, col);
        }
        static Color32 Lerp(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));
        static Color32 A(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

        // =================================================================
        // Main menu stadium backdrop
        // =================================================================

        public const int Horizon = 128;          // y (from top) where the field meets the stands

        public static PixelCanvas Stadium()
        {
            if (stadium != null) return stadium;
            var c = new PixelCanvas(W, H, new Color32(0, 0, 0, 255));
            var rng = new System.Random(4242);

            // Night sky: near-black at the top, a touch lighter toward the stands (haze from the lights).
            Color32 skyTop = new Color32(8, 8, 10, 255), skyLow = new Color32(30, 31, 35, 255);
            for (int y = 0; y < Horizon; y++)
            {
                float t = y / (float)Horizon;
                Color32 row = Lerp(skyTop, skyLow, t * t);
                for (int x = 0; x < W; x++) Px(c, x, y, row);
            }

            // Upper deck silhouette: stepped rows of seats with tiny crowd specks.
            int deckTop = Horizon - 34;
            for (int x = 0; x < W; x++)
            {
                // the bowl rises toward both sides
                float edge = Math.Abs(x - W / 2f) / (W / 2f);
                int top = deckTop - (int)(edge * edge * 26);
                for (int y = top; y < Horizon; y++)
                {
                    int tier = (y - top) / 5;
                    Color32 seat = (tier & 1) == 0 ? new Color32(22, 23, 26, 255) : new Color32(27, 28, 32, 255);
                    Px(c, x, y, seat);
                }
                Px(c, x, top, new Color32(44, 45, 50, 255));
            }
            // crowd specks (muted, grey with a few warm/cool hints so it reads as people, not noise)
            for (int i = 0; i < 1900; i++)
            {
                int x = rng.Next(W);
                float edge = Math.Abs(x - W / 2f) / (W / 2f);
                int top = deckTop - (int)(edge * edge * 26) + 2;
                int y = rng.Next(top, Horizon - 6);
                int v = 34 + rng.Next(26);
                Color32 col = rng.Next(9) == 0 ? new Color32((byte)(v + 18), (byte)(v + 6), (byte)v, 255)
                            : rng.Next(9) == 0 ? new Color32((byte)v, (byte)(v + 4), (byte)(v + 16), 255)
                            : new Color32((byte)v, (byte)v, (byte)(v + 2), 255);
                Px(c, x, y, col);
            }
            // press box / video board band
            Rect(c, 0, Horizon - 8, W, 3, new Color32(14, 14, 16, 255));
            Rect(c, 0, Horizon - 5, W, 5, new Color32(36, 37, 41, 255));
            for (int x = 3; x < W; x += 9) Rect(c, x, Horizon - 4, 5, 2, new Color32(58, 60, 66, 255));

            // Light towers on both sides.
            Tower(c, 40, 6);
            Tower(c, W - 40 - 34, 6);

            // Field: dark neutral turf in perspective with mowing stripes, yard lines and hash marks.
            int vx = W / 2, vy = Horizon - 120;   // vanishing point far above the horizon -> gentle perspective
            for (int y = Horizon; y < H; y++)
            {
                float depth = (y - vy) / (float)(H - vy);              // 0 far .. 1 near
                float z = 1f / depth;                                    // distance
                int stripe = (int)Math.Floor(z * 7.0f);
                Color32 turf = (stripe & 1) == 0 ? new Color32(30, 33, 31, 255) : new Color32(26, 29, 27, 255);
                turf = Lerp(turf, new Color32(14, 15, 15, 255), (y - Horizon) / (float)(H - Horizon) * 0.55f);
                for (int x = 0; x < W; x++) Px(c, x, y, turf);
            }
            // yard lines: horizontal lines at equal steps in depth
            Color32 chalk = new Color32(64, 67, 66, 255), chalkFar = new Color32(48, 50, 50, 255);
            for (int k = 0; k < 40; k++)
            {
                float depth = 1f / (k * 0.5f + 1f);
                int y = vy + (int)(depth * (H - vy));
                if (y < Horizon + 1 || y >= H) continue;
                Color32 lc = Lerp(chalkFar, chalk, (y - Horizon) / (float)(H - Horizon));
                for (int x = 0; x < W; x++) Px(c, x, y, lc);
                if (y > Horizon + 30) for (int x = 0; x < W; x++) Px(c, x, y + 1, Lerp(lc, new Color32(20, 22, 21, 255), 0.5f));
                // hash marks: short vertical ticks along two columns converging on the vanishing point
                foreach (float off in new[] { -0.16f, 0.16f, -0.55f, 0.55f })
                {
                    int hx = vx + (int)(off * W * depth * 1.6f);
                    int len = Math.Max(1, (int)(depth * 9));
                    for (int j = 1; j <= len; j++) { Px(c, hx, y - j, lc); Px(c, hx, y + 1 + j, lc); }
                }
            }
            // sidelines converge on the vanishing point
            for (int y = Horizon; y < H; y++)
            {
                float depth = (y - vy) / (float)(H - vy);
                int half = (int)(W * 0.74f * depth);
                int t = Math.Max(1, (int)(depth * 3));
                for (int j = 0; j < t; j++) { Px(c, vx - half + j, y, chalk); Px(c, vx + half - j, y, chalk); }
            }
            // a horizon shadow under the stands
            for (int y = Horizon; y < Horizon + 10; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = 1f - (y - Horizon) / 10f;
                    BlendPx(c, x, y, new Color32(0, 0, 0, (byte)(a * 150)));
                }

            // Chalkboard play art, faint, over the left side of the field: Xs, Os and route arrows.
            Color32 ch = new Color32(80, 84, 82, 90);
            int[,] os = { { 62, 214 }, { 82, 214 }, { 102, 214 }, { 122, 214 }, { 142, 214 }, { 102, 230 }, { 40, 216 }, { 172, 218 } };
            for (int i = 0; i < os.GetLength(0); i++) ChalkO(c, os[i, 0], os[i, 1], ch);
            int[,] xs = { { 70, 196 }, { 96, 194 }, { 120, 196 }, { 150, 190 }, { 48, 186 }, { 178, 182 }, { 104, 168 } };
            for (int i = 0; i < xs.GetLength(0); i++) ChalkX(c, xs[i, 0], xs[i, 1], ch);
            ChalkRoute(c, 40, 210, 40, 170, 70, 158, ch);    // out-and-up
            ChalkRoute(c, 172, 213, 172, 186, 132, 168, ch); // post
            ChalkRoute(c, 102, 236, 128, 244, 196, 236, ch); // swing

            // Vignette: darken the corners so the center reads as lit.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - W * 0.5f) / (W * 0.62f), dy = (y - H * 0.45f) / (H * 0.75f);
                    float d = dx * dx + dy * dy;
                    if (d > 0.45f) BlendPx(c, x, y, new Color32(0, 0, 0, (byte)Math.Min(200, (d - 0.45f) * 260)));
                }

            stadium = c;
            return c;
        }

        static void Tower(PixelCanvas c, int x, int yTop)
        {
            Color32 frame = new Color32(52, 54, 60, 255), frameDark = new Color32(26, 27, 30, 255);
            int w = 34, h = 18;
            Rect(c, x - 1, yTop - 1, w + 2, h + 2, frameDark);
            Rect(c, x, yTop, w, h, frame);
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 6; k++)
                {
                    int bx = x + 2 + k * 5, by = yTop + 2 + r * 5;
                    Rect(c, bx, by, 4, 4, new Color32(214, 216, 210, 255));
                    Px(c, bx + 1, by + 1, new Color32(255, 255, 252, 255));
                    Px(c, bx + 2, by + 1, new Color32(255, 255, 252, 255));
                    Rect(c, bx, by + 3, 4, 1, new Color32(160, 162, 158, 255));
                }
            // pole
            int px = x + w / 2 - 2;
            for (int y = yTop + h + 1; y < Horizon - 30; y++) { Px(c, px, y, frameDark); Px(c, px + 1, y, frame); Px(c, px + 2, y, frame); Px(c, px + 3, y, frameDark); }
            // glow halo
            for (int y = yTop - 14; y < yTop + h + 14; y++)
                for (int xx = x - 14; xx < x + w + 14; xx++)
                {
                    float dx = (xx - (x + w / 2f)) / (w * 0.9f), dy = (y - (yTop + h / 2f)) / (h * 1.3f);
                    float d = dx * dx + dy * dy;
                    if (d < 1f && !(xx >= x - 1 && xx <= x + w && y >= yTop - 1 && y <= yTop + h))
                        BlendPx(c, xx, y, new Color32(230, 232, 225, (byte)((1f - d) * 46)));
                }
        }

        static void ChalkO(PixelCanvas c, int cx, int cy, Color32 col)
        {
            for (int a = 0; a < 24; a++)
            {
                double t = a / 24.0 * Math.PI * 2;
                BlendPx(c, cx + (int)Math.Round(Math.Cos(t) * 4), cy + (int)Math.Round(Math.Sin(t) * 4), col);
            }
        }

        static void ChalkX(PixelCanvas c, int cx, int cy, Color32 col)
        {
            for (int i = -3; i <= 3; i++) { BlendPx(c, cx + i, cy + i, col); BlendPx(c, cx + i, cy - i, col); }
        }

        static void ChalkRoute(PixelCanvas c, int x0, int y0, int x1, int y1, int x2, int y2, Color32 col)
        {
            ChalkLine(c, x0, y0 - 6, x1, y1, col);
            ChalkLine(c, x1, y1, x2, y2, col);
            // arrow head
            double ang = Math.Atan2(y2 - y1, x2 - x1);
            for (int s = -1; s <= 1; s += 2)
            {
                double a2 = ang + Math.PI + s * 0.5;
                ChalkLine(c, x2, y2, x2 + (int)(Math.Cos(a2) * 6), y2 + (int)(Math.Sin(a2) * 6), col);
            }
        }

        static void ChalkLine(PixelCanvas c, int x0, int y0, int x1, int y1, Color32 col)
        {
            int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int i = 0; i <= n; i++)
            {
                if (i % 7 == 6) continue; // chalk skips a little
                float t = n == 0 ? 0 : i / (float)n;
                BlendPx(c, x0 + (int)Math.Round((x1 - x0) * t), y0 + (int)Math.Round((y1 - y0) * t), col);
            }
        }

        /// <summary>Animated light: two soft cones from the towers that breathe slowly. Cheap, per frame.</summary>
        public static void StadiumLights(PixelUI ui, float time)
        {
            float breathe = 0.8f + 0.2f * (float)Math.Sin(time * 0.9);
            Cone(ui, 57, 24, 170, H, 70, breathe);
            Cone(ui, W - 57, 24, W - 170, H, 70, breathe * (0.9f + 0.1f * (float)Math.Sin(time * 1.3 + 1)));
        }

        static void Cone(PixelUI ui, int x0, int y0, int x1, int y1, int halfWidthAtEnd, float strength)
        {
            for (int y = y0 + 8; y < y1; y += 2)
            {
                float t = (y - y0) / (float)(y1 - y0);
                int cx = x0 + (int)((x1 - x0) * t);
                int hw = 4 + (int)(halfWidthAtEnd * t);
                byte a = (byte)(Math.Max(0f, 13f * (1f - t * 0.6f)) * strength);
                if (a == 0) continue;
                ui.Blend(cx - hw, y, hw * 2, 2, new Color32(235, 236, 228, a));
                ui.Blend(cx - hw / 2, y, hw, 2, new Color32(235, 236, 228, (byte)(a / 2)));
            }
        }

        // =================================================================
        // Inner screens backdrop: neutral gradient with faint yard lines
        // =================================================================

        public static PixelCanvas Plain()
        {
            if (plain != null) return plain;
            var c = new PixelCanvas(W, H, new Color32(0, 0, 0, 255));
            Color32 top = new Color32(26, 27, 30, 255), mid = new Color32(17, 18, 20, 255), bot = new Color32(8, 8, 9, 255);
            for (int y = 0; y < H; y++)
            {
                float t = y / (float)H;
                Color32 row = t < 0.4f ? Lerp(top, mid, t / 0.4f) : Lerp(mid, bot, (t - 0.4f) / 0.6f);
                for (int x = 0; x < W; x++) Px(c, x, y, row);
            }
            // faint yard lines every 48 px with hash ticks, like looking down at a dark field
            for (int x = 24; x < W; x += 48)
                for (int y = 0; y < H; y++)
                {
                    BlendPx(c, x, y, new Color32(255, 255, 255, 7));
                    if (y % 30 == 0) for (int k = 1; k < 24; k += 12) { BlendPx(c, x + k, y, new Color32(255, 255, 255, 7)); BlendPx(c, x + k + 1, y, new Color32(255, 255, 255, 7)); }
                }
            plain = c;
            return c;
        }

        /// <summary>Standard inner-screen background, optionally with a soft team-color glow behind the right side.</summary>
        public static void InnerBackdrop(PixelUI ui, Team glowTeam = null, int glowX = 360, int glowY = 130)
        {
            ui.Sprite(Plain(), 0, 0);
            if (glowTeam != null) Glow(ui, glowX, glowY, 130, 90, Uniforms.Hex(glowTeam.PrimaryColor), 34);
        }

        /// <summary>Soft elliptical glow (stepped rings so it stays pixel-art).</summary>
        public static void Glow(PixelUI ui, int cx, int cy, int rx, int ry, Color32 col, int maxAlpha)
        {
            const int Steps = 6;
            for (int s = Steps; s >= 1; s--)
            {
                float f = s / (float)Steps;
                int hx = (int)(rx * f), hy = (int)(ry * f);
                byte a = (byte)(maxAlpha / Steps);
                for (int y = -hy; y <= hy; y += 1)
                {
                    float k = 1f - (y * y) / (float)(hy * hy + 1);
                    int w = (int)(hx * Math.Sqrt(Math.Max(0f, k)));
                    if (w > 0) ui.Blend(cx - w, cy + y, w * 2, 1, new Color32(col.r, col.g, col.b, a));
                }
            }
        }

        /// <summary>Spotlight pool on the floor (dark ellipse shadow + light), for helmets and portraits.</summary>
        public static void FloorSpot(PixelUI ui, int cx, int cy, int rx)
        {
            Glow(ui, cx, cy, rx, Math.Max(3, rx / 5), new Color32(255, 255, 255, 255), 40);
            Glow(ui, cx, cy, rx * 2 / 3, Math.Max(2, rx / 8), new Color32(0, 0, 0, 255), 120);
        }

        // =================================================================
        // Wordmark: PRO PIXEL FOOTBALL
        // =================================================================

        static readonly Color32 Key = new Color32(255, 0, 255, 255);

        /// <summary>
        /// Draws the wordmark with its top-left at (x, y). Big chrome-white FOOTBALL with a dark bevel,
        /// PRO PIXEL above it with a lace stripe, a football in the corner. shine = 0..1 sweep position (or &lt; 0 off).
        /// Returns the total width.
        /// </summary>
        public static int Wordmark(PixelUI ui, int x, int y, float shine)
        {
            const int big = 2;
            string top = "PRO PIXEL", main = "FOOTBALL";
            int mainW = PixelUI.Measure(main, PixFont.Title, big);
            int topW = PixelUI.Measure(top, PixFont.Big, 1);
            int lineBig = PixelUI.CapHeight(PixFont.Title, big);
            int lineTop = PixelUI.CapHeight(PixFont.Big, 1);

            // PRO PIXEL in a dark tab with a football on its left
            var ball = MenuDraw.Football();
            int tabX = x, tabY = y, tabH = lineTop + 6, tabW = topW + ball.Width + 14;
            ui.Fill(tabX, tabY, tabW, tabH, new Color32(232, 233, 228, 255));
            ui.Fill(tabX, tabY + tabH, tabW, 1, UiTheme.Black);
            ui.Sprite(ball, tabX + 4, tabY + (tabH - ball.Height) / 2);
            ui.Text(top, tabX + ball.Width + 9, tabY + 3, new Color32(18, 18, 20, 255), PixFont.Big);
            // lace stripe running to the right of the tab
            int sy = tabY + tabH / 2 - 1;
            int stripeEnd = x + mainW + 6;
            ui.Fill(tabX + tabW + 3, sy, Math.Max(0, stripeEnd - tabX - tabW - 3), 3, new Color32(232, 233, 228, 255));
            for (int lx = tabX + tabW + 6; lx < stripeEnd - 2; lx += 5) ui.Fill(lx, sy - 2, 2, 7, new Color32(232, 233, 228, 255));

            // FOOTBALL: outline + drop shadow + vertical chrome gradient
            int my = tabY + tabH + 5;
            for (int ox = -2; ox <= 2; ox++)
                for (int oy = -2; oy <= 4; oy++)
                    if (ox != 0 || oy != 0) ui.Text(main, x + ox, my + oy, UiTheme.Black, PixFont.Title, Align.Left, big);
            ui.Text(main, x + 2, my + 3, new Color32(64, 66, 72, 255), PixFont.Title, Align.Left, big);
            ui.Text(main, x, my, Key, PixFont.Title, Align.Left, big);
            Recolor(ui, x - 2, my - 2, mainW + 4, lineBig + 4, shine);
            return Math.Max(mainW, tabW);
        }

        /// <summary>Total height of the wordmark.</summary>
        public static int WordmarkHeight => PixelUI.CapHeight(PixFont.Big, 1) + 6 + 5 + PixelUI.CapHeight(PixFont.Title, 2) + 4;

        // Replace the key color inside a rect with a chrome gradient (+ an optional moving shine).
        static void Recolor(PixelUI ui, int x, int yTop, int w, int h, float shine)
        {
            var c = ui.Canvas;
            Color32 hi = new Color32(255, 255, 255, 255), mid = new Color32(214, 216, 222, 255), low = new Color32(150, 153, 162, 255);
            int shineX = shine < 0 ? -9999 : x + (int)((w + 60) * shine) - 30;
            for (int yy = yTop; yy < yTop + h; yy++)
            {
                int cy = c.Height - 1 - yy;
                if (cy < 0 || cy >= c.Height) continue;
                float t = (yy - yTop) / (float)Math.Max(1, h - 1);
                Color32 g = t < 0.45f ? Lerp(hi, mid, t / 0.45f) : Lerp(mid, low, (t - 0.45f) / 0.55f);
                if (Math.Abs(t - 0.5f) < 0.04f) g = Lerp(g, low, 0.5f); // horizon line in the chrome
                for (int xx = x; xx < x + w; xx++)
                {
                    if (xx < 0 || xx >= c.Width) continue;
                    var p = c.Get(xx, cy);
                    if (p.r != 255 || p.g != 0 || p.b != 255) continue;
                    int d = (xx - shineX) + (yy - yTop) / 2;
                    Color32 col = d >= 0 && d < 7 ? hi : g;
                    c.Set(xx, cy, col);
                }
            }
        }
    }
}
