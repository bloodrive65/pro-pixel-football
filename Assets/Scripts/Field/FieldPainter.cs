using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Colors and labels for a field. Later this comes from each team's data.</summary>
    [System.Serializable]
    public class FieldStyle
    {
        public Color32 GrassLight = new Color32(92, 150, 64, 255);
        public Color32 GrassDark = new Color32(82, 138, 58, 255);
        public Color32 Surround = new Color32(64, 112, 48, 255);
        public Color32 Lines = new Color32(236, 238, 226, 255);
        public Color32 BottomEndZone = new Color32(30, 62, 140, 255);
        public Color32 TopEndZone = new Color32(150, 32, 44, 255);
        public Color32 EndZoneText = new Color32(236, 238, 226, 255);
        public Color32 Pylon = new Color32(255, 122, 0, 255);
        public Color32 MidfieldLogoFill = new Color32(58, 104, 46, 255);
        public string BottomEndZoneText = "HOME";
        public string TopEndZoneText = "AWAY";
        public string MidfieldText = "PPF";
        public bool ProHashMarks = true;
    }

    /// <summary>
    /// Draws a regulation football field as 16-bit pixel art, running up the screen.
    /// 120 x 53 1/3 yards, 10-yard end zones, yard lines every 5, numbers every 10,
    /// 1-yard ticks at the sidelines and hash marks, 2-yard try lines and pylons.
    /// Texture: x = across the field (left to right), y = along the field (bottom to top).
    /// </summary>
    public static class FieldPainter
    {
        const int P = FieldSpace.PixelsPerYard;

        public static PixelCanvas PaintField(FieldStyle s, Team home = null)
        {
            int mx = FieldSpace.MarginPixelsAcross, my = FieldSpace.MarginPixelsAlong;
            int fw = FieldSpace.FieldPixelsAcross, fl = FieldSpace.FieldPixelsAlong;
            var c = new PixelCanvas(FieldSpace.TextureWidth, FieldSpace.TextureHeight, s.Surround);

            // Mowing bands across the field every five yards.
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    int fx = x - mx, fy = y - my;
                    bool inField = fx >= 0 && fx < fw && fy >= 0 && fy < fl;
                    Color32 col;
                    bool grass = true;
                    if (!inField) col = s.Surround;
                    else if (fy < 10 * P) { col = s.BottomEndZone; grass = false; }
                    else if (fy >= 110 * P) { col = s.TopEndZone; grass = false; }
                    else col = (fy / (5 * P)) % 2 == 0 ? s.GrassLight : s.GrassDark;
                    c.Set(x, y, Speckle(col, x, y, grass));
                }

            // Sidelines and end lines (3 px, just outside the field of play).
            c.FillRect(mx - 3, my - 3, 3, fl + 6, s.Lines);
            c.FillRect(mx + fw, my - 3, 3, fl + 6, s.Lines);
            c.FillRect(mx - 3, my - 3, fw + 6, 3, s.Lines);
            c.FillRect(mx - 3, my + fl, fw + 6, 3, s.Lines);

            // Goal lines (2 px, part of the end zone).
            HLineMirrored(c, my, fl, mx, my + 10 * P - 2, fw, 2, s.Lines);

            // Yard lines every 5 yards; the 50 is a single line.
            for (int yd = 15; yd < 60; yd += 5) HLineMirrored(c, my, fl, mx, my + yd * P, fw, 1, s.Lines);
            c.FillRect(mx, my + 60 * P, fw, 1, s.Lines);

            // Hash marks (pro: 70'9" from each sideline; college: 60').
            float hashYards = s.ProHashMarks ? FieldSpace.ProHashFromSideline : 20f;
            int hashLeft = mx + Mathf.RoundToInt(hashYards * P);
            int hashRight = mx + fw - 1 - Mathf.RoundToInt(hashYards * P);

            // 1-yard ticks at both sidelines and both hash lines.
            for (int yd = 11; yd <= 60; yd++)
            {
                if (yd % 5 == 0) continue;
                int row = my + yd * P;
                HLineMirrored(c, my, fl, mx, row, 5, 1, s.Lines);              // left sideline
                HLineMirrored(c, my, fl, mx + fw - 5, row, 5, 1, s.Lines);     // right sideline
                HLineMirrored(c, my, fl, hashLeft - 3, row, 6, 1, s.Lines);    // left hash
                HLineMirrored(c, my, fl, hashRight - 2, row, 6, 1, s.Lines);   // right hash
            }

            // 2-yard try lines (1 yard wide, centered).
            HLineMirrored(c, my, fl, mx + fw / 2 - P / 2, my + 12 * P, P, 1, s.Lines);

            // Yard numbers: 10 ... 50 ... 10 on both sides, digits stacked upright with the
            // yard line between them. Both sidelines face the same end zone.
            const int scale = 2;
            int digitW = PixelFont.GlyphW * scale;   // 10 px
            int digitH = PixelFont.GlyphH * scale;   // 14 px
            int gap = 2;
            int leftCenter = mx + 11 * P;
            int rightCenter = mx + fw - 11 * P;
            for (int yd = 20; yd <= 100; yd += 10)
            {
                int label = yd <= 60 ? yd - 10 : 110 - yd;
                string t = label.ToString();
                int row = my + yd * P;
                int topY = row + gap + 1, bottomY = row - gap - digitH;
                int flip = yd > 60 ? 1 : 0;
                foreach (int center in new[] { leftCenter, rightCenter })
                {
                    c.Text(t.Substring(flip, 1), center - digitW / 2, topY, scale, s.Lines, flip * 180);
                    c.Text(t.Substring(1 - flip, 1), center - digitW / 2, bottomY, scale, s.Lines, flip * 180);
                }

                if (label != 50)
                {
                    bool pointsUp = yd > 60;
                    int tipY = pointsUp ? topY + digitH + 7 : bottomY - 7;
                    DrawArrow(c, leftCenter - 1, tipY, pointsUp, s.Lines);
                    DrawArrow(c, rightCenter - 1, tipY, pointsUp, s.Lines);
                }
            }

            // Midfield logo (covers the 50 line like a real field).
            int cx = mx + fw / 2, cy = my + 60 * P;
            if (home != null)
            {
                var badge = TeamArt.EmblemLarge(home);
                c.Blit(badge, cx-badge.Width/2, cy-badge.Height/2);
            }
            else
            {
                c.FillEllipse(cx, cy, 62, 44, s.Lines);
                c.FillEllipse(cx, cy, 59, 41, s.MidfieldLogoFill);
                int mw = PixelFont.MeasureWidth(s.MidfieldText, 4);
                c.Text(s.MidfieldText, cx - mw / 2, cy - PixelFont.GlyphH * 2, 4, s.Lines);
            }

            // End zone lettering: bottom reads normally, top is upside down.
            DrawEndZoneText(c, s.BottomEndZoneText, mx, my, fw, s.EndZoneText, 0);
            DrawEndZoneText(c, s.TopEndZoneText, mx, my + 110 * P, fw, s.EndZoneText, 180);

            // Pylons at the 8 corners of the end zones.
            foreach (int y in new[] { my - 3, my + 10 * P - 2, my + 110 * P, my + fl })
            {
                c.FillRect(mx - 3, y, 3, 3, s.Pylon);
                c.FillRect(mx + fw, y, 3, 3, s.Pylon);
            }

            return c;
        }

        /// <summary>
        /// Goal post seen from the 3/4 camera (pro style: single post set behind the end line,
        /// 18'6" between uprights, 10 ft crossbar). Uprights rise up the screen.
        /// farSide = the post at the top of the screen (its base is beyond the end line, above it on screen).
        /// Pivot = the point on the end line directly below the crossbar center.
        /// </summary>
        public static PixelCanvas PaintGoalPost(bool farSide, out Vector2 pivot01)
        {
            var c = new PixelCanvas(72, 100, new Color32(0, 0, 0, 0));
            var yellow = new Color32(250, 212, 40, 255);
            var shade = new Color32(196, 150, 20, 255);
            var pad = new Color32(60, 64, 80, 255);

            int cx = 36;
            int gy = farSide ? 6 : 26;           // end line point
            int barY = gy + 22;                  // crossbar height on screen
            int halfSpan = Mathf.RoundToInt(18.5f / 3f * FieldSpace.PixelsPerYard * 0.5f); // 31
            int upright = 46;

            // Base post 2 yards behind the end line, with gooseneck to the crossbar.
            if (farSide)
            {
                int baseY = gy + 20;
                c.FillRect(cx - 2, baseY - 1, 5, 3, pad);
                c.FillRect(cx - 1, baseY, 3, 22, shade);
                c.FillRect(cx - 1, barY, 3, baseY + 22 - barY, yellow);
            }
            else
            {
                int baseY = gy - 20;
                c.FillRect(cx - 3, baseY - 1, 7, 5, pad);
                c.FillRect(cx - 1, baseY + 4, 3, barY - baseY - 4, yellow);
                c.FillRect(cx + 1, baseY + 4, 1, barY - baseY - 4, shade);
            }

            // Crossbar and uprights.
            c.FillRect(cx - halfSpan, barY, halfSpan * 2 + 1, 3, yellow);
            c.FillRect(cx - halfSpan, barY, halfSpan * 2 + 1, 1, shade);
            c.FillRect(cx - halfSpan, barY, 3, upright, yellow);
            c.FillRect(cx + halfSpan - 2, barY, 3, upright, yellow);
            c.FillRect(cx - halfSpan + 2, barY + 1, 1, upright - 1, shade);
            c.FillRect(cx + halfSpan, barY + 1, 1, upright - 1, shade);

            pivot01 = new Vector2((cx + 0.5f) / c.Width, gy / (float)c.Height);
            return c;
        }

        // ---- helpers ----

        static Color32 Speckle(Color32 c, int x, int y, bool grass)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            int r = (int)(h % 100);
            int d;
            if (grass) d = r < 7 ? 12 : r < 14 ? -10 : r < 17 ? 22 : 0;
            else d = r < 5 ? 6 : r < 10 ? -6 : 0;
            return new Color32((byte)Mathf.Clamp(c.r + d, 0, 255), (byte)Mathf.Clamp(c.g + d, 0, 255),
                (byte)Mathf.Clamp(c.b + d / 2, 0, 255), 255);
        }

        /// <summary>Draws a horizontal line and its mirror on the other half of the field.</summary>
        static void HLineMirrored(PixelCanvas c, int my, int fl, int x, int y, int w, int h, Color32 col)
        {
            c.FillRect(x, y, w, h, col);
            int mirrorY = my + fl - 1 - (y - my) - (h - 1);
            c.FillRect(x, mirrorY, w, h, col);
        }

        static void DrawArrow(PixelCanvas c, int centerX, int tipY, bool pointsUp, Color32 col)
        {
            for (int i = 0; i < 5; i++)
            {
                int y = pointsUp ? tipY - i : tipY + i;
                c.FillRect(centerX - i, y, 2 * i + 1, 1, col);
            }
        }

        static void DrawEndZoneText(PixelCanvas c, string text, int mx, int zoneY, int fw, Color32 col, int rotation)
        {
            const int scale = 6;
            int tw = PixelFont.MeasureWidth(text, scale);
            int th = PixelFont.GlyphH * scale;
            int x = mx + (fw - tw) / 2;
            int y = zoneY + (10 * P - th) / 2;
            c.Text(text, x, y, scale, col, rotation);
        }
    }
}
