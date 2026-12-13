using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Button icons for on-screen prompts, drawn by code: PlayStation, Xbox and Switch buttons and
    /// matching keyboard keycaps. Cached; never change a canvas you get from here.
    /// action: "Confirm", "Back", "Action", "Action2", "PagePrev", "PageNext", "Start",
    /// "Move" (d-pad / arrow keys), "Stick" (left stick / WASD).
    /// </summary>
    public static partial class ButtonGlyphs
    {
        public const int Height = 16;

        static readonly Dictionary<int, PixelCanvas> Cache = new Dictionary<int, PixelCanvas>();
        static readonly string[] Actions = { "Confirm", "Back", "Action", "Action2", "PagePrev", "PageNext", "Start", "Move", "Stick" };

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Body = new Color32(46, 49, 58, 255);
        static readonly Color32 BodyLo = new Color32(28, 30, 36, 255);
        static readonly Color32 Rim = new Color32(150, 155, 166, 255);
        static readonly Color32 RimLo = new Color32(92, 96, 108, 255);
        static readonly Color32 White = new Color32(240, 241, 236, 255);
        static readonly Color32 KeyTop = new Color32(222, 224, 228, 255);
        static readonly Color32 KeyEdge = new Color32(132, 136, 146, 255);
        static readonly Color32 KeyInk = new Color32(22, 24, 28, 255);

        public static PixelCanvas Get(InputDevice device, string action)
        {
            int a = System.Array.IndexOf(Actions, action);
            if (a < 0) a = 0;
            int key = (int)device * 16 + a;
            if (Cache.TryGetValue(key, out var c)) return c;
            c = Paint(device, Actions[a]);
            Cache[key] = c;
            return c;
        }

        static PixelCanvas Paint(InputDevice device, string action)
        {
            if (device == InputDevice.Keyboard)
            {
                switch (action)
                {
                    case "Confirm": return Keycap("ENTER");
                    case "Back": return Keycap("ESC");
                    case "Action": return Keycap("R");
                    case "Action2": return Keycap("T");
                    case "PagePrev": return Keycap("Q");
                    case "PageNext": return Keycap("E");
                    case "Start": return Keycap("P");
                    case "Stick": return Keycap("WASD");
                    default: return ArrowKeys();
                }
            }
            var packed = PackGlyph(device, action);
            if (packed != null) return packed;
            switch (action)
            {
                case "PagePrev": return Shoulder(device == InputDevice.PlayStation ? "L1" : device == InputDevice.Xbox ? "LB" : "L");
                case "PageNext": return Shoulder(device == InputDevice.PlayStation ? "R1" : device == InputDevice.Xbox ? "RB" : "R");
                case "Move": return DPad();
                case "Stick": return Stick();
                case "Start": return StartButton(device);
            }
            if (device == InputDevice.PlayStation)
            {
                switch (action)
                {
                    case "Confirm": return Face(Shape.Cross, new Color32(124, 178, 236, 255));
                    case "Back": return Face(Shape.Circle, new Color32(240, 110, 108, 255));
                    case "Action": return Face(Shape.Square, new Color32(222, 148, 204, 255));
                    default: return Face(Shape.Triangle, new Color32(84, 208, 164, 255));
                }
            }
            if (device == InputDevice.Xbox)
            {
                switch (action)
                {
                    case "Confirm": return FaceLetter("A", new Color32(110, 206, 96, 255));
                    case "Back": return FaceLetter("B", new Color32(236, 92, 84, 255));
                    case "Action": return FaceLetter("X", new Color32(96, 156, 240, 255));
                    default: return FaceLetter("Y", new Color32(240, 204, 72, 255));
                }
            }
            switch (action)   // Switch: B confirms, A goes back (same positions as the other pads)
            {
                case "Confirm": return FaceLetter("B", White);
                case "Back": return FaceLetter("A", White);
                case "Action": return FaceLetter("Y", White);
                default: return FaceLetter("X", White);
            }
        }

        /// <summary>EggBoyColor pack icon baked into ButtonGlyphs.Pack.Generated.cs, or null.</summary>
        static PixelCanvas PackGlyph(InputDevice device, string action)
        {
            string dev = device.ToString();
            foreach (var icon in PackIcons)
            {
                if (icon[0] != dev || icon[1] != action) continue;
                int w = icon[2].Length, h = icon.Length - 2;
                var c = new PixelCanvas(w, Height, Clear);
                for (int r = 0; r < h && r < Height; r++)
                {
                    string row = icon[2 + r];
                    for (int x = 0; x < w && x < row.Length; x++)
                    {
                        int k = PackChars.IndexOf(row[x]);
                        if (k >= 0 && k < PackPalette.Length) c.Set(x, Height - 1 - r, PackPalette[k]);
                    }
                }
                return c;
            }
            return null;
        }

        enum Shape { Cross, Circle, Square, Triangle }

        static readonly string[][] Shapes =
        {
            new[] { "#.....#", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#.", "#.....#" },
            new[] { "..###..", ".#...#.", "#.....#", "#.....#", "#.....#", ".#...#.", "..###.." },
            new[] { "#######", "#.....#", "#.....#", "#.....#", "#.....#", "#.....#", "#######" },
            new[] { "...#...", "...#...", "..#.#..", "..#.#..", ".#...#.", ".#...#.", "#######" },
        };

        /// <summary>Round dark button, 15 px across, on a 15x16 canvas.</summary>
        static PixelCanvas Disc()
        {
            var c = new PixelCanvas(15, Height, Clear);
            for (int y = 0; y < 15; y++)
                for (int x = 0; x < 15; x++)
                {
                    float dx = x - 7f, dy = y - 7f, d = dx * dx + dy * dy;
                    if (d > 7.4f * 7.4f) continue;
                    bool edge = d > 6.3f * 6.3f;
                    // canvas rows count up from the bottom: y = 0 is the bottom of the button
                    Color32 col = edge ? (y >= 7 ? Rim : RimLo) : (y >= 5 ? Body : BodyLo);
                    c.Set(x, y, col);
                }
            return c;
        }

        static PixelCanvas Face(Shape shape, Color32 ink)
        {
            var c = Disc();
            string[] rows = Shapes[(int)shape];
            int oy = shape == Shape.Triangle ? 5 : 4;   // rows from the top of the canvas
            for (int r = 0; r < 7; r++)
                for (int col = 0; col < 7; col++)
                    if (rows[r][col] == '#') c.Set(4 + col, Height - 1 - (oy + r), ink);
            return c;
        }

        static PixelCanvas FaceLetter(string letter, Color32 ink)
        {
            var c = Disc();
            PixelText.Draw(c, letter, 8, 5, ink, PixFont.Body, Align.Center);
            return c;
        }

        static PixelCanvas Shoulder(string label)
        {
            int w = PixelUI.Measure(label, PixFont.Body) + 8;
            var c = new PixelCanvas(w, Height, Clear);
            RoundRect(c, 0, 2, w, 12, Body, Rim, RimLo);
            PixelText.Draw(c, label, w / 2, 5, White, PixFont.Body, Align.Center);
            return c;
        }

        static PixelCanvas StartButton(InputDevice device)
        {
            if (device == InputDevice.PlayStation)
            {
                var p = new PixelCanvas(13, Height, Clear);
                RoundRect(p, 0, 3, 13, 10, Body, Rim, RimLo);
                for (int i = 0; i < 3; i++) p.FillRect(3, 5 + i * 2, 7, 1, White);
                return p;
            }
            var c = Disc();
            if (device == InputDevice.Xbox)
                for (int i = 0; i < 3; i++) c.FillRect(4, 5 + i * 2, 7, 1, White);
            else { c.FillRect(4, 7, 7, 1, White); c.FillRect(7, 4, 1, 7, White); }
            return c;
        }

        static PixelCanvas DPad()
        {
            var c = new PixelCanvas(15, Height, Clear);
            // a plus shape with 5 px wide arms
            c.FillRect(5, 0, 5, 15, Rim); c.FillRect(0, 5, 15, 5, Rim);
            c.FillRect(6, 1, 3, 13, Body); c.FillRect(1, 6, 13, 3, Body);
            c.Set(7, 12, White); c.Set(7, 2, White); c.Set(2, 7, White); c.Set(12, 7, White);
            return c;
        }

        static PixelCanvas Stick()
        {
            var c = Disc();
            for (int y = 0; y < 15; y++)
                for (int x = 0; x < 15; x++)
                {
                    float dx = x - 7f, dy = y - 7f, d = dx * dx + dy * dy;
                    if (d <= 4.4f * 4.4f) c.Set(x, y, d > 3.3f * 3.3f ? Rim : RimLo);
                }
            PixelText.Draw(c, "L", 8, 6, White, PixFont.Small, Align.Center);
            return c;
        }

        static PixelCanvas Keycap(string label)
        {
            // single letters use the bold body font; longer key names use the small font so the cap stays compact
            PixFont font = label.Length == 1 ? PixFont.Body : PixFont.Small;
            int w = Mathf.Max(13, PixelUI.Measure(label, font) + 6);
            var c = new PixelCanvas(w, Height, Clear);
            RoundRect(c, 0, 1, w, 14, KeyTop, KeyTop, KeyEdge);
            c.FillRect(1, 1, w - 2, 2, KeyEdge);   // the front edge of the key
            PixelText.Draw(c, label, w / 2 + (label.Length == 1 ? 1 : 0), label.Length == 1 ? 3 : 5, KeyInk, font, Align.Center);
            return c;
        }

        static PixelCanvas ArrowKeys()
        {
            var c = new PixelCanvas(17, Height, Clear);
            RoundRect(c, 0, 1, 17, 14, KeyTop, KeyTop, KeyEdge);
            c.FillRect(1, 1, 15, 2, KeyEdge);
            // four small arrow heads
            c.Set(8, 12, KeyInk); c.FillRect(7, 11, 3, 1, KeyInk);            // up
            c.Set(8, 5, KeyInk); c.FillRect(7, 6, 3, 1, KeyInk);              // down
            c.Set(3, 8, KeyInk); c.FillRect(4, 7, 1, 3, KeyInk);              // left
            c.Set(13, 8, KeyInk); c.FillRect(12, 7, 1, 3, KeyInk);            // right
            return c;
        }

        /// <summary>Rounded box. (x, y) = bottom-left on the canvas.</summary>
        static void RoundRect(PixelCanvas c, int x, int y, int w, int h, Color32 fill, Color32 rimTop, Color32 rimBottom)
        {
            c.FillRect(x + 1, y, w - 2, h, rimBottom);
            c.FillRect(x, y + 1, w, h - 2, rimBottom);
            c.FillRect(x + 1, y + h / 2, w - 2, h - h / 2, rimTop);
            c.FillRect(x, y + h / 2, w, h - h / 2 - 1, rimTop);
            c.FillRect(x + 1, y + 1, w - 2, h - 2, fill);
        }
    }
}
