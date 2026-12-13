using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// The drawing surface for every menu and HUD: a 480x270 pixel canvas that is scaled up by whole
    /// numbers on screen. ALL coordinates here are x from the left and y from the TOP (0 = top row).
    /// Safe to use outside Unity (no engine calls), so screens can be rendered to PNG for checking.
    /// </summary>
    public class PixelUI
    {
        public const int W = 480, H = 270;
        public const int FooterHeight = 20;

        public readonly PixelCanvas Canvas;

        public PixelUI() { Canvas = new PixelCanvas(W, H, new Color32(0, 0, 0, 0)); }

        // ---------- shapes ----------

        public void Clear(Color32 c)
        {
            var px = Canvas.Pixels;
            for (int i = 0; i < px.Length; i++) px[i] = c;
        }

        /// <summary>Opaque rectangle (replaces what is there, including alpha).</summary>
        public void Fill(int x, int y, int w, int h, Color32 c)
        {
            if (!Clip(ref x, ref y, ref w, ref h)) return;
            var px = Canvas.Pixels;
            for (int yy = y; yy < y + h; yy++)
            {
                int row = (H - 1 - yy) * W;
                for (int xx = x; xx < x + w; xx++) px[row + xx] = c;
            }
        }

        /// <summary>Alpha-blended rectangle (use the color's alpha for see-through shades).</summary>
        public void Blend(int x, int y, int w, int h, Color32 c)
        {
            if (!Clip(ref x, ref y, ref w, ref h)) return;
            Canvas.BlendRect(x, H - y - h, w, h, c);
        }

        public void GradientV(int x, int y, int w, int h, Color32 top, Color32 bottom)
        {
            for (int i = 0; i < h; i++)
            {
                float t = h <= 1 ? 0f : i / (float)(h - 1);
                Blend(x, y + i, w, 1, Mix(top, bottom, t));
            }
        }

        public void GradientH(int x, int y, int w, int h, Color32 left, Color32 right)
        {
            for (int i = 0; i < w; i++)
            {
                float t = w <= 1 ? 0f : i / (float)(w - 1);
                Blend(x + i, y, 1, h, Mix(left, right, t));
            }
        }

        public void Frame(int x, int y, int w, int h, Color32 c, int thickness = 1)
        {
            if (w <= 0 || h <= 0) return;
            Blend(x, y, w, thickness, c);
            Blend(x, y + h - thickness, w, thickness, c);
            Blend(x, y + thickness, thickness, h - 2 * thickness, c);
            Blend(x + w - thickness, y + thickness, thickness, h - 2 * thickness, c);
        }

        /// <summary>Filled box with a 1 px border.</summary>
        public void Panel(int x, int y, int w, int h, Color32 fill, Color32 border)
        {
            Blend(x, y, w, h, fill);
            Frame(x, y, w, h, border);
        }

        public void Pixel(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            Canvas.Blend(x, H - 1 - y, c);
        }

        // ---------- text ----------

        /// <summary>
        /// Draws one line. y = the TOP of the capital letters. x = left edge, center or right edge
        /// depending on align. Returns the width in pixels.
        /// </summary>
        public int Text(string s, int x, int y, Color32 c, PixFont font = PixFont.Body, Align align = Align.Left, int scale = 1)
        {
            return PixelText.Draw(Canvas, s, x, y, c, font, align, scale);
        }

        public int TextShadow(string s, int x, int y, Color32 c, Color32 shadow, PixFont font = PixFont.Body, Align align = Align.Left, int scale = 1)
        {
            Text(s, x + scale, y + scale, shadow, font, align, scale);
            return Text(s, x, y, c, font, align, scale);
        }

        /// <summary>Word-wrapped text. Returns the height used.</summary>
        public int TextWrapped(string s, int x, int y, int maxWidth, Color32 c, PixFont font = PixFont.Body, int lineGap = 2)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int lineH = LineHeight(font) + lineGap;
            int used = 0;
            foreach (string para in s.Split('\n'))
            {
                string line = "";
                foreach (string word in para.Split(' '))
                {
                    string test = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Measure(test, font) > maxWidth)
                    {
                        Text(line, x, y + used, c, font);
                        used += lineH;
                        line = word;
                    }
                    else line = test;
                }
                Text(line, x, y + used, c, font);
                used += lineH;
            }
            return used - lineGap;
        }

        /// <summary>Shortens text with ".." so it fits maxWidth.</summary>
        public static string Fit(string s, int maxWidth, PixFont font = PixFont.Body, int scale = 1)
        {
            if (string.IsNullOrEmpty(s) || Measure(s, font, scale) <= maxWidth) return s;
            for (int n = s.Length - 1; n > 0; n--)
            {
                string t = s.Substring(0, n).TrimEnd() + "..";
                if (Measure(t, font, scale) <= maxWidth) return t;
            }
            return "";
        }

        public static int Measure(string s, PixFont font = PixFont.Body, int scale = 1)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            var f = PixFontData.Get(font);
            int w = 0;
            for (int i = 0; i < s.Length; i++) w += f.Advance[FontTable.Index(s[i])];
            // the last glyph's trailing gap is not part of the visible width
            int last = FontTable.Index(s[s.Length - 1]);
            w -= Mathf.Max(0, f.Advance[last] - f.Width[last]);
            return w * scale;
        }

        /// <summary>Height of a capital letter (text is positioned by the top of the capitals).</summary>
        public static int CapHeight(PixFont font = PixFont.Body, int scale = 1) => PixFontData.Get(font).CapHeight * scale;

        /// <summary>Capital height plus room for letters that hang below the line (g, j, p, q, y).</summary>
        public static int LineHeight(PixFont font = PixFont.Body, int scale = 1)
        {
            var f = PixFontData.Get(font);
            return (f.CapHeight + f.Descent) * scale;
        }

        // ---------- art ----------

        /// <summary>Draws pixel art with its top-left corner at (x, y).</summary>
        public void Sprite(PixelCanvas art, int x, int y, int scale = 1, bool flipX = false, byte alpha = 255)
        {
            if (art == null) return;
            Canvas.Blit(art, x, H - y - art.Height * scale, scale, flipX, alpha);
        }

        /// <summary>Draws pixel art centered on (cx, cy).</summary>
        public void SpriteCentered(PixelCanvas art, int cx, int cy, int scale = 1, bool flipX = false, byte alpha = 255)
        {
            if (art == null) return;
            Sprite(art, cx - art.Width * scale / 2, cy - art.Height * scale / 2, scale, flipX, alpha);
        }

        // ---------- button prompts ----------

        /// <summary>Button icon + short label, e.g. Prompt(x, y, input, "Back", "back"). y = top of a 16 px tall slot. Returns the width.</summary>
        public int Prompt(int x, int y, MenuInput input, string action, string label, Color32 c)
        {
            var glyph = ButtonGlyphs.Get(input != null ? input.Device : InputDevice.PlayStation, action);
            Sprite(glyph, x, y + (ButtonGlyphs.Height - glyph.Height) / 2);
            int w = glyph.Width;
            if (!string.IsNullOrEmpty(label))
            {
                w += 4;
                w += Text(label, x + w, y + (ButtonGlyphs.Height - CapHeight(PixFont.Body)) / 2, c, PixFont.Body);
            }
            return w;
        }

        public static int MeasurePrompt(MenuInput input, string action, string label)
        {
            var glyph = ButtonGlyphs.Get(input != null ? input.Device : InputDevice.PlayStation, action);
            return glyph.Width + (string.IsNullOrEmpty(label) ? 0 : 4 + Measure(label, PixFont.Body));
        }

        /// <summary>
        /// The standard prompt bar along the bottom. Pass pairs of action and label:
        /// Footer(input, "Back", "back", "Action", "random", "Confirm", "continue").
        /// "Confirm" sits on the right, everything else lines up from the left.
        /// </summary>
        public readonly Dictionary<string, Rect> FooterActions = new Dictionary<string, Rect>();
        public void Footer(MenuInput input, params string[] actionLabelPairs)
        {
            int top = H - FooterHeight;
            Blend(0, top, W, FooterHeight, new Color32(0, 0, 0, 170));
            Blend(0, top, W, 1, UiTheme.Line);
            int y = top + 2;
            int left = 8, right = W - 8;
            for (int i = 0; i + 1 < actionLabelPairs.Length; i += 2)
            {
                string action = actionLabelPairs[i], label = actionLabelPairs[i + 1];
                if (action == "Confirm" || action == "Start")
                {
                    int w = MeasurePrompt(input, action, label);
                    right -= w;
                    FooterActions[action] = new Rect(right,top,w,FooterHeight);
                    Prompt(right, y, input, action, label, UiTheme.Text);
                    right -= 12;
                }
                else
                {
                    int width = Prompt(left, y, input, action, label, UiTheme.Text);
                    FooterActions[action] = new Rect(left,top,width,FooterHeight);
                    left += width + 12;
                }
            }
        }

        // ---------- helpers ----------

        public static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t + 0.5f), (byte)(a.g + (b.g - a.g) * t + 0.5f),
                (byte)(a.b + (b.b - a.b) * t + 0.5f), (byte)(a.a + (b.a - a.a) * t + 0.5f));
        }

        public static Color32 WithAlpha(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

        static bool Clip(ref int x, ref int y, ref int w, ref int h)
        {
            if (x < 0) { w += x; x = 0; }
            if (y < 0) { h += y; y = 0; }
            if (x + w > W) w = W - x;
            if (y + h > H) h = H - y;
            return w > 0 && h > 0;
        }
    }

    /// <summary>Draws the UI fonts onto any PixelCanvas (art, signs, jersey numbers). Coordinates: x from the left, y from the TOP of that canvas.</summary>
    public static class PixelText
    {
        /// <summary>y = top of the capital letters, counted from the top row of the canvas. Returns the width.</summary>
        public static int Draw(PixelCanvas canvas, string s, int x, int y, Color32 c, PixFont font = PixFont.Body, Align align = Align.Left, int scale = 1)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            var f = PixFontData.Get(font);
            int width = PixelUI.Measure(s, font, scale);
            if (align == Align.Center) x -= width / 2;
            else if (align == Align.Right) x -= width;

            int pen = x;
            int h = canvas.Height;
            for (int i = 0; i < s.Length; i++)
            {
                int g = FontTable.Index(s[i]);
                int gw = f.Width[g];
                var bits = f.Bits[g];
                if (gw > 0)
                {
                    for (int r = 0; r < f.Rows; r++)
                    {
                        uint row = bits[r];
                        if (row == 0) continue;
                        int py = y + (r - f.Above) * scale;
                        for (int col = 0; col < gw; col++)
                        {
                            if ((row & (1u << (gw - 1 - col))) == 0) continue;
                            if (scale == 1) canvas.Blend(pen + col, h - 1 - py, c);
                            else canvas.BlendRect(pen + col * scale, h - py - scale, scale, scale, c);
                        }
                    }
                }
                pen += f.Advance[g] * scale;
            }
            return width;
        }
    }
}
