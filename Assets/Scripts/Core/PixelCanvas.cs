using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Simple pixel drawing surface used to generate pixel art from code.</summary>
    public class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;

        public PixelCanvas(int width, int height, Color32 fill)
        {
            Width = width;
            Height = height;
            Pixels = new Color32[width * height];
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = fill;
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            Pixels[y * Width + x] = c;
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return new Color32(0, 0, 0, 0);
            return Pixels[y * Width + x];
        }

        public void FillRect(int x, int y, int w, int h, Color32 c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Set(xx, yy, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c, int thickness = 1)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                FillRect(x0, y0, thickness, thickness, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void FillEllipse(int cx, int cy, int rx, int ry, Color32 fill)
        {
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                    if ((x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry) <= 1f)
                        Set(cx + x, cy + y, fill);
        }

        public void EllipseOutline(int cx, int cy, int rx, int ry, Color32 c)
        {
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                {
                    bool inside = Inside(x, y, rx, ry);
                    if (!inside) continue;
                    if (!Inside(x + 1, y, rx, ry) || !Inside(x - 1, y, rx, ry) ||
                        !Inside(x, y + 1, rx, ry) || !Inside(x, y - 1, rx, ry))
                        Set(cx + x, cy + y, c);
                }
        }

        static bool Inside(int x, int y, int rx, int ry) =>
            (x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry) <= 1f;

        /// <summary>
        /// Draws text in the built-in 5x7 pixel font.
        /// rotation: 0 = upright, 180 = upside down, 90 = reads bottom-to-top, 270 = reads top-to-bottom.
        /// (x, y) is the bottom-left corner of the (rotated) text box.
        /// </summary>
        public void Text(string text, int x, int y, int scale, Color32 c, int rotation = 0)
        {
            bool[,] grid = PixelFont.Render(text, scale, out int tw, out int th);
            for (int v = 0; v < th; v++)
                for (int u = 0; u < tw; u++)
                {
                    if (!grid[u, v]) continue;
                    switch (rotation)
                    {
                        case 180: Set(x + tw - 1 - u, y + th - 1 - v, c); break;
                        case 90: Set(x + (th - 1 - v), y + u, c); break;
                        case 270: Set(x + v, y + tw - 1 - u, c); break;
                        default: Set(x + u, y + v, c); break;
                    }
                }
        }

        /// <summary>Alpha-blends one pixel onto the canvas (works on transparent canvases too).</summary>
        public void Blend(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height || c.a == 0) return;
            int i = y * Width + x;
            if (c.a == 255) { Pixels[i] = c; return; }
            Color32 d = Pixels[i];
            if (d.a == 0) { Pixels[i] = c; return; }
            int sa = c.a, da = d.a * (255 - sa) / 255, oa = sa + da;
            Pixels[i] = new Color32(
                (byte)((c.r * sa + d.r * da) / oa), (byte)((c.g * sa + d.g * da) / oa),
                (byte)((c.b * sa + d.b * da) / oa), (byte)oa);
        }

        public void BlendRect(int x, int y, int w, int h, Color32 c)
        {
            if (c.a == 0) return;
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Blend(xx, yy, c);
        }

        /// <summary>
        /// Alpha-blended copy of another canvas. (x, y) = where its bottom-left corner goes.
        /// scale = whole-number enlargement, flipX = mirror, alpha = overall see-through (255 = solid).
        /// </summary>
        public void Blit(PixelCanvas src, int x, int y, int scale = 1, bool flipX = false, byte alpha = 255)
        {
            if (src == null || alpha == 0 || scale < 1) return;
            for (int sy = 0; sy < src.Height; sy++)
                for (int sx = 0; sx < src.Width; sx++)
                {
                    Color32 c = src.Pixels[sy * src.Width + (flipX ? src.Width - 1 - sx : sx)];
                    if (c.a == 0) continue;
                    if (alpha != 255) c.a = (byte)(c.a * alpha / 255);
                    if (scale == 1) Blend(x + sx, y + sy, c);
                    else BlendRect(x + sx * scale, y + sy * scale, scale, scale, c);
                }
        }

        /// <summary>Runtime Unity sprite: crisp pixels, 10 pixels per yard. pivot01 = (0..1, 0..1) from the bottom-left. Unity only.</summary>
        public Sprite ToSprite(Vector2 pivot01, string name = "PixelSprite")
        {
            var tex = ToTexture(name);
            var sprite = Sprite.Create(tex, new Rect(0, 0, Width, Height), pivot01, FieldSpace.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public Texture2D ToTexture(string name)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(Pixels);
            tex.Apply(false, false);
            return tex;
        }
    }

    /// <summary>Tiny 5x7 pixel font (digits, capital letters and a few symbols).</summary>
    public static class PixelFont
    {
        public const int GlyphW = 5, GlyphH = 7, Spacing = 1;

        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            {'0', new[]{"01110","10001","10011","10101","11001","10001","01110"}},
            {'1', new[]{"00100","01100","00100","00100","00100","00100","01110"}},
            {'2', new[]{"01110","10001","00001","00010","00100","01000","11111"}},
            {'3', new[]{"11110","00001","00001","01110","00001","00001","11110"}},
            {'4', new[]{"00010","00110","01010","10010","11111","00010","00010"}},
            {'5', new[]{"11111","10000","11110","00001","00001","10001","01110"}},
            {'6', new[]{"00110","01000","10000","11110","10001","10001","01110"}},
            {'7', new[]{"11111","00001","00010","00100","01000","01000","01000"}},
            {'8', new[]{"01110","10001","10001","01110","10001","10001","01110"}},
            {'9', new[]{"01110","10001","10001","01111","00001","00010","01100"}},
            {'A', new[]{"01110","10001","10001","11111","10001","10001","10001"}},
            {'B', new[]{"11110","10001","10001","11110","10001","10001","11110"}},
            {'C', new[]{"01110","10001","10000","10000","10000","10001","01110"}},
            {'D', new[]{"11110","10001","10001","10001","10001","10001","11110"}},
            {'E', new[]{"11111","10000","10000","11110","10000","10000","11111"}},
            {'F', new[]{"11111","10000","10000","11110","10000","10000","10000"}},
            {'G', new[]{"01110","10001","10000","10111","10001","10001","01111"}},
            {'H', new[]{"10001","10001","10001","11111","10001","10001","10001"}},
            {'I', new[]{"01110","00100","00100","00100","00100","00100","01110"}},
            {'J', new[]{"00111","00010","00010","00010","00010","10010","01100"}},
            {'K', new[]{"10001","10010","10100","11000","10100","10010","10001"}},
            {'L', new[]{"10000","10000","10000","10000","10000","10000","11111"}},
            {'M', new[]{"10001","11011","10101","10101","10001","10001","10001"}},
            {'N', new[]{"10001","10001","11001","10101","10011","10001","10001"}},
            {'O', new[]{"01110","10001","10001","10001","10001","10001","01110"}},
            {'P', new[]{"11110","10001","10001","11110","10000","10000","10000"}},
            {'Q', new[]{"01110","10001","10001","10001","10101","10010","01101"}},
            {'R', new[]{"11110","10001","10001","11110","10100","10010","10001"}},
            {'S', new[]{"01111","10000","10000","01110","00001","00001","11110"}},
            {'T', new[]{"11111","00100","00100","00100","00100","00100","00100"}},
            {'U', new[]{"10001","10001","10001","10001","10001","10001","01110"}},
            {'V', new[]{"10001","10001","10001","10001","10001","01010","00100"}},
            {'W', new[]{"10001","10001","10001","10101","10101","10101","01010"}},
            {'X', new[]{"10001","10001","01010","00100","01010","10001","10001"}},
            {'Y', new[]{"10001","10001","01010","00100","00100","00100","00100"}},
            {'Z', new[]{"11111","00001","00010","00100","01000","10000","11111"}},
            {'-', new[]{"00000","00000","00000","11111","00000","00000","00000"}},
            {' ', new[]{"00000","00000","00000","00000","00000","00000","00000"}},
        };

        /// <summary>Renders text to a grid indexed [x, y] with y = 0 at the bottom.</summary>
        public static bool[,] Render(string text, int scale, out int width, out int height)
        {
            text = text.ToUpperInvariant();
            int n = text.Length;
            width = Mathf.Max(1, (n * (GlyphW + Spacing) - Spacing) * scale);
            height = GlyphH * scale;
            var grid = new bool[width, height];
            for (int i = 0; i < n; i++)
            {
                if (!Glyphs.TryGetValue(text[i], out var rows)) continue;
                int ox = i * (GlyphW + Spacing) * scale;
                for (int r = 0; r < GlyphH; r++)
                    for (int col = 0; col < GlyphW; col++)
                    {
                        if (rows[r][col] != '1') continue;
                        int gy = (GlyphH - 1 - r) * scale;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                grid[ox + col * scale + sx, gy + sy] = true;
                    }
            }
            return grid;
        }

        public static int MeasureWidth(string text, int scale) =>
            Mathf.Max(1, (text.Length * (GlyphW + Spacing) - Spacing) * scale);
    }
}
