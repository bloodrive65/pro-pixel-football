using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Each team's look, drawn by code: badge (stand-in for a logo), helmets and a big front-facing
    /// player. Everything is cached per team; never change a canvas you get from here.
    /// Call TeamArt.Forget() after a team's colors or name are edited.
    /// </summary>
    public static partial class TeamArt
    {
        static readonly Dictionary<string, PixelCanvas> Cache = new Dictionary<string, PixelCanvas>();
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Ink = new Color32(14, 15, 20, 255);        // dark outline
        static readonly Color32 White = new Color32(240, 241, 236, 255);

        /// <summary>Throws away the cached art (after teams are edited or re-randomized).</summary>
        public static void Forget() { Cache.Clear(); }

        static string Key(Team t, string kind) =>
            kind + "|" + (t == null ? "none" : t.Id + "|" + t.Nickname + "|" + t.PrimaryColor + "|" + t.SecondaryColor + "|" + t.TrimColor);

        // ---------- colors ----------

        /// <summary>The two colors a team's symbol is drawn in, picked so both show up on the primary color.</summary>
        static void SymbolColors(Team t, out Color32 primary, out Color32 main, out Color32 second)
        {
            primary = Uniforms.Hex(t.PrimaryColor);
            Color32 sec = Uniforms.Hex(t.SecondaryColor), trim = Uniforms.Hex(t.TrimColor);
            bool secOk = Contrast(primary, sec) >= 60, trimOk = Contrast(primary, trim) >= 60;
            main = secOk ? sec : trimOk ? trim : (Uniforms.Luma(primary) > 128 ? Ink : White);
            second = trimOk && Contrast(trim, main) >= 30 ? trim : (Uniforms.Luma(main) > 128 ? Uniforms.Darken(main, 0.35f) : Uniforms.Lighten(main, 0.45f));
            if (Contrast(primary, second) < 40) second = Uniforms.Luma(primary) > 128 ? Ink : White;
        }

        static int Contrast(Color32 a, Color32 b) => Mathf.Abs(Uniforms.Luma(a) - Uniforms.Luma(b)) + (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 6;

        // ---------- badges ----------

        /// <summary>48 x 48 team badge.</summary>
        public static PixelCanvas Emblem(Team t) => Badge(t, 48);

        /// <summary>96 x 96 team badge (sharper, not just enlarged).</summary>
        public static PixelCanvas EmblemLarge(Team t) => Badge(t, 96);

        /// <summary>24 x 24 team badge for lists.</summary>
        public static PixelCanvas EmblemMini(Team t) => Badge(t, 24);

        static PixelCanvas Badge(Team t, int size)
        {
            string key = Key(t, "badge" + size);
            if (Cache.TryGetValue(key, out var c)) return c;
            c = new PixelCanvas(size, size, Clear);
            if (t != null)
            {
                SymbolColors(t, out Color32 primary, out Color32 main, out Color32 second);
                bool known = FindIcon(t, out char shape, out Icon icon);
                float s = size / 48f;
                var pen = new VectorPen(c).At(0, 0, s);
                // border ring, then the field
                BadgeShape(pen, shape, 22.6f, main);
                BadgeShape(pen, shape, 20.2f, primary);
                // soft shade on the lower part of the field for a little depth
                pen.Shade(0, 27, 48, 48, (x, y) => InBadge(shape, x, y, 20.2f), 0.16f);
                if (known)
                {
                    float k = shape == 'D' ? 0.74f : shape == 'S' ? 0.84f : 0.86f;
                    float oy = shape == 'S' ? 22.5f : 24f;
                    pen.At((24 - 16 * k) * s, (oy - 16 * k) * s, k * s);
                    icon(pen, main, second, primary);
                }
                else
                {
                    string id = string.IsNullOrEmpty(t.Id) ? "?" : t.Id.ToUpperInvariant();
                    PixFont font = size >= 48 ? PixFont.Title : PixFont.Body;
                    int scale = size >= 96 ? 2 : 1;
                    if (PixelUI.Measure(id, font, scale) > size * 0.7f) { font = size >= 48 ? PixFont.Big : PixFont.Small; }
                    PixelText.Draw(c, id, size / 2, size / 2 - PixelUI.CapHeight(font, scale) / 2, main, font, Align.Center, scale);
                }
                VectorPen.Outline(c, Ink);
            }
            Cache[key] = c;
            return c;
        }

        static void BadgeShape(VectorPen pen, char shape, float r, Color32 col)
        {
            pen.Fill(0, 0, 48, 48, (x, y) => InBadge(shape, x, y, r), col);
        }

        /// <summary>Is the design point inside the badge outline of "radius" r (48 x 48 design, center 24, 24)?</summary>
        static bool InBadge(char shape, float x, float y, float r)
        {
            float dx = Mathf.Abs(x - 24f), dy = y - 24f;
            switch (shape)
            {
                case 'C': return dx * dx + dy * dy <= r * r;
                case 'H': return Mathf.Abs(dy) <= r * 0.92f && dx <= r && dx + Mathf.Abs(dy) * 0.52f <= r;   // flat-sided hexagon
                case 'D': return dx + Mathf.Abs(dy) <= r * 1.12f && dx <= r * 0.97f && Mathf.Abs(dy) <= r * 0.97f;   // diamond with clipped points
                default:
                    // shield: flat top, straight sides, curving to a point at the bottom
                    if (dy < -r || dx > r * 0.9f) return false;
                    if (dy <= r * 0.1f) return true;
                    float tt = (dy - r * 0.1f) / (r * 0.95f);
                    return tt <= 1f && dx <= r * 0.9f * Mathf.Sqrt(1f - tt * tt * tt);
            }
        }

        /// <summary>Just the team symbol (no badge), in the given colors, inside a square of "size" pixels. Not cached.</summary>
        public static void DrawSymbol(PixelCanvas target, Team t, float left, float topFromTop, float size, Color32 main, Color32 second, Color32 behind)
        {
            if (t == null) return;
            if (FindIcon(t, out _, out Icon icon))
            {
                var pen = new VectorPen(target).At(left, topFromTop, size / 32f);
                icon(pen, main, second, behind);
            }
            else
            {
                string id = string.IsNullOrEmpty(t.Id) ? "?" : t.Id.ToUpperInvariant();
                PixFont font = size >= 30 ? PixFont.Title : size >= 18 ? PixFont.Big : size >= 12 ? PixFont.Body : PixFont.Small;
                PixelText.Draw(target, id, Mathf.RoundToInt(left + size / 2), Mathf.RoundToInt(topFromTop + size / 2 - PixelUI.CapHeight(font) / 2f), main, font, Align.Center);
            }
        }

        // ---------- helmets ----------

        public const int HelmetLargeW = 64, HelmetLargeH = 56;

        /// <summary>64 x 56 side view of the team helmet.</summary>
        public static PixelCanvas HelmetLarge(Team t, bool facingRight)
        {
            string key = Key(t, facingRight ? "helmR" : "helmL");
            if (Cache.TryGetValue(key, out var c)) return c;

            var art = new PixelCanvas(HelmetLargeW, HelmetLargeH, Clear);
            Color32 primary = new Color32(90, 94, 104, 255), main = White, second = new Color32(170, 174, 182, 255), stripe = White;
            if (t != null) { SymbolColors(t, out primary, out main, out second); stripe = Uniforms.Hex(t.SecondaryColor); }
            if (Contrast(primary, stripe) < 40) stripe = main;
            Color32 mask = Uniforms.Luma(primary) > 170 ? new Color32(70, 74, 84, 255) : new Color32(206, 210, 216, 255);
            Color32 maskLo = Uniforms.Darken(mask, 0.3f);

            var p = new VectorPen(art);
            // shell: a dome plus the part that comes down over the ear
            p.Ellipse(27, 25, 25, 23, primary);
            p.Poly(primary, 6, 30, 38, 30, 37, 41, 30, 50, 15, 49, 8, 42);
            // open face
            p.Poly(Clear, 41, 23.5f, 64, 22, 64, 56, 34, 56, 34, 46, 38.5f, 40, 39, 30);
            p.Poly(Clear, 0, 44, 9, 44, 15, 50.5f, 30, 51.5f, 30, 56, 0, 56);
            // stripe over the top, seen from the side
            p.Arc(27, 25, 22.2f, 3.4f, 196, 338, stripe);
            p.Fill(0, 0, 64, 56, (x, y) => !((x - 27) * (x - 27) / 625f + (y - 25) * (y - 25) / 529f <= 1f) && y < 30, Clear);
            // shading: darker toward the bottom and back, a glossy patch up top
            p.Shade(0, 0, 64, 56, (x, y) => (x - 31) * (x - 31) / 600f + (y - 20) * (y - 20) / 430f > 1f && y > 14, 0.22f);
            p.Shade(0, 0, 64, 56, (x, y) => (x - 20) * (x - 20) / 60f + (y - 10.5f) * (y - 10.5f) / 9f <= 1f, -0.34f);
            p.Shade(0, 0, 64, 56, (x, y) => (x - 31) * (x - 31) / 9f + (y - 9) * (y - 9) / 3f <= 1f, -0.3f);
            // facemask and chin strap in front of the open face
            p.Line(41, 26.5f, 60, 28.5f, 2.4f, mask); p.Line(39, 34.5f, 60, 36.5f, 2.4f, mask); p.Line(35, 44.5f, 57, 45.5f, 2.4f, maskLo);
            p.Line(60, 28, 57.5f, 45, 2.4f, mask); p.Line(50.5f, 28, 48.5f, 45, 2.2f, maskLo);
            p.Line(27, 47.5f, 36, 46.5f, 2f, new Color32(228, 230, 226, 255));
            // ear hole
            p.Ellipse(29, 39, 3.2f, 3.2f, Uniforms.Darken(primary, 0.55f)); p.Ellipse(29, 39, 1.4f, 1.4f, Ink);
            // team symbol on the side
            DrawSymbol(art, t, 12f, 13.5f, 21f, main, second, primary);
            VectorPen.Outline(art, Ink);

            c = art;
            if (!facingRight)
            {
                // mirror the helmet, then redraw the symbol the right way round
                var flipped = new PixelCanvas(HelmetLargeW, HelmetLargeH, Clear);
                flipped.Blit(art, 0, 0, 1, true);
                var fp = new VectorPen(flipped);
                fp.Fill(30, 12, 54, 36, (x, y) => (x - 41.5f) * (x - 41.5f) + (y - 24) * (y - 24) <= 150f, Uniforms.Darken(primary, 0.02f));
                DrawSymbol(flipped, t, 31f, 13.5f, 21f, main, second, primary);
                c = flipped;
            }
            Cache[key] = c;
            return c;
        }

        // o outline, s shell, h highlight, d shade, t stripe, e symbol dot, m mask, n dark mask, . clear
        static readonly string[] SmallHelmet =
        {
            "................",
            "....oooooo......",
            "..oottttttoo....",
            ".osshhsssssso...",
            ".oshhssssssso...",
            "ossssseessssso..",
            "osssseeeesssso..",
            "osssseeeessssomm",
            "ossssseesssso.m.",
            "odssssssssso.mmm",
            "oddsssssso...n.m",
            ".oddddsso..nnnn.",
            "..oooooo........",
            "................",
        };

        /// <summary>16 x 14 helmet for scorebugs and lists.</summary>
        public static PixelCanvas HelmetSmall(Team t, bool facingRight)
        {
            string key = Key(t, facingRight ? "smallR" : "smallL");
            if (Cache.TryGetValue(key, out var c)) return c;
            Color32 primary = new Color32(90, 94, 104, 255), main = White, second = White, stripe = White;
            if (t != null) { SymbolColors(t, out primary, out main, out second); stripe = Uniforms.Hex(t.SecondaryColor); }
            if (Contrast(primary, stripe) < 40) stripe = main;
            Color32 mask = Uniforms.Luma(primary) > 170 ? new Color32(70, 74, 84, 255) : new Color32(214, 218, 224, 255);
            c = new PixelCanvas(16, 14, Clear);
            for (int r = 0; r < 14; r++)
                for (int x = 0; x < 16; x++)
                {
                    char ch = SmallHelmet[r][x];
                    Color32 col;
                    switch (ch)
                    {
                        case 'o': col = Ink; break;
                        case 's': col = primary; break;
                        case 'h': col = Uniforms.Lighten(primary, 0.35f); break;
                        case 'd': col = Uniforms.Darken(primary, 0.3f); break;
                        case 't': col = stripe; break;
                        case 'e': col = main; break;
                        case 'm': col = mask; break;
                        case 'n': col = Uniforms.Darken(mask, 0.3f); break;
                        default: continue;
                    }
                    c.Set(facingRight ? x : 15 - x, 13 - r, col);
                }
            Cache[key] = c;
            return c;
        }

        // ---------- big front-facing player ----------

        public const int PortraitW = 56, PortraitH = 72;

        /// <summary>56 x 72 chunky player seen from the front, feet on the bottom row. skinTone 0 (light) to 5 (dark).</summary>
        public static PixelCanvas Portrait(Team t, bool home, int jerseyNumber, int skinTone)
        {
            string key = Key(t, "portrait" + (home ? "H" : "A") + jerseyNumber + "s" + skinTone);
            if (Cache.TryGetValue(key, out var c)) return c;
            c = new PixelCanvas(PortraitW, PortraitH, Clear);
            var u = Uniforms.For(t, home);
            Color32 skin = Uniforms.Skin(skinTone), skinLo = Uniforms.Darken(skin, 0.2f);
            Color32 primary = t != null ? Uniforms.Hex(t.PrimaryColor) : u.Helmet;
            Color32 stripe = u.HelmetStripe;
            if (Contrast(u.Helmet, stripe) < 40) stripe = Uniforms.Luma(u.Helmet) > 128 ? Ink : White;
            Color32 mask = Uniforms.Luma(u.Helmet) > 170 ? new Color32(70, 74, 84, 255) : new Color32(214, 218, 224, 255);
            Color32 number = home ? u.JerseyTrim : primary;
            if (Contrast(u.Jersey, number) < 50) number = Uniforms.Luma(u.Jersey) > 128 ? Ink : White;
            Color32 pantsStripe = Contrast(u.Pants, u.Jersey) >= 40 ? u.Jersey : u.JerseyTrim;
            Color32 shoe = new Color32(30, 32, 38, 255), glove = new Color32(232, 234, 230, 255);

            var p = new VectorPen(c);
            // legs
            p.Rect(16, 51, 11, 15, u.Pants); p.Rect(29, 51, 11, 15, u.Pants); p.Rect(16, 51, 24, 6, u.Pants);
            p.Rect(16, 53, 2, 13, pantsStripe); p.Rect(38, 53, 2, 13, pantsStripe);
            p.Rect(17, 63, 9, 6, u.Socks); p.Rect(30, 63, 9, 6, u.Socks);
            p.Rect(17, 63, 9, 1.2f, White); p.Rect(30, 63, 9, 1.2f, White);
            p.Rect(15, 68, 12, 4, shoe); p.Rect(29, 68, 12, 4, shoe);
            p.Rect(15, 68, 12, 1, glove); p.Rect(29, 68, 12, 1, glove);
            p.Rect(16, 50, 24, 2, Uniforms.Darken(u.Pants, 0.35f));                       // belt
            // arms and hands
            p.Rect(7, 41, 7, 13, skin); p.Rect(42, 41, 7, 13, skin);
            p.Rect(12, 41, 2, 13, skinLo); p.Rect(42, 41, 2, 13, skinLo);
            p.Rect(7, 46, 7, 2, u.JerseyTrim); p.Rect(42, 46, 7, 2, u.JerseyTrim);        // arm bands
            p.Rect(6.5f, 54, 8, 6, glove); p.Rect(41.5f, 54, 8, 6, glove);
            // jersey with wide shoulder pads
            p.Poly(u.Jersey, 6, 34, 13, 28.5f, 43, 28.5f, 50, 34, 50.5f, 42, 41.5f, 42, 41, 51, 15, 51, 14.5f, 42, 5.5f, 42);
            p.Rect(5.5f, 40, 9, 2, u.JerseyTrim); p.Rect(41.5f, 40, 9, 2, u.JerseyTrim);  // sleeve cuffs
            p.Poly(u.JerseyTrim, 22, 28.5f, 34, 28.5f, 28, 33.5f);                        // collar
            p.Poly(skin, 24.5f, 28.5f, 31.5f, 28.5f, 28, 31.5f);
            p.Shade(0, 28, 56, 52, (x, y) => y > 47.5f && y < 51f, 0.14f);
            string num = Mathf.Clamp(jerseyNumber, 0, 99).ToString();
            PixelText.Draw(c, num, 28, 37, number, PixFont.Big, Align.Center);
            // helmet
            p.Ellipse(28, 14.5f, 13.5f, 13.5f, u.Helmet);
            p.Rect(15.5f, 16, 25, 10, u.Helmet);                                          // cheeks
            p.Rect(26.5f, 1, 3, 9, stripe);
            p.Shade(0, 0, 56, 30, (x, y) => x > 36 && (x - 28) * (x - 28) + (y - 14.5f) * (y - 14.5f) > 100, 0.2f);
            p.Shade(0, 0, 56, 30, (x, y) => (x - 21) * (x - 21) / 12f + (y - 6.5f) * (y - 6.5f) / 5f <= 1f, -0.32f);
            // face opening
            p.Poly(skin, 19, 13.5f, 37, 13.5f, 37.5f, 22, 34, 26.5f, 22, 26.5f, 18.5f, 22);
            p.Rect(19, 13.5f, 18, 1.5f, skinLo);
            p.Rect(22, 16.5f, 3, 2.5f, Ink); p.Rect(31, 16.5f, 3, 2.5f, Ink);
            p.Rect(22, 16.5f, 1, 1, White); p.Rect(31, 16.5f, 1, 1, White);
            // facemask
            p.Line(17, 20.5f, 39, 20.5f, 1.6f, mask); p.Line(18, 24.5f, 38, 24.5f, 1.6f, mask);
            p.Line(28, 20.5f, 28, 27.5f, 1.6f, mask); p.Line(21, 27.5f, 35, 27.5f, 1.6f, mask);
            p.Line(17.5f, 19, 20, 27.5f, 1.6f, mask); p.Line(38.5f, 19, 36, 27.5f, 1.6f, mask);
            VectorPen.Outline(c, Ink);
            Cache[key] = c;
            return c;
        }
    }
}
