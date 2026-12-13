using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Draws simple shapes (polygons, ellipses, thick lines, arcs) onto a PixelCanvas from a design
    /// described in its own units, so the same drawing can be made at several sizes.
    /// Design coordinates: x from the left, y from the TOP. No smoothing: crisp pixel-art edges.
    /// </summary>
    public class VectorPen
    {
        public readonly PixelCanvas C;
        public float OX, OY, S = 1f;   // canvas pixel = O + design * S

        public VectorPen(PixelCanvas canvas) { C = canvas; }

        public VectorPen At(float ox, float oy, float scale) { OX = ox; OY = oy; S = scale; return this; }

        void Put(int px, int py, Color32 col)
        {
            if (col.a == 255 || col.a == 0) C.Set(px, C.Height - 1 - py, col);
            else C.Blend(px, C.Height - 1 - py, col);
        }

        /// <summary>Fills every pixel whose center passes the test. Bounds are in design units.</summary>
        public void Fill(float minX, float minY, float maxX, float maxY, Func<float, float, bool> inside, Color32 col)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(OX + minX * S)), x1 = Mathf.Min(C.Width - 1, Mathf.CeilToInt(OX + maxX * S));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(OY + minY * S)), y1 = Mathf.Min(C.Height - 1, Mathf.CeilToInt(OY + maxY * S));
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f - OX) / S, dy = (py + 0.5f - OY) / S;
                    if (inside(dx, dy)) Put(px, py, col);
                }
        }

        public void Rect(float x, float y, float w, float h, Color32 col)
        {
            Fill(x, y, x + w, y + h, (dx, dy) => dx >= x && dx < x + w && dy >= y && dy < y + h, col);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 col)
        {
            Fill(cx - rx, cy - ry, cx + rx, cy + ry,
                (dx, dy) => (dx - cx) * (dx - cx) / (rx * rx) + (dy - cy) * (dy - cy) / (ry * ry) <= 1f, col);
        }

        /// <summary>Ring between an outer and inner ellipse; only rows above yMax are drawn (for arches).</summary>
        public void EllipseRing(float cx, float cy, float rxo, float ryo, float rxi, float ryi, Color32 col, float yMax = 1e9f)
        {
            Fill(cx - rxo, cy - ryo, cx + rxo, Mathf.Min(cy + ryo, yMax), (dx, dy) =>
            {
                if (dy > yMax) return false;
                float o = (dx - cx) * (dx - cx) / (rxo * rxo) + (dy - cy) * (dy - cy) / (ryo * ryo);
                float i = (dx - cx) * (dx - cx) / (rxi * rxi) + (dy - cy) * (dy - cy) / (ryi * ryi);
                return o <= 1f && i > 1f;
            }, col);
        }

        /// <summary>Filled polygon: Poly(color, x0, y0, x1, y1, ...).</summary>
        public void Poly(Color32 col, params float[] p)
        {
            float minX = 1e9f, minY = 1e9f, maxX = -1e9f, maxY = -1e9f;
            for (int i = 0; i < p.Length; i += 2)
            {
                minX = Mathf.Min(minX, p[i]); maxX = Mathf.Max(maxX, p[i]);
                minY = Mathf.Min(minY, p[i + 1]); maxY = Mathf.Max(maxY, p[i + 1]);
            }
            int n = p.Length / 2;
            Fill(minX, minY, maxX, maxY, (dx, dy) =>
            {
                bool inside = false;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                    if ((yi > dy) != (yj > dy) && dx < (xj - xi) * (dy - yi) / (yj - yi) + xi) inside = !inside;
                }
                return inside;
            }, col);
        }

        /// <summary>Thick line with round ends. Never thinner than one pixel.</summary>
        public void Line(float x0, float y0, float x1, float y1, float width, Color32 col)
        {
            float half = Mathf.Max(width, 1.05f / S) * 0.5f;
            float vx = x1 - x0, vy = y1 - y0, len2 = vx * vx + vy * vy;
            Fill(Mathf.Min(x0, x1) - half, Mathf.Min(y0, y1) - half, Mathf.Max(x0, x1) + half, Mathf.Max(y0, y1) + half, (dx, dy) =>
            {
                float t = len2 <= 0f ? 0f : Mathf.Clamp01(((dx - x0) * vx + (dy - y0) * vy) / len2);
                float ex = dx - (x0 + vx * t), ey = dy - (y0 + vy * t);
                return ex * ex + ey * ey <= half * half;
            }, col);
        }

        /// <summary>Part of a ring. Angles in degrees, 0 = right, 90 = DOWN, 180 = left, 270 = up; a0 less than a1.</summary>
        public void Arc(float cx, float cy, float r, float width, float a0, float a1, Color32 col)
        {
            float half = Mathf.Max(width, 1.05f / S) * 0.5f;
            Fill(cx - r - half, cy - r - half, cx + r + half, cy + r + half, (dx, dy) =>
            {
                float ex = dx - cx, ey = dy - cy;
                float d = Mathf.Sqrt(ex * ex + ey * ey);
                if (Mathf.Abs(d - r) > half) return false;
                float a = Mathf.Atan2(ey, ex) * 57.29578f;
                if (a < 0f) a += 360f;
                return (a >= a0 && a <= a1) || (a + 360f >= a0 && a + 360f <= a1);
            }, col);
        }

        public void Star(float cx, float cy, float rOuter, float rInner, int points, float rotationDeg, Color32 col)
        {
            var p = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = (rotationDeg + i * 180f / points) * 0.0174533f;
                float r = (i % 2 == 0) ? rOuter : rInner;
                p[i * 2] = cx + Mathf.Cos(a) * r; p[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            Poly(col, p);
        }

        /// <summary>Darkens (amount above 0) or lightens (below 0) the opaque pixels that pass the test.</summary>
        public void Shade(float minX, float minY, float maxX, float maxY, Func<float, float, bool> inside, float amount)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(OX + minX * S)), x1 = Mathf.Min(C.Width - 1, Mathf.CeilToInt(OX + maxX * S));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(OY + minY * S)), y1 = Mathf.Min(C.Height - 1, Mathf.CeilToInt(OY + maxY * S));
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    Color32 c = C.Get(px, C.Height - 1 - py);
                    if (c.a == 0) continue;
                    float dx = (px + 0.5f - OX) / S, dy = (py + 0.5f - OY) / S;
                    if (!inside(dx, dy)) continue;
                    C.Set(px, C.Height - 1 - py, amount >= 0f ? Uniforms.Darken(c, amount) : Uniforms.Lighten(c, -amount));
                }
        }

        /// <summary>Puts a one-pixel outline around everything drawn so far.</summary>
        public static void Outline(PixelCanvas c, Color32 col, bool corners = false)
        {
            var src = (Color32[])c.Pixels.Clone();
            int w = c.Width, h = c.Height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    bool near = Solid(src, w, h, x - 1, y) || Solid(src, w, h, x + 1, y) || Solid(src, w, h, x, y - 1) || Solid(src, w, h, x, y + 1);
                    if (!near && corners)
                        near = Solid(src, w, h, x - 1, y - 1) || Solid(src, w, h, x + 1, y - 1) || Solid(src, w, h, x - 1, y + 1) || Solid(src, w, h, x + 1, y + 1);
                    if (near) c.Pixels[y * w + x] = col;
                }
        }

        static bool Solid(Color32[] px, int w, int h, int x, int y) => x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a != 0;
    }
}
