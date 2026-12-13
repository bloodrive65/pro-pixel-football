using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    // The team symbols. Each one is an original drawing in a 32 x 32 box (x right, y down),
    // made of simple shapes so it can be drawn at any size: on badges, helmets and the field.
    // p = pen, a = main color, b = second color, f = the color of the field behind (for cut-outs).
    public static partial class TeamArt
    {
        delegate void Icon(VectorPen p, Color32 a, Color32 b, Color32 f);

        /// <summary>Badge outline per symbol: C = circle, S = shield, H = hexagon, D = diamond.</summary>
        static readonly Dictionary<string, KeyValuePair<char, Icon>> Icons = new Dictionary<string, KeyValuePair<char, Icon>>
        {
            { "harbormen", Make('C', Anchor) }, { "skyliners", Make('S', Skyline) }, { "founders", Make('S', Quill) },
            { "ironclads", Make('H', Warship) }, { "forgemen", Make('H', Anvil) }, { "riveters", Make('C', HexNut) },
            { "gearheads", Make('C', Gear) }, { "blizzard", Make('H', Snowflake) }, { "firebirds", Make('S', Flame) },
            { "outlaws", Make('C', Hat) }, { "barracudas", Make('C', Barracuda) }, { "tarpons", Make('S', Tarpon) },
            { "wildcatters", Make('H', Derrick) }, { "stallions", Make('S', Horse) }, { "bandits", Make('D', Mask) },
            { "twisters", Make('C', Tornado) }, { "sentinels", Make('S', Tower) }, { "monarchs", Make('S', Crown) },
            { "oaks", Make('C', Oak) }, { "breakers", Make('C', Wave) }, { "frost", Make('D', Crystals) },
            { "grizzlies", Make('C', Paw) }, { "archers", Make('S', ArchAndArrow) }, { "racers", Make('H', CheckeredFlag) },
            { "krewe", Make('D', Trumpet) }, { "blues", Make('C', MusicNote) }, { "smelters", Make('H', Crucible) },
            { "thoroughbreds", Make('C', Rosette) }, { "comets", Make('C', Comet) }, { "fog", Make('S', BridgeInFog) },
            { "evergreens", Make('S', Pine) }, { "summit", Make('H', Mountain) },
        };

        static KeyValuePair<char, Icon> Make(char badge, Icon icon) => new KeyValuePair<char, Icon>(badge, icon);

        static bool FindIcon(Team t, out char badge, out Icon icon)
        {
            badge = 'S'; icon = null;
            if (t == null || string.IsNullOrEmpty(t.Nickname)) return false;
            if (!Icons.TryGetValue(t.Nickname.Trim().ToLowerInvariant(), out var kv)) return false;
            badge = kv.Key; icon = kv.Value;
            return true;
        }

        static void Anchor(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Ellipse(16, 5.5f, 4, 4, a); p.Ellipse(16, 5.5f, 1.8f, 1.8f, f);
            p.Line(16, 9, 16, 27, 3.2f, a);
            p.Line(9.5f, 13, 22.5f, 13, 2.6f, b);
            p.Arc(16, 17, 11, 3.2f, 15, 165, a);
            p.Poly(a, 2, 15, 9, 18, 4, 24); p.Poly(a, 30, 15, 23, 18, 28, 24);
        }

        static void Skyline(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Rect(4, 15, 7, 15, a); p.Rect(12.5f, 7, 7, 23, b); p.Rect(21, 12, 7, 18, a);
            p.Line(16, 1.5f, 16, 7, 1.6f, b);
            p.Poly(b, 13.5f, 7, 16, 4, 18.5f, 7);
            for (int i = 0; i < 4; i++) { p.Rect(14.2f, 10 + i * 4.6f, 1.4f, 2.2f, f); p.Rect(16.9f, 10 + i * 4.6f, 1.4f, 2.2f, f); }
            for (int i = 0; i < 3; i++) { p.Rect(5.6f, 18 + i * 4, 1.5f, 2, f); p.Rect(8.2f, 18 + i * 4, 1.5f, 2, f); p.Rect(22.6f, 15 + i * 4.6f, 1.5f, 2.2f, f); p.Rect(25.2f, 15 + i * 4.6f, 1.5f, 2.2f, f); }
            p.Rect(2, 29, 28, 2, a);
        }

        static void Quill(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 27, 2, 30, 7, 27, 15, 20, 22, 12, 26, 10, 24, 12, 16, 18, 8);
            p.Line(27, 4, 11, 25, 1.2f, f);
            p.Line(22, 16.5f, 26.5f, 15.5f, 1f, f); p.Line(18.5f, 20.5f, 23, 20, 1f, f); p.Line(17, 10, 17.5f, 15, 1f, f);
            p.Line(11, 25, 4, 30.5f, 1.8f, b);
            p.Poly(b, 2, 31.5f, 5.5f, 27.5f, 7, 29.5f);
        }

        static void Warship(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 1, 19, 31, 19, 27, 26, 5, 26);
            p.Rect(11, 12.5f, 10, 6.5f, a); p.Line(21, 15, 29.5f, 13.5f, 2.2f, a);
            p.Rect(6, 8, 3.2f, 11, a); p.Rect(5.2f, 7, 4.8f, 1.8f, b);
            for (int i = 0; i < 6; i++) p.Ellipse(6 + i * 4, 22.3f, 0.9f, 0.9f, f);
            p.Line(1, 29.5f, 31, 29.5f, 1.8f, b);
        }

        static void Anvil(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 8, 8, 30, 8, 30, 13, 23, 15, 21, 19, 21, 22, 26, 24.5f, 26, 29, 7, 29, 7, 24.5f, 12, 22, 12, 17, 8, 14);
            p.Poly(a, 0.5f, 9, 8, 8, 8, 14, 4, 12.5f);
            p.Line(9, 10.2f, 29, 10.2f, 1.2f, b);
        }

        static void HexNut(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Star(16, 16, 14.5f, 12.56f, 6, 0, a);
            p.Ellipse(16, 16, 6.5f, 6.5f, b); p.Ellipse(16, 16, 4.6f, 4.6f, f);
        }

        static void Gear(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            for (int i = 0; i < 8; i++)
            {
                float an = i * 45f * 0.0174533f, cx = Mathf.Cos(an), sy = Mathf.Sin(an);
                p.Line(16 + cx * 9, 16 + sy * 9, 16 + cx * 13.2f, 16 + sy * 13.2f, 4.6f, a);
            }
            p.Ellipse(16, 16, 10.6f, 10.6f, a); p.Ellipse(16, 16, 6.2f, 6.2f, b); p.Ellipse(16, 16, 3.6f, 3.6f, f);
        }

        static void Snowflake(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            for (int i = 0; i < 6; i++)
            {
                float an = (i * 60f - 90f) * 0.0174533f, cx = Mathf.Cos(an), sy = Mathf.Sin(an);
                p.Line(16, 16, 16 + cx * 14, 16 + sy * 14, 2.4f, a);
                float bx = 16 + cx * 8.5f, by = 16 + sy * 8.5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float bn = an + s * 0.9f;
                    p.Line(bx, by, bx + Mathf.Cos(bn) * 4.6f, by + Mathf.Sin(bn) * 4.6f, 1.8f, a);
                }
            }
            p.Ellipse(16, 16, 3.2f, 3.2f, b);
        }

        static void Flame(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 17, 0.5f, 22, 8, 26.5f, 16, 26, 24, 21, 30, 16, 31.5f, 11, 30, 6, 24, 5.5f, 17, 8, 11, 11.5f, 15, 13, 7);
            p.Poly(b, 16.5f, 13, 20.5f, 20, 20, 26, 16, 29, 12, 26, 11.5f, 21, 14, 17);
        }

        static void Hat(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Ellipse(16, 22.5f, 15.5f, 4.2f, a); p.Ellipse(16, 20.3f, 13, 2.6f, f);
            p.Poly(a, 8.5f, 22, 9.5f, 9, 13.5f, 6, 16, 9, 18.5f, 6, 22.5f, 9, 23.5f, 22);
            p.Rect(9, 17.2f, 14, 2.8f, b);
        }

        static void Barracuda(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 0.5f, 16.5f, 7, 12, 19, 10.5f, 26, 13.5f, 31.5f, 8, 29.5f, 16, 31.5f, 24, 26, 18.5f, 19, 21.5f, 8, 20.5f);
            p.Poly(a, 13, 11, 17.5f, 5.5f, 20, 11); p.Poly(a, 14, 20.5f, 17, 25.5f, 19.5f, 21);
            p.Poly(f, 0.5f, 16.5f, 7.5f, 16.2f, 7.5f, 17.6f);
            p.Ellipse(6.5f, 14.4f, 1.1f, 1.1f, f);
            p.Line(11, 16, 24, 15.6f, 1.2f, b);
        }

        static void Tarpon(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Arc(15, 25, 13.5f, 7.5f, 205, 338, a);
            p.Poly(a, 26, 15, 31, 20.5f, 27, 24.5f, 23.5f, 19);                 // head, diving to the right
            p.Poly(a, 1.5f, 24, 0.5f, 14.5f, 5, 19.5f, 8.5f, 16.5f, 7, 26);     // tail
            p.Poly(a, 12, 8.5f, 16.5f, 3, 19, 9);                              // back fin
            p.Ellipse(27.2f, 19.6f, 1.1f, 1.1f, f);
            p.Line(3, 30, 9, 28.8f, 1.6f, b); p.Line(11.5f, 30, 20, 28.8f, 1.6f, b); p.Line(22.5f, 30, 29, 28.8f, 1.6f, b);
        }

        static void Derrick(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Line(16, 3, 6, 29, 2.2f, a); p.Line(16, 3, 26, 29, 2.2f, a);
            p.Line(8.5f, 22.5f, 23.5f, 22.5f, 1.6f, a); p.Line(11, 16, 21, 16, 1.6f, a); p.Line(13.5f, 9.5f, 18.5f, 9.5f, 1.6f, a);
            p.Line(8.5f, 22.5f, 21, 16, 1.2f, a); p.Line(23.5f, 22.5f, 11, 16, 1.2f, a);
            p.Line(11, 16, 18.5f, 9.5f, 1.2f, a); p.Line(21, 16, 13.5f, 9.5f, 1.2f, a);
            p.Rect(12.5f, 1, 7, 2.6f, b); p.Rect(3, 28.6f, 26, 2.6f, b);
        }

        static void Horse(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 9, 31, 7, 23, 9, 15, 13, 9, 12.5f, 2.5f, 17, 6.5f, 21.5f, 6, 26, 12, 30.5f, 19.5f, 29, 23.5f, 25, 24, 21, 20.5f, 18.5f, 21.5f, 20, 26, 24, 31);
            p.Poly(b, 12.5f, 2.5f, 13, 9, 9, 15, 7, 23, 9, 31, 5, 27, 3.5f, 20, 5, 13, 8.5f, 7);   // mane
            p.Ellipse(20.5f, 11.5f, 1.3f, 1.3f, f);
            p.Line(27, 21.3f, 29.3f, 20.6f, 1f, f);
        }

        static void Mask(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 1.5f, 11, 9, 9, 16, 11.5f, 23, 9, 30.5f, 11, 30, 18.5f, 24, 22.5f, 18.5f, 20, 16, 17.5f, 13.5f, 20, 8, 22.5f, 2, 18.5f);
            p.Ellipse(9.5f, 15.3f, 3.6f, 2.4f, f); p.Ellipse(22.5f, 15.3f, 3.6f, 2.4f, f);
            p.Line(2, 26, 30, 26, 1.8f, b); p.Line(6, 29.5f, 26, 29.5f, 1.8f, b);
            p.Line(10, 3, 22, 3, 1.8f, b); p.Line(5, 6, 27, 6, 1.8f, b);
        }

        static void Tornado(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Ellipse(16, 4.5f, 14, 3.4f, a); p.Ellipse(15, 10.5f, 10.5f, 2.8f, b); p.Ellipse(17.5f, 15.7f, 7.8f, 2.4f, a);
            p.Ellipse(15.5f, 20.3f, 5.4f, 2.1f, b); p.Ellipse(17.5f, 24.5f, 3.4f, 1.8f, a); p.Ellipse(16, 28.4f, 2f, 1.5f, b);
        }

        static void Tower(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Rect(9.5f, 11, 13, 17, a); p.Rect(6.5f, 3.5f, 19, 8, a);
            p.Rect(10.5f, 3.5f, 3.2f, 3.4f, f); p.Rect(18.3f, 3.5f, 3.2f, 3.4f, f);
            p.Rect(5.5f, 27, 21, 3.6f, b);
            p.Rect(14.8f, 15, 2.4f, 8, f); p.Rect(12.6f, 17.6f, 6.8f, 2.2f, f);
        }

        static void Crown(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 4, 24, 2, 9, 9.5f, 16, 16, 4.5f, 22.5f, 16, 30, 9, 28, 24);
            p.Rect(4, 24.5f, 24, 4.2f, b);
            p.Ellipse(2.2f, 8, 2.2f, 2.2f, b); p.Ellipse(16, 3.6f, 2.4f, 2.4f, b); p.Ellipse(29.8f, 8, 2.2f, 2.2f, b);
            p.Ellipse(16, 18.5f, 2.2f, 2.8f, f);
        }

        static void Oak(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(b, 13.5f, 17, 18.5f, 17, 19.5f, 27.5f, 24, 30.5f, 8, 30.5f, 12.5f, 27.5f);
            p.Ellipse(16, 10, 10.5f, 8.5f, a); p.Ellipse(8, 14.5f, 6.5f, 5.6f, a); p.Ellipse(24, 14.5f, 6.5f, 5.6f, a);
            p.Ellipse(12, 6.5f, 4.6f, 3.6f, a); p.Ellipse(21, 7, 4.6f, 3.6f, a);
            p.Line(16, 20, 16, 14, 1.4f, b); p.Line(16, 16.5f, 12.5f, 13, 1.2f, b); p.Line(16, 15.5f, 19.5f, 12.5f, 1.2f, b);
        }

        static void Wave(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 0.5f, 29, 1.5f, 19, 5.5f, 10.5f, 12.5f, 5, 20.5f, 4.5f, 27, 8.5f, 29.5f, 14.5f, 25.5f, 12.5f, 21.5f, 11.5f, 18, 13.5f, 17.5f, 17.5f, 20.5f, 22, 26.5f, 25.5f, 31.5f, 29);
            p.Ellipse(27.8f, 16.2f, 1.9f, 1.9f, b); p.Ellipse(24, 15.6f, 1.4f, 1.4f, b); p.Ellipse(29.6f, 20.4f, 1.3f, 1.3f, b);
            p.Arc(15.5f, 22, 9.5f, 1.4f, 200, 285, f);
            p.Line(1, 30.6f, 31, 30.6f, 1.6f, b);
        }

        static void Crystals(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(b, 6.5f, 9, 10.5f, 16, 9.5f, 30, 4.5f, 30, 2.5f, 17);
            p.Poly(b, 26, 7, 29.5f, 16, 27.5f, 30, 22.5f, 30, 22, 15);
            p.Poly(a, 16, 0.5f, 21.5f, 11, 19, 30.5f, 13, 30.5f, 10.5f, 11);
            p.Line(16, 2, 16, 29, 1f, f); p.Line(10.8f, 11, 16, 14, 1f, f); p.Line(21.2f, 11, 16, 14, 1f, f);
        }

        static void Paw(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Ellipse(16, 22, 8.6f, 7, a); p.Ellipse(9.5f, 26, 4, 3.4f, a); p.Ellipse(22.5f, 26, 4, 3.4f, a);
            p.Ellipse(5.5f, 13, 3.1f, 4.1f, a); p.Ellipse(12, 7.6f, 3.3f, 4.3f, a); p.Ellipse(20, 7.6f, 3.3f, 4.3f, a); p.Ellipse(26.5f, 13, 3.1f, 4.1f, a);
            p.Poly(b, 4, 8.6f, 5.2f, 4.5f, 6.8f, 8.8f); p.Poly(b, 10.6f, 3, 12, -1, 13.4f, 3); p.Poly(b, 18.6f, 3, 20, -1, 21.4f, 3); p.Poly(b, 25.2f, 8.8f, 26.8f, 4.5f, 28, 8.6f);
        }

        static void ArchAndArrow(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.EllipseRing(16, 30, 13.5f, 28, 9.8f, 23.8f, a, 30);
            p.Line(0.5f, 18, 27, 18, 2f, b);
            p.Poly(b, 31.5f, 18, 25, 13.2f, 25, 22.8f);
            p.Poly(b, 0.5f, 14.2f, 5, 18, 0.5f, 21.8f, 3, 18);
        }

        static void CheckeredFlag(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Line(5, 2.5f, 5, 30, 2.2f, b); p.Ellipse(5, 2.5f, 1.8f, 1.8f, b);
            p.Rect(7, 4, 23, 17, a);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    if (((r + c) & 1) == 1) p.Rect(7.8f + c * 5.4f, 4.8f + r * 5.2f, 5.4f, 5.2f, f);
        }

        static void Trumpet(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Line(3, 15, 22, 15, 3f, a);
            p.Poly(a, 20, 12.6f, 24, 11.5f, 31.5f, 5, 31.5f, 25, 24, 18.5f, 20, 17.4f);
            p.Rect(0.5f, 13, 2.6f, 4, b);
            p.EllipseRing(13, 19.5f, 7, 4.6f, 4.6f, 2.4f, a);
            for (int i = 0; i < 3; i++) { p.Rect(8.6f + i * 3.6f, 8.5f, 2.2f, 9, a); p.Rect(8 + i * 3.6f, 7, 3.4f, 1.8f, b); }
            p.Line(29.5f, 7, 29.5f, 23, 1.4f, b);
        }

        static void MusicNote(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Line(11.2f, 7, 11.2f, 24, 2.4f, a); p.Line(25.2f, 4.5f, 25.2f, 21.5f, 2.4f, a);
            p.Poly(b, 10, 3.8f, 26.4f, 1, 26.4f, 7.2f, 10, 10);
            p.Ellipse(7.6f, 25, 4.8f, 3.7f, a); p.Ellipse(21.6f, 22.5f, 4.8f, 3.7f, a);
        }

        static void Crucible(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 2, 6, 21, 4, 22.5f, 9, 19, 19, 6, 20.5f);
            p.Line(1, 5.5f, 22.5f, 3.4f, 2f, a);
            p.Line(10, 2, 13, -1, 1.4f, a); p.Line(13, -1, 17, 0.5f, 1.4f, a);
            p.Poly(b, 20.5f, 7, 24.5f, 8, 26.5f, 14, 27, 28.5f, 22.5f, 28.5f, 23, 15);
            p.Ellipse(24.5f, 29.4f, 6.2f, 1.9f, b);
            p.Ellipse(15, 25, 1.2f, 1.2f, b); p.Ellipse(18.5f, 22.5f, 0.9f, 0.9f, b); p.Ellipse(30, 23, 1f, 1f, b); p.Ellipse(12.5f, 29.5f, 0.9f, 0.9f, b);
        }

        static void Rosette(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(b, 10.5f, 17, 15.5f, 19.5f, 12, 31.5f, 9.3f, 27.4f, 5.6f, 29.4f);
            p.Poly(b, 21.5f, 17, 16.5f, 19.5f, 20, 31.5f, 22.7f, 27.4f, 26.4f, 29.4f);
            for (int i = 0; i < 12; i++)
            {
                float an = i * 30f * 0.0174533f;
                p.Ellipse(16 + Mathf.Cos(an) * 9.2f, 12 + Mathf.Sin(an) * 9.2f, 2.9f, 2.9f, a);
            }
            p.Ellipse(16, 12, 9.2f, 9.2f, a); p.Ellipse(16, 12, 6.6f, 6.6f, b); p.Ellipse(16, 12, 4.4f, 4.4f, a);
            p.Line(16, 9.4f, 16, 14.6f, 1.6f, f); p.Line(14.6f, 10.6f, 16, 9.4f, 1.2f, f);
        }

        static void Comet(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(b, 18, 4.5f, 0.5f, 17, 3.5f, 20, 19.5f, 11.5f);
            p.Poly(a, 19.5f, 11.5f, 1.5f, 25, 5.5f, 27.5f, 22, 15.5f);
            p.Poly(b, 22, 15.5f, 9.5f, 30.5f, 14, 31.5f, 26, 17.5f);
            p.Ellipse(23.5f, 9.5f, 7.2f, 7.2f, a); p.Ellipse(25.2f, 7.6f, 2.4f, 2.4f, b);
        }

        static void BridgeInFog(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Line(11.2f, 3.5f, 0.5f, 20, 1.5f, a); p.Line(20.8f, 3.5f, 31.5f, 20, 1.5f, a);
            p.Rect(9.3f, 1.5f, 3.8f, 23, a); p.Rect(18.9f, 1.5f, 3.8f, 23, a);
            p.Rect(9.3f, 5, 13.4f, 2.4f, a); p.Rect(9.3f, 12, 13.4f, 2.4f, a);
            p.Rect(0.5f, 19.5f, 31, 3f, a);
            p.Line(2.5f, 26.6f, 22, 26.6f, 3f, b); p.Line(10, 30.4f, 29.5f, 30.4f, 3f, b);
        }

        static void Pine(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Rect(13.8f, 26, 4.4f, 5.4f, b);
            p.Poly(a, 16, 13, 29, 27, 3, 27); p.Poly(a, 16, 6.5f, 26, 19, 6, 19); p.Poly(a, 16, 0.5f, 23, 11, 9, 11);
        }

        static void Mountain(VectorPen p, Color32 a, Color32 b, Color32 f)
        {
            p.Poly(a, 0.5f, 29.5f, 12, 5, 17, 14, 21.5f, 8.5f, 31.5f, 29.5f);
            p.Poly(b, 12, 5, 15.6f, 11.6f, 13.6f, 14.4f, 11.6f, 11.8f, 9.4f, 15, 7.9f, 13.6f);
            p.Poly(b, 21.5f, 8.5f, 25, 15.8f, 22.6f, 14.6f, 20.6f, 17, 18.6f, 12.2f);
            p.Line(0.5f, 30.6f, 31.5f, 30.6f, 1.6f, b);
        }
    }
}
