using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Title / main menu: night stadium, the wordmark, five choices, and a featured team in the spotlight
    /// that changes every few seconds. Sandbox-safe.
    /// </summary>
    public class MainMenuScreen : UiScreen
    {
        enum Item { Exhibition, Teams, Practice, Settings, Quit }

        static readonly Item[] Items = { Item.Exhibition, Item.Teams, Item.Practice, Item.Settings, Item.Quit };
        static readonly string[] Labels = { "EXHIBITION", "TEAMS", "PRACTICE", "SETTINGS", "QUIT" };

        int selected;
        float time;
        float cursorAnim = 1f;     // 0 -> 1 after each move, slides the highlight
        int prevSelected;
        int featured;              // index into league teams
        float featureTime;         // seconds the current team has been shown
        const float FeatureHold = 5.5f;

        static int rememberSelected;

        /// <summary>Set the time directly (previews) so the animation can be rendered at any moment.</summary>
        public float Time { get => time; set => time = value; }
        public int Selected { get => selected; set => selected = Math.Max(0, Math.Min(Items.Length - 1, value)); }

        public override void OnEnter()
        {
            selected = rememberSelected;
            prevSelected = selected;
            var lg = GameSession.League;
            if (lg != null && lg.Teams.Count > 0 && featured == 0)
                featured = Math.Abs(Environment.TickCount) % lg.Teams.Count;
        }

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            featureTime += dt;
            cursorAnim = Math.Min(1f, cursorAnim + dt * 9f);
            SavedTick.Advance(dt);
            var lg = GameSession.League;
            if (featureTime > FeatureHold && lg != null && lg.Teams.Count > 0)
            {
                featureTime = 0f;
                featured = (featured + 1) % lg.Teams.Count;
            }

            if (input.Up) Move(-1);
            else if (input.Down) Move(1);
            else if (input.Back) { if (selected != Items.Length - 1) Move(Items.Length - 1 - selected); }
            else if (input.Confirm) Activate(Items[selected]);
        }

        void Move(int d)
        {
            prevSelected = selected;
            selected = (selected + d + Items.Length) % Items.Length;
            rememberSelected = selected;
            cursorAnim = 0f;
        }

        void Activate(Item item)
        {
            rememberSelected = selected;
            switch (item)
            {
                case Item.Exhibition:
                    if (!MenuApp.EnsureLeague()) return;
                    Host?.Push(new ExhibitionScreen());
                    break;
                case Item.Teams:
                    if (!MenuApp.EnsureLeague()) return;
                    Host?.Push(new TeamsScreen());
                    break;
                case Item.Practice:
                    MatchSetup.End();
                    UiHost.LoadScene(SceneNames.Field);
                    break;
                case Item.Settings:
                    Host?.Push(new SettingsScreen());
                    break;
                case Item.Quit:
                    Host?.Push(new ConfirmDialog("Quit game?", UiHost.Quit));
                    break;
            }
        }

        public override void Draw(PixelUI ui)
        {
            ui.Sprite(MenuArt.Stadium(), 0, 0);
            MenuArt.StadiumLights(ui, time);

            DrawFeatured(ui);

            // Wordmark, with a chrome shine that sweeps across every few seconds.
            float cycle = time % 6f;
            float shine = cycle < 1.1f ? cycle / 1.1f : -1f;
            MenuArt.Wordmark(ui, 26, 38, shine);

            DrawItems(ui);

            ui.Footer(Host != null ? Host.Input : (lastInput ?? FallbackInput), "Confirm", "select");
            SavedTick.Draw(ui);
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput FallbackInput => fallback ?? (fallback = new MenuInput());

        void DrawItems(PixelUI ui)
        {
            int x = 26, y0 = 120, step = 22, w = 168, h = 19;
            // dark plate behind the list so it reads over the field
            ui.Blend(x - 6, y0 - 6, w + 12, step * Items.Length + 8, new Color32(0, 0, 0, 120));
            ui.Fill(x - 6, y0 - 6, 1, step * Items.Length + 8, new Color32(70, 72, 78, 255));

            // highlight slides from the previous row
            float e = 1f - (1f - cursorAnim) * (1f - cursorAnim);
            int hy = (int)Math.Round(Mathf.Lerp(y0 + prevSelected * step, y0 + selected * step, e));
            MenuDraw.SelectBand(ui, x - 4, hy - 2, w + 4, h, true);
            // a football as the cursor, bobbing slightly
            var ball = MenuDraw.Football();
            int bob = (int)Math.Round(Math.Sin(time * 5.0) * 1.0);
            ui.Sprite(ball, x + w - ball.Width - 6 + bob, hy - 2 + (h - ball.Height) / 2);

            for (int i = 0; i < Items.Length; i++)
            {
                int ty = y0 + i * step - 2 + (h - PixelUI.CapHeight(PixFont.Big) + 1) / 2;
                bool sel = i == selected;
                if (sel) ui.TextShadow(Labels[i], x + 6, ty, UiTheme.Text, UiTheme.Black, PixFont.Big);
                else ui.Text(Labels[i], x + 6, ty, new Color32(150, 153, 160, 255), PixFont.Big);
            }
        }

        void DrawFeatured(PixelUI ui)
        {
            var lg = GameSession.League;
            if (lg == null || lg.Teams.Count == 0) return;
            var team = lg.Teams[featured % lg.Teams.Count];

            // fade/slide in for the first 0.4 s, fade out for the last 0.4 s
            float t = featureTime;
            float vis = t < 0.4f ? t / 0.4f : t > FeatureHold - 0.4f ? Math.Max(0f, (FeatureHold - t) / 0.4f) : 1f;
            int slide = (int)Math.Round((1f - vis) * 12f);

            int cx = 352, cy = 120;
            Color32 prim = Uniforms.Hex(team.PrimaryColor);
            MenuArt.Glow(ui, cx, cy - 6, 104, 74, prim, (int)(46 * vis));
            MenuArt.FloorSpot(ui, cx, 190, 70);

            var helm = TeamArt.HelmetLarge(team, false);
            if (helm != null)
            {
                int scale = helm.Width * 2 <= 150 ? 2 : 1;
                int hw = helm.Width * scale, hh = helm.Height * scale;
                byte alpha = (byte)(vis * 255);
                // gentle float
                int floatY = (int)Math.Round(Math.Sin(time * 1.6) * 2.0);
                ui.Sprite(helm, cx - hw / 2 + slide, 186 - hh + floatY - 4, scale, false, alpha);
            }

            if (vis > 0.05f)
            {
                int pw = 168;
                TeamPlate.Draw(ui, team, cx - pw / 2 + slide, 200, pw, true);
                int ovr = team.TeamOverall();
                int lw = PixelUI.Measure("OVR ", PixFont.Small);
                int nw = PixelUI.Measure(ovr.ToString());
                int sx = cx - (lw + nw) / 2 + slide;
                ui.Text("OVR", sx, 222, UiTheme.TextDim, PixFont.Small);
                Rating.Number(ui, ovr, sx + lw, 220);
            }
        }
    }
}
