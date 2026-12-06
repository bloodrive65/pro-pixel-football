using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Colors and labels for a field. Later this comes from each team's data.</summary>
    [System.Serializable]
    public class FieldStyle
    {
        public Color32 GrassLight = new Color32(76, 154, 62, 255);
        public Color32 GrassDark = new Color32(66, 138, 54, 255);
        public Color32 Surround = new Color32(52, 112, 46, 255);
        public Color32 Lines = new Color32(242, 242, 236, 255);
        public Color32 LeftEndZone = new Color32(30, 62, 140, 255);
        public Color32 RightEndZone = new Color32(150, 32, 44, 255);
        public Color32 EndZoneText = new Color32(242, 242, 236, 255);
        public Color32 Pylon = new Color32(255, 122, 0, 255);
        public Color32 MidfieldLogoFill = new Color32(40, 96, 40, 255);
        public string LeftEndZoneText = "HOME";
        public string RightEndZoneText = "AWAY";
        public string MidfieldText = "PPF";
        public bool ProHashMarks = true;
    }

    /// <summary>
    /// Draws a regulation football field as 16-bit pixel art.
    /// 120 x 53 1/3 yards, 10-yard end zones, yard lines every 5, numbers every 10,
    /// 1-yard ticks at the sidelines and hash marks, 2-yard try lines and pylons.
    /// </summary>
    public static class FieldPainter
    {
        const int PX = FieldSpace.PixelsPerYardX;
        const int PY = FieldSpace.PixelsPerYardY;

        public static PixelCanvas PaintField(FieldStyle s)
        {
            int mx = FieldSpace.MarginPixelsX, my = FieldSpace.MarginPixelsY;
            int fw = FieldSpace.FieldPixelsX, fh = FieldSpace.FieldPixelsY;
            var c = new PixelCanvas(FieldSpace.TexturePixelsX, FieldSpace.TexturePixelsY, s.Surround);
            int W = c.Width;

            // Grass: 5-yard mowing stripes, with subtle pixel speckle for a 16-bit feel.
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < W; x++)
                {
                    int fx = x - mx, fy = y - my;
                    bool inField = fx >= 0 && fx < fw && fy >= 0 && fy < fh;
                    Color32 baseColor;
                    if (!inField) baseColor = s.Surround;
                    else if (fx < 10 * PX) baseColor = s.LeftEndZone;
                    else if (fx >= 110 * PX) baseColor = s.RightEndZone;
                    else baseColor = ((fx - 10 * PX) / (5 * PX)) % 2 == 0 ? s.GrassLight : s.GrassDark;
                    c.Set(x, y, Speckle(baseColor, x, y, inField && fx >= 10 * PX && fx < 110 * PX));
                }

            // Sidelines and end lines (2 px, just outside the field of play).
            c.FillRect(mx - 2, my - 2, fw + 4, 2, s.Lines);
            c.FillRect(mx - 2, my + fh, fw + 4, 2, s.Lines);
            c.FillRect(mx - 2, my - 2, 2, fh + 4, s.Lines);
            c.FillRect(mx + fw, my - 2, 2, fh + 4, s.Lines);

            // Goal lines (2 px, part of the end zone).
            VLineMirrored(c, mx + 10 * PX - 2, my, fh, s.Lines, 2);

            // Yard lines every 5 yards; the 50 is a single center line.
            for (int yd = 15; yd < 60; yd += 5) VLineMirrored(c, mx + yd * PX, my, fh, s.Lines, 1);
            c.FillRect(mx + 60 * PX, my, 1, fh, s.Lines);

            // Hash mark positions (pro: 70'9" from each sideline; college: 60').
            float hashYards = s.ProHashMarks ? FieldSpace.ProHashFromSideline : 20f;
            int hashLow = Mathf.RoundToInt(hashYards * PY);
            int hashHigh = fh - hashLow;

            // 1-yard ticks at both sidelines and both hash lines.
            for (int yd = 11; yd < 60; yd++)
            {
                if (yd % 5 == 0) continue;
                int col = mx + yd * PX;
                TickMirrored(c, col, my, 3, s.Lines);                 // bottom sideline
                TickMirrored(c, col, my + fh - 3, 3, s.Lines);        // top sideline
                TickMirrored(c, col, my + hashLow - 1, 2, s.Lines);   // lower hash
                TickMirrored(c, col, my + hashHigh - 1, 2, s.Lines);  // upper hash
            }
            // Hash ticks on the 5-yard lines are already covered by the full line.

            // 2-yard try lines (1 yard long, centered).
            int tryLen = PY;
            VLineMirrored(c, mx + 12 * PX, my + fh / 2 - tryLen / 2, tryLen, s.Lines, 1);

            // Yard numbers: 10, 20, 30, 40, 50, 40, 30, 20, 10.
            // Bottom set reads from the bottom sideline; top set is upside down (reads from the top sideline).
            // Real fields: numbers are 6 ft tall, tops 12 yards from the sideline.
            const int scale = 2;
            int numH = PixelFont.GlyphH * scale;              // 14 px
            int bottomY = my + 12 * PY - numH;                // top edge 12 yards from bottom sideline
            int topY = my + fh - 12 * PY;                     // top edge (after rotation) 12 yards from top sideline
            for (int yd = 20; yd <= 100; yd += 10)
            {
                int label = yd <= 60 ? yd - 10 : 110 - yd;
                string t = label.ToString();
                int col = mx + yd * PX;
                DrawNumber(c, t, col, bottomY, scale, s.Lines, false);
                DrawNumber(c, t, col, topY, scale, s.Lines, true);

                if (label != 50)
                {
                    bool pointsLeft = yd < 60;
                    DrawArrow(c, col, bottomY + numH / 2, scale, pointsLeft, s.Lines);
                    DrawArrow(c, col, topY + numH / 2, scale, pointsLeft, s.Lines);
                }
            }

            // Midfield logo (covers the 50 line like a real field).
            int cx = mx + 60 * PX, cy = my + fh / 2;
            c.FillEllipse(cx, cy, 34, 24, s.Lines);
            c.FillEllipse(cx, cy, 32, 22, s.MidfieldLogoFill);
            int mw = PixelFont.MeasureWidth(s.MidfieldText, 2);
            c.Text(s.MidfieldText, cx - mw / 2, cy - PixelFont.GlyphH, 2, s.Lines);

            // End zone lettering, running along the end zone.
            DrawEndZoneText(c, s.LeftEndZoneText, mx, my, fh, s.EndZoneText, 90);
            DrawEndZoneText(c, s.RightEndZoneText, mx + 110 * PX, my, fh, s.EndZoneText, 270);

            // Pylons at the 8 corners of the end zones.
            foreach (int x in new[] { mx - 2, mx + 10 * PX - 2, mx + 110 * PX, mx + fw })
            {
                c.FillRect(x, my - 3, 2, 3, s.Pylon);
                c.FillRect(x, my + fh, 2, 3, s.Pylon);
            }

            return c;
        }

        /// <summary>
        /// Goal post sprite (pro style: single offset post, 18'6" wide, 10 ft crossbar).
        /// Drawn at a slight angle so the crossbar reads in the 3/4 view.
        /// Pivot = ground point under the crossbar center (on the end line).
        /// </summary>
        public static PixelCanvas PaintGoalPost(out Vector2 pivot01)
        {
            var c = new PixelCanvas(32, 100, new Color32(0, 0, 0, 0));
            var yellow = new Color32(250, 212, 40, 255);
            var shade = new Color32(196, 150, 20, 255);
            var pad = new Color32(70, 70, 80, 255);

            int gx = 16, gy = 30;          // ground point under the crossbar center
            int barH = 12;                 // crossbar height (10 ft, scaled)
            int halfSpan = 18;             // half of 18'6" across the field (squashed)
            int slant = 10;                // 3/4 view slant
            int upright = 40;             // upright height above crossbar

            int bx = gx, by = gy + barH;   // crossbar center
            int x0 = bx - slant, y0 = by - halfSpan;
            int x1 = bx + slant, y1 = by + halfSpan;

            // Base post (padded) with gooseneck, set behind the end line.
            c.FillRect(gx - 7, gy - 2, 3, 3, pad);
            c.FillRect(gx - 6, gy, 2, barH - 3, shade);
            c.Line(gx - 6, gy + barH - 3, bx, by, shade, 2);

            // Crossbar and uprights.
            c.Line(x0, y0, x1, y1, yellow, 2);
            c.FillRect(x0, y0, 2, upright, yellow);
            c.FillRect(x1, y1, 2, upright, yellow);
            c.FillRect(x0 + 1, y0, 1, upright, shade);
            c.FillRect(x1 + 1, y1, 1, upright, shade);

            pivot01 = new Vector2(gx / (float)c.Width, gy / (float)c.Height);
            return c;
        }

        // ---- helpers ----

        static Color32 Speckle(Color32 c, int x, int y, bool enabled)
        {
            if (!enabled) return c;
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            int r = (int)(h % 23);
            int d = r == 0 ? 8 : r == 1 ? -8 : 0;
            return new Color32((byte)Mathf.Clamp(c.r + d, 0, 255), (byte)Mathf.Clamp(c.g + d, 0, 255),
                (byte)Mathf.Clamp(c.b + d, 0, 255), 255);
        }

        static void VLineMirrored(PixelCanvas c, int x, int y, int h, Color32 col, int w)
        {
            c.FillRect(x, y, w, h, col);
            c.FillRect(c.Width - x - w, y, w, h, col);
        }

        static void TickMirrored(PixelCanvas c, int x, int y, int h, Color32 col)
        {
            c.FillRect(x, y, 1, h, col);
            c.FillRect(c.Width - 1 - x, y, 1, h, col);
        }

        static void DrawNumber(PixelCanvas c, string t, int lineX, int y, int scale, Color32 col, bool upsideDown)
        {
            int gw = PixelFont.GlyphW * scale;
            int gap = 3;
            int leftX = lineX - gap - gw + 1;
            int rightX = lineX + gap;
            // Two digits sit either side of the yard line. Upside-down numbers swap sides.
            string first = t.Substring(0, 1), second = t.Substring(1, 1);
            if (upsideDown)
            {
                c.Text(second, leftX, y, scale, col, 180);
                c.Text(first, rightX, y, scale, col, 180);
            }
            else
            {
                c.Text(first, leftX, y, scale, col);
                c.Text(second, rightX, y, scale, col);
            }
        }

        static void DrawArrow(PixelCanvas c, int lineX, int midY, int scale, bool pointsLeft, Color32 col)
        {
            int gw = PixelFont.GlyphW * scale;
            int off = 3 + gw + 3;
            int tipX = pointsLeft ? lineX - off - 4 : lineX + off + 4;
            for (int i = 0; i < 4; i++)
            {
                int x = pointsLeft ? tipX + i : tipX - i;
                c.FillRect(x, midY - i, 1, 2 * i + 1, col);
            }
        }

        static void DrawEndZoneText(PixelCanvas c, string text, int zoneX, int my, int fh, Color32 col, int rotation)
        {
            const int scale = 4;
            int tw = PixelFont.MeasureWidth(text, scale);
            int th = PixelFont.GlyphH * scale;
            int zoneW = 10 * PX;
            int x = zoneX + (zoneW - th) / 2;
            int y = my + (fh - tw) / 2;
            c.Text(text, x, y, scale, col, rotation);
        }
    }
}
