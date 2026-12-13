using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Pregame matchup band shown while the camera drifts over the field (overlay, Opaque = false):
    /// stadium name, both team names, two helmets facing each other with VS, records, one featured star per team
    /// (portrait, number + name, position, overall) and the weather line. About 9 seconds; Confirm skips.
    /// Visitors on the left, home on the right. Sandbox-safe.
    /// </summary>
    public class PregameIntro : UiScreen
    {
        public const float Duration = 9.0f;     // total, including the slide out
        public const float InTime = 0.9f;
        public const float OutTime = 0.35f;

        public readonly Team Away, Home;
        public Action Completed;
        public float Elapsed { get; private set; }
        public bool Done { get; private set; }

        readonly Player awayStar, homeStar;
        float outStart = -1f;

        public override bool Opaque => false;

        public PregameIntro(Team away, Team home)
        {
            Away = away; Home = home;
            awayStar = away != null ? away.BestPlayer() : null;
            homeStar = home != null ? home.BestPlayer() : null;
        }

        public override void Tick(MenuInput input, float dt)
        {
            if (Done) return;
            Elapsed += dt;
            if (outStart < 0f && input != null && input.Confirm && Elapsed > 0.15f) outStart = Elapsed;
            if (outStart < 0f && Elapsed >= Duration - OutTime) outStart = Elapsed;
            if (outStart >= 0f && Elapsed - outStart >= OutTime)
            {
                Done = true;
                Completed?.Invoke();
            }
        }

        // ---------------- drawing ----------------

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float EaseOut(float t) { t = Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        /// <summary>0..1 how far an element that starts at 'start' and takes 'len' seconds has come in (and goes out together).</summary>
        float Phase(float start, float len)
        {
            float a = EaseOut((Elapsed - start) / len);
            if (outStart >= 0f) a *= 1f - Clamp01((Elapsed - outStart) / OutTime);
            return a;
        }

        const int BandTop = 88, BandH = 110;          // main band
        const int StadiumY = 70, StadiumH = 15;
        const int WeatherY = 201, WeatherH = 15;

        public override void Draw(PixelUI ui)
        {
            if (Done) return;
            float band = Phase(0f, 0.35f);
            if (band <= 0.001f) return;
            int cy = BandTop + BandH / 2;
            int h = Mathf.RoundToInt(BandH * band);
            int top = cy - h / 2;

            // main band: dark glass with bright rules
            ui.Blend(0, top, PixelUI.W, h, new Color32(10, 11, 14, 214));
            ui.Blend(0, top, PixelUI.W, 2, new Color32(238, 239, 234, 150));
            ui.Blend(0, top + h - 2, PixelUI.W, 2, new Color32(238, 239, 234, 150));
            // a soft center light behind the helmets
            if (band > 0.9f)
                for (int i = 0; i < 6; i++)
                    ui.Blend(240 - 70 + i * 8, top + 4, 140 - i * 16, h - 8, new Color32(255, 255, 255, 5));

            // stadium strip and weather strip
            float strips = Phase(0.15f, 0.3f);
            if (strips > 0.01f)
            {
                int sw = Mathf.RoundToInt(PixelUI.W * strips);
                int sx = (PixelUI.W - sw) / 2;
                ui.Blend(sx, StadiumY, sw, StadiumH, new Color32(10, 11, 14, 200));
                ui.Blend(sx, WeatherY, sw, WeatherH, new Color32(10, 11, 14, 200));
                if (strips > 0.85f)
                {
                    string stadium = PixelUI.Fit(string.IsNullOrEmpty(MatchSetup.Stadium) ? "Stadium" : MatchSetup.Stadium, 300, PixFont.Body);
                    ui.TextShadow(stadium, 240, StadiumY + 4, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Center);
                    string weather = PixelUI.Fit(MatchSetup.WeatherLine ?? "", 440, PixFont.Body);
                    ui.TextShadow(weather, 240, WeatherY + 4, UiTheme.Accent, UiTheme.Black, PixFont.Body, Align.Center);
                }
            }
            if (band < 0.95f) return;

            // helmets slide in from the sides and meet at VS
            float helm = Phase(0.25f, 0.5f);
            int slide = Mathf.RoundToInt((1f - helm) * 120f);
            byte ha = (byte)Mathf.RoundToInt(255f * Clamp01(helm * 1.5f));
            DrawTeamCenter(ui, Away, false, 188 - slide, ha);
            DrawTeamCenter(ui, Home, true, 292 + slide, ha);
            float vs = Phase(0.55f, 0.25f);
            if (vs > 0.01f)
            {
                int s = vs > 0.7f ? 1 : 2;   // a quick "stamp": big then settles
                int vy = 133 - (s == 2 ? 7 : 0);
                ui.TextShadow("VS", 240, vy, UiTheme.Text, UiTheme.Black, PixFont.Title, Align.Center, s);
            }

            // featured stars
            float star = Phase(0.6f, 0.45f);
            if (star > 0.01f)
            {
                int off = Mathf.RoundToInt((1f - star) * 24f);
                byte sa = (byte)Mathf.RoundToInt(255f * star);
                DrawStar(ui, Away, false, awayStar, 82 - off, sa, 30, 134);
                DrawStar(ui, Home, true, homeStar, 398 + off, sa, 450, 346);
            }

            // skip prompt
            if (Elapsed > 0.8f && outStart < 0f)
                ui.Prompt(PixelUI.W - 8 - PixelUI.MeasurePrompt(Host != null ? Host.Input : null, "Confirm", "Skip"), PixelUI.H - 22, Host != null ? Host.Input : null, "Confirm", "Skip", UiTheme.Text);
        }

        void DrawTeamCenter(PixelUI ui, Team t, bool home, int cx, byte alpha)
        {
            if (t == null) return;
            string name = PixelUI.Fit(t.Nickname, 100, PixFont.Big);
            if (alpha > 200)
                ui.TextShadow(name, cx, BandTop + 10, UiTheme.Text, UiTheme.Black, PixFont.Big, Align.Center);
            var helmet = TeamArt.HelmetLarge(t, !home);
            if (helmet != null)
                ui.Sprite(helmet, cx - helmet.Width / 2, BandTop + 26 + (56 - helmet.Height) / 2, 1, false, alpha);
            if (alpha > 200)
                ui.TextShadow(t.Record, cx, BandTop + 88, UiTheme.Text, UiTheme.Black, PixFont.Big, Align.Center);
        }

        void DrawStar(PixelUI ui, Team t, bool home, Player p, int cx, byte alpha, int posX, int ovrX)
        {
            if (t == null || p == null) return;
            var portrait = TeamArt.Portrait(t, home, p.Number, p.SkinTone, true, p.AppearanceSeed);
            if (portrait != null)
                ui.Sprite(portrait, cx - portrait.Width / 2, BandTop + 82 - portrait.Height, 1, false, alpha);
            if (alpha < 200) return;
            // POS and OVR columns beside the portrait
            ui.TextShadow("POS", posX, BandTop + 22, UiTheme.TextDim, UiTheme.Black, PixFont.Big, Align.Center);
            ui.TextShadow(p.Position, posX, BandTop + 38, UiTheme.Text, UiTheme.Black, PixFont.Title, Align.Center);
            ui.TextShadow("OVR", ovrX, BandTop + 22, UiTheme.TextDim, UiTheme.Black, PixFont.Big, Align.Center);
            ui.TextShadow(p.Overall.ToString(), ovrX, BandTop + 38, UiTheme.RatingColor(p.Overall), UiTheme.Black, PixFont.Title, Align.Center);
            // star + number + short name under the portrait
            string label = PixelUI.Fit("#" + p.Number + " " + p.ShortName, 120, PixFont.Body);
            int w = PixelUI.Measure(label, PixFont.Body) + 10;
            int x = cx - w / 2;
            DrawStarIcon(ui, x, BandTop + 88, UiTheme.Accent);
            ui.TextShadow(label, x + 10, BandTop + 89, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Left);
        }

        static readonly string[] StarIcon =
        {
            "...X...",
            "...X...",
            "XXXXXXX",
            ".XXXXX.",
            "..XXX..",
            ".XX.XX.",
            "X.....X",
        };

        static void DrawStarIcon(PixelUI ui, int x, int y, Color32 c)
        {
            for (int r = 0; r < StarIcon.Length; r++)
                for (int k = 0; k < StarIcon[r].Length; k++)
                    if (StarIcon[r][k] == 'X') { ui.Pixel(x + k + 1, y + r + 1, UiTheme.Black); }
            for (int r = 0; r < StarIcon.Length; r++)
                for (int k = 0; k < StarIcon[r].Length; k++)
                    if (StarIcon[r][k] == 'X') ui.Pixel(x + k, y + r, c);
        }
    }
}
