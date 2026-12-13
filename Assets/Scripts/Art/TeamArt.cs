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

        // Original No. 28, left pose. Native pixel clusters, not vector outlines.
        static readonly string[] Native28 = {
            ".......................ccccc..........................",
            "....................ccccdddc.ccccc....................",
            "....................cddddddccccccc....................",
            "....................cddddcccccdddccc..................",
            "...................ccccccccccccccccc..................",
            "..................ccccccccccccccccccc.................",
            "..................ccccjjjjcccjjjccccc.................",
            "..................ccjjjjjjjjjjjjjjccc.................",
            "..................ccjjjjjjjjjjjjjjccc.................",
            "..................ccjjjjjjjjjjjjjjccc.................",
            "..................cccccccjjjjjccccccc.................",
            "..................ccjffkccjjjcckffjcc.................",
            ".................jjljffkkjjjjjkkffjljj................",
            ".................jjljffkkjjjjjkkffjljj................",
            ".................jjjjjjjllllllljjjjjjj................",
            ".................jjlcccjjjllljjjcccljj................",
            "...................lljjjcccccccjjjll..................",
            "...................lcjcckfffffkccjcl..................",
            "...................lcjcckkkkkkkccjcl..................",
            "....................cccjkkoookkjccc...................",
            "....................jccjjjjjjjjjccj...................",
            ".....................ccccddddccccc....................",
            "............ehhhhhheefjcccccccccjfeehhhhhhe...........",
            ".........ehhhhhhhhheeffllcccccllffeehhhhhhhhhe........",
            ".........ehhhheeeeeeefflllllllllffeeeeeeehhhhe........",
            ".......ehhheeeeeeeeeefffflllllffffeeeeeeeeeehhhe......",
            ".......ehhheeeeeehhhheeefffffffeeehhhheeeeeehhhe......",
            ".......eeeeeeeeeehhhhhhheeeeeeehhhhhhheeeeeeeeee......",
            ".......eeeeeiieeeeeeeeeeeeeeeeeeeeeeeeeeeiieeeee......",
            ".......ggggggeeeeeeeppppppeeppppppeeeeeeeegggggg......",
            "......jggggggiieeeeeppppppeeppppppeeeeeeiiggggggj.....",
            "......jffffffiieeeeeeeeeppeeppeeppeeeeeeiiffffffj.....",
            "......lllllleiieeeeeeeeeppeeppeeppeeeeeeiiellllll.....",
            "....jjjjjjjjiiieeeeeeeeeppeeppeeppeeeeeeiiijjjjjjjj...",
            "....jjjjqqqjiiieeeeeeeeeppeeppeeppeeeeeeiiijqqqjjjj...",
            "....jjjjqqqj..eiieeeppppppeeppppppeeeeiie..jqqqjjjj...",
            "...jjjjllllj..iiieeeppppppeeppppppeeeeiii..jlllljjjj..",
            "...jjjjjjll...iiieeeppeeeeeeppeeppeeeeiii...lljjjjjj..",
            "...lljqqqll...iiieeeppeeeeeeppeeppeeeeiii...llqqqjll..",
            "...lljjjjffff.iiieeeppeeeeeeppeeppeeeeiii.ffffjjjjll..",
            ".....lljfffff.iieeeeppeeeeeeppeeppeeeeeii.fffffjll....",
            ".....llfffehhhe.iieeppppppeeppppppeeeii.ehhhefffll....",
            ".......fffehhhe.iieeppppppeeppppppeeeii.ehhhefff......",
            ".......fehhhiie.iiiieeeeeeeeeeeeeeeiiii.eiihhhef......",
            "........ehhhiie.iiiieeeeeeeeeeeeeeeiiii.eiihhhe.......",
            "........ieeeeee.iiieeeeiiiiiiiiieeeeiii.eeeeeei.......",
            "........ieeeeiiriiiiiiiiiiiiiiiiiiiiiiiriieeeei.......",
            ".........iiiiiirfffffffffsssssfffffffffriiiiii........",
            ".........iiii..rfffffffffsssssfffffffffr..iiii........",
            ".............ggrrrrrrrrrrrrrrrrrrrrrrrrrgg............",
            ".............ggtttttrrrssrrrrrssrrrtttttgg............",
            "...........rrggtttttrrrssrrrrrssrrrtttttggrr..........",
            "...........ggrrrrtttrrrss.....ssrrrtttrrrrgg..........",
            "...........ggrrrrrrrrssrr.....rrssrrrrrrrrgg..........",
            "...........ggrrrrrrrrss.........ssrrrrrrrrgg..........",
            "...........ssssssssssss.........ssssssssssss..........",
            "...........ssssssssssss.........ssssssssssss..........",
            "............ggggggggg.............ggggggggg...........",
            "............fffffffff.............fffffffff...........",
            "............fffffffff.............fffffffff...........",
            "............eeeeeeeii.............iieeeeeee...........",
            "............eeeeeeeii.............iieeeeeee...........",
            "............eeeeeeeii.............iieeeeeee...........",
            "............iieeeeeii.............iieeeeeii...........",
            "............iieeeeeii.............iieeeeeii...........",
            "...........uuvvvvvvuu.............uuvvvvvvuu..........",
            "...........uuvvvvvvuu.............uuvvvvvvuu..........",
            "........uuvvvuuuuuuuu.............uuuuuuuuvvvuu.......",
            "........uuuuuuuuuuuuu.............uuuuuuuuuuuuu.......",
            "........ffffuuuuuuuuu.............uuuuuuuuuffff.......",
        };
        public const int PortraitW = 56, PortraitH = 72;

        public static readonly Color32 EyeWhite = new Color32(248,237,206,255);
        public static readonly Color32 EyeInk = new Color32(36,28,44,255);
        public static Color32 HairColor(int id) => ((id & int.MaxValue)%5) switch {
            0=>new Color32(54,34,56,255), 1=>new Color32(43,32,36,255),
            2=>new Color32(94,53,38,255), 3=>new Color32(145,83,44,255),
            _=>new Color32(38,32,44,255)};

        public static PixelCanvas Portrait(Team t, bool home, int jerseyNumber, int skinTone, bool headshot=false, int? seed=null)
        {
            int id = (seed ?? t?.Roster?.Find(p => p.Number==jerseyNumber)?.AppearanceSeed ?? jerseyNumber) & 0x7fffffff;
            string key = Key(t, $"28/{home}/{jerseyNumber}/{skinTone}/{id}/{headshot}");
            if (Cache.TryGetValue(key, out var c)) return c;
            c = new PixelCanvas(headshot ? 66 : PortraitW,PortraitH,Clear);
            var u=Uniforms.For(t,home);
            var skin=Uniforms.Skin(skinTone);
            var hair=HairColor(id);
            var colors=new Color32[128];
            colors['c']=hair; colors['d']=Uniforms.Lighten(hair,.14f);
            colors['e']=u.Jersey; colors['f']=EyeWhite;
            colors['g']=u.JerseyTrim; colors['h']=Uniforms.Lighten(u.Jersey,.13f);
            colors['i']=Uniforms.Darken(u.Jersey,.19f); colors['j']=skin;
            colors['k']=EyeInk; colors['l']=Uniforms.Darken(skin,.23f);
            colors['o']=new Color32(224,133,112,255); colors['p']=u.Jersey;
            colors['q']=Uniforms.Lighten(skin,.15f); colors['r']=u.Pants;
            colors['s']=Uniforms.Darken(u.Pants,.18f); colors['t']=Uniforms.Lighten(u.Pants,.12f);
            colors['u']=new Color32(36,37,53,255); colors['v']=new Color32(56,59,80,255);
            int scale=headshot ? 2 : 1;
            for(int y=0;y<(headshot?33:70);y++)
            for(int x=0;x<54;x++)
            {
                char part=Native28[y][x];
                if (y<6 && id%4==1 && y<3) continue;
                if (y<7 && id%4==2 && x>19 && x<35 && y>0) part=y==1?'d':'c';
                if (y>=15 && y<=24 && (part=='c'||part=='d') && (id/5)%3!=0)
                    part=(id/5)%3==1 || y<20 ? 'j':'l';
                if (part=='.') continue;
                Color32 ink = y>56 && part=='e' ? u.Socks : colors[part];
                c.FillRect(c.Width/2+(x-27)*scale, c.Height-(y+1)*scale-(headshot?5:2),scale,scale,ink);
            }
            if (!headshot)
                PixelText.Draw(c,jerseyNumber.ToString(),28,33,Uniforms.TextOn(u.Jersey),PixFont.Big,Align.Center);
            Cache[key]=c;
            return c;
        }
    }
}
