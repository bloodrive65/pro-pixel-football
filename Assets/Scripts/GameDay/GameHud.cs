using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Everything the HUD shows. Filled in by GameDayDirector every frame (plain data: sandbox-safe).</summary>
    public class GameHudState
    {
        public bool Practice;                 // practice mode: no teams, no score, no clock
        public Team Home, Away;
        public int HomeScore, AwayScore;
        public int Quarter = 1;               // 1..4, 5 = overtime
        public float Clock = 15f * 60f;       // seconds left in the quarter
        public bool Final;
        public bool HomeHasBall;
        public int Down = 1, ToGo = 10;
        public float LineOfScrimmage = 35f;   // yards from the bottom end line (offense attacks up)
        public float FirstDownLine = 45f;
        public bool CanSnap;                  // pre-snap: Confirm snaps the ball
        public int PlayClock = -1;            // seconds on the play clock, -1 = hidden

        public Team Offense => HomeHasBall ? Home : Away;
        public Team Defense => HomeHasBall ? Away : Home;

        public static string Ordinal(int n) => n == 1 ? "1st" : n == 2 ? "2nd" : n == 3 ? "3rd" : n + "th";

        public string QuarterText => Final ? "FINAL" : Quarter > 4 ? "OT" : Ordinal(Quarter);

        public string ClockText
        {
            get
            {
                int s = Mathf.Max(0, Mathf.CeilToInt(Clock));
                return (s / 60) + ":" + (s % 60).ToString("00");
            }
        }

        public string DownText
        {
            get
            {
                bool goal = FirstDownLine >= 110f;
                return Ordinal(Down) + " & " + (goal ? "Goal" : ToGo < 1 ? "Inches" : ToGo.ToString());
            }
        }

        /// <summary>Ball spot like a broadcast: "BAL 35" (on Baltimore's 35), "50" at midfield.</summary>
        public string SpotText
        {
            get
            {
                int yard = Mathf.RoundToInt(LineOfScrimmage - 10f);
                if (yard == 50) return "50";
                if (Practice) return (yard < 50 ? "OWN " + yard : "OPP " + (100 - yard));
                return yard < 50 ? Abbr(Offense) + " " + yard : Abbr(Defense) + " " + (100 - yard);
            }
        }

        public static string Abbr(Team t) => t == null ? "---" : t.Id;
    }

    /// <summary>
    /// In-game overlay: scorebug along the bottom (like the reference broadcast bar), FIRST DOWN / TOUCHDOWN
    /// banners, the snap prompt, and the pause menu (Start / Options, or Esc). Sandbox-safe: talks to the game
    /// only through <see cref="State"/> and the callbacks.
    /// </summary>
    public class GameHud : UiScreen
    {
        public readonly GameHudState State;
        public Action Snap;                       // Confirm while CanSnap
        public Action<bool> SetPaused;            // pause menu open / closed
        public Action<bool> SetFreeCamera;        // free camera on / off
        public Action QuitToMenu;                 // confirmed quit

        string banner;
        float bannerTime = -1f;
        bool bannerBig;
        float time;

        public const float BannerSeconds = 2.0f;
        public const int BarH = 20;

        public override bool Opaque => false;

        public GameHud(GameHudState state) { State = state; }

        /// <summary>Show "FIRST DOWN", "TOUCHDOWN", "FINAL"... across the middle of the screen.</summary>
        public void ShowBanner(string text, bool big = true)
        {
            banner = text;
            bannerTime = 0f;
            bannerBig = big;
        }

        public bool BannerActive => bannerTime >= 0f && bannerTime < BannerSeconds;

        public override void Tick(MenuInput input, float dt)
        {
            time += dt;
            TickTicker(dt);
            if (bannerTime >= 0f) { bannerTime += dt; if (bannerTime >= BannerSeconds) bannerTime = -1f; }
            if (input == null) return;
            if (input.Start || input.Back)
            {
                SetPaused?.Invoke(true);
                Host?.Push(new GamePauseMenu(this));
                return;
            }
            if (input.Confirm && State.CanSnap) Snap?.Invoke();
        }

        public override void Draw(PixelUI ui)
        {
            DrawBanner(ui);
            DrawScorebug(ui);
        }

        // ---------------- scorebug + ticker ----------------

        string tickerLabel, tickerText;
        float tickerTime = -1f, tickerSeconds;
        public const int TickerH = 11;
        public bool TickerActive => tickerTime >= 0f;

        /// <summary>Show a one-line stat ticker under the scorebug ("RUSHING", "A. Cole 7 CAR 42 YDS") for a few seconds.</summary>
        public void ShowTicker(string label, string text, float seconds = 7f)
        {
            tickerLabel = label; tickerText = text; tickerSeconds = Mathf.Max(1f, seconds);
            if (tickerTime < 0f) tickerTime = 0f;
            else tickerTime = Mathf.Min(tickerTime, 0.2f);   // already open: just swap the text
        }

        float TickerOpen()
        {
            if (tickerTime < 0f) return 0f;
            float t = tickerTime;
            return Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((tickerSeconds - t) / 0.2f);
        }

        void TickTicker(float dt)
        {
            if (tickerTime < 0f) return;
            tickerTime += dt;
            if (tickerTime >= tickerSeconds) tickerTime = -1f;
        }

        /// <summary>Total height of the bottom bar right now (scorebug row plus the ticker while it shows).</summary>
        public int BottomHeight => BarH + Mathf.RoundToInt(TickerH * TickerOpen());

        void DrawScorebug(PixelUI ui)
        {
            var s = State;
            int tick = Mathf.RoundToInt(TickerH * TickerOpen());
            int y = PixelUI.H - BarH - tick;
            ui.Blend(0, y, PixelUI.W, BarH + tick, new Color32(8, 9, 14, 230));
            ui.Fill(0, y, PixelUI.W, 1, UiTheme.Line);
            int by = y + 2, bh = BarH - 4;

            int x = 6;
            if (!s.Practice)
            {
                x = TeamBlock(ui, s.Away, s.AwayScore, !s.HomeHasBall, false, x, by, bh) + 4;
                x = TeamBlock(ui, s.Home, s.HomeScore, s.HomeHasBall, true, x, by, bh) + 8;
                x = Box(ui, x, by, 76, bh, s.QuarterText + " " + s.ClockText, s.Final ? UiTheme.Accent : UiTheme.Text) + 4;
            }
            else
            {
                x = Box(ui, x, by, 70, bh, "PRACTICE", UiTheme.Accent) + 4;
            }
            if (!s.Final)
            {
                x = Box(ui, x, by, 68, bh, s.DownText, UiTheme.Text) + 4;
                x = Box(ui, x, by, 56, bh, s.SpotText, UiTheme.Text) + 4;
                if (s.PlayClock >= 0 && !s.Practice)
                    x = Box(ui, x, by, 26, bh, ":" + Mathf.Clamp(s.PlayClock, 0, 99).ToString("00"),
                        s.PlayClock <= 5 ? UiTheme.Accent : UiTheme.Text) + 4;
            }

            if (s.CanSnap && !BannerActive && Host?.Top == this)
            {
                var input = Host != null ? Host.Input : null;
                int w = PixelUI.MeasurePrompt(input, "Confirm", "Snap");
                if (PixelUI.W - 6 - w >= x + 2)
                    ui.Prompt(PixelUI.W - 6 - w, by + 1, input, "Confirm", "Snap", UiTheme.Text);
            }

            if (tick >= TickerH - 1 && !string.IsNullOrEmpty(tickerText))
            {
                int ty = PixelUI.H - TickerH + (TickerH - PixelUI.CapHeight(PixFont.Body)) / 2;
                ui.Fill(0, PixelUI.H - TickerH, PixelUI.W, 1, new Color32(30, 32, 40, 255));
                int lx = 6;
                if (!string.IsNullOrEmpty(tickerLabel))
                {
                    ui.Text(tickerLabel, lx, ty, UiTheme.Accent, PixFont.Body);
                    lx += PixelUI.Measure(tickerLabel, PixFont.Body) + 10;
                }
                ui.Text(PixelUI.Fit(tickerText, PixelUI.W - 6 - lx, PixFont.Body), lx, ty, UiTheme.Text, PixFont.Body);
            }
        }

        /// <summary>Team box: helmet inside on the left (2 px clear all round), abbreviation, possession ball, score.</summary>
        static int TeamBlock(PixelUI ui, Team t, int score, bool hasBall, bool home, int x, int y, int h)
        {
            const int w = 76;
            ui.Fill(x, y, w, h, UiTheme.Line);
            ui.Fill(x + 1, y + 1, w - 2, h - 2, UiTheme.Bg0);
            int ix = x + 1 + 2;   // inside the 1 px frame, plus 2 px clear
            var helmet = t != null ? TeamArt.HelmetSmall(t, !home) : null;
            if (helmet != null)
            {
                int hy = y + (h - helmet.Height) / 2;
                ui.Sprite(helmet, ix, hy);
                ix += helmet.Width + 3;
            }
            else ix += 19;
            if (t != null) ui.Fill(x + 1, y + h - 2, w - 2, 1, Uniforms.Hex(t.PrimaryColor));   // team colour underline
            int ty = y + (h - PixelUI.CapHeight(PixFont.Body)) / 2;
            ui.Text(GameHudState.Abbr(t), ix, ty, UiTheme.Text, PixFont.Body);
            int scoreRight = x + w - 5;
            ui.Text(score.ToString(), scoreRight, ty, UiTheme.Text, PixFont.Body, Align.Right);
            if (hasBall)
            {
                int scoreW = PixelUI.Measure(score.ToString(), PixFont.Body);
                DrawBall(ui, scoreRight - scoreW - 10, y + h / 2 - 2);
            }
            return x + w;
        }

        static int Box(PixelUI ui, int x, int y, int w, int h, string text, Color32 c)
        {
            ui.Fill(x, y, w, h, UiTheme.Line);
            ui.Fill(x + 1, y + 1, w - 2, h - 2, UiTheme.Bg0);
            var font = PixelUI.Measure(text, PixFont.Body) <= w-4 ? PixFont.Body : PixFont.Small;
            ui.Text(text, x + w / 2, y + (h - PixelUI.CapHeight(font)) / 2, c, font, Align.Center);
            return x + w;
        }

        /// <summary>Tiny football (possession marker), 7x4.</summary>
        static void DrawBall(PixelUI ui, int x, int y)
        {
            var brown = new Color32(150, 84, 40, 255);
            var dark = new Color32(92, 48, 22, 255);
            ui.Fill(x + 1, y, 5, 4, brown);
            ui.Fill(x, y + 1, 7, 2, brown);
            ui.Fill(x + 1, y + 3, 5, 1, dark);
            ui.Fill(x + 2, y + 1, 3, 1, UiTheme.Text);           // laces
        }

        // ---------------- banners ----------------

        PixelCanvas bannerArt;
        string bannerArtText;

        void DrawBanner(PixelUI ui)
        {
            if (!BannerActive || string.IsNullOrEmpty(banner)) return;
            float t = bannerTime;
            float open = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((BannerSeconds - t) / 0.18f);
            int bandH = bannerBig ? 64 : 34;
            int cy = 120;
            int h = Mathf.RoundToInt(bandH * open);
            if (h < 2) return;
            int top = cy - h / 2;
            ui.Blend(0, top, PixelUI.W, h, new Color32(10, 11, 14, 190));
            ui.Blend(0, top, PixelUI.W, 2, new Color32(238, 239, 234, 170));
            ui.Blend(0, top + h - 2, PixelUI.W, 2, new Color32(238, 239, 234, 170));
            if (open < 0.95f) return;

            if (bannerArt == null || bannerArtText != banner) { bannerArt = BannerText(banner, bannerBig ? 3 : 2); bannerArtText = banner; }
            // slides in quickly from the right, holds, slides out to the left
            float slideIn = 1f - Mathf.Clamp01((t - 0.12f) / 0.18f);
            float slideOut = Mathf.Clamp01((t - (BannerSeconds - 0.3f)) / 0.15f);
            int dx = Mathf.RoundToInt(slideIn * slideIn * 260f - slideOut * slideOut * 260f);
            ui.Sprite(bannerArt, 240 - bannerArt.Width / 2 + dx, cy - bannerArt.Height / 2);
        }

        /// <summary>Big gold lettering with a yellow-to-orange fill and a hard black drop shadow, like the reference.</summary>
        static PixelCanvas BannerText(string text, int scale)
        {
            int w = PixelUI.Measure(text, PixFont.Title, scale);
            int capH = PixelUI.CapHeight(PixFont.Title, scale);
            int sh = scale + 1;
            var letters = new PixelCanvas(w + 2, capH + 2, new Color32(0, 0, 0, 0));
            PixelText.Draw(letters, text, 0, 0, UiTheme.Text, PixFont.Title, Align.Left, scale);
            var c = new PixelCanvas(w + 2 + sh, capH + 2 + sh, new Color32(0, 0, 0, 0));
            var top = new Color32(252, 222, 92, 255);
            var bottom = new Color32(236, 150, 40, 255);
            // shadow
            for (int y = 0; y < letters.Height; y++)
                for (int x = 0; x < letters.Width; x++)
                    if (letters.Get(x, y).a != 0) c.Set(x + sh, y, UiTheme.Black);
            // fill: rows from the top of the letters (canvas y is up)
            for (int y = 0; y < letters.Height; y++)
                for (int x = 0; x < letters.Width; x++)
                {
                    if (letters.Get(x, y).a == 0) continue;
                    float k = 1f - (y - 2f) / Mathf.Max(1f, letters.Height - 3f);   // 0 at the top row, 1 at the bottom
                    var col = k < 0.45f ? top : k < 0.6f ? PixelUI.Mix(top, bottom, 0.5f) : bottom;
                    if (y == letters.Height - 3) col = new Color32(255, 246, 190, 255);   // bright top edge
                    c.Set(x, y + sh, col);
                }
            return c;
        }
    }

    /// <summary>Pause menu: Resume, Free camera, Quit to main menu (asks Yes / No, No preselected).</summary>
    public class GamePauseMenu : UiScreen
    {
        readonly GameHud hud;
        int selected;
        bool confirmQuit;
        int quitChoice = 1;   // 0 = Yes, 1 = No (preselected)
        static readonly string[] Items = { "Resume", "Free camera", "Quit to main menu" };

        public override bool Opaque => false;

        public GamePauseMenu(GameHud hud) { this.hud = hud; }

        void Resume()
        {
            Host?.Pop();
            hud.SetPaused?.Invoke(false);
        }

        public override void Tick(MenuInput input, float dt)
        {
            if (input == null) return;
            if (confirmQuit)
            {
                if (input.Left || input.Right || input.Up || input.Down) quitChoice = 1 - quitChoice;
                if (input.Back) { confirmQuit = false; return; }
                if (input.Confirm)
                {
                    if (quitChoice == 0) hud.QuitToMenu?.Invoke();
                    else confirmQuit = false;
                }
                return;
            }
            if (input.Start || input.Back) { Resume(); return; }
            if (input.Up) selected = (selected + Items.Length - 1) % Items.Length;
            if (input.Down) selected = (selected + 1) % Items.Length;
            if (input.Confirm)
            {
                switch (selected)
                {
                    case 0: Resume(); break;
                    case 1:
                        hud.SetFreeCamera?.Invoke(true);
                        Host?.Replace(new FreeCameraScreen(hud));
                        break;
                    case 2: confirmQuit = true; quitChoice = 1; break;
                }
            }
        }

        public override void Draw(PixelUI ui)
        {
            ui.Blend(0, 0, PixelUI.W, PixelUI.H - GameHud.BarH, new Color32(0, 0, 0, 140));
            int w = 180, h = 98, x = (PixelUI.W - w) / 2, y = 62;
            ui.Blend(x + 3, y + 3, w, h, UiTheme.Shadow);
            ui.Panel(x, y, w, h, UiTheme.Panel, UiTheme.Line);
            ui.GradientV(x + 1, y + 1, w - 2, 20, UiTheme.PanelHi, UiTheme.Panel);
            ui.Text("PAUSED", x + w / 2, y + 6, UiTheme.Text, PixFont.Big, Align.Center);
            ui.Fill(x + 1, y + 21, w - 2, 1, UiTheme.Line);
            for (int i = 0; i < Items.Length; i++)
            {
                int ry = y + 28 + i * 20;
                bool on = i == selected && !confirmQuit;
                ui.Fill(x + 10, ry, w - 20, 16, on ? UiTheme.PanelHi : UiTheme.Bg1);
                if (on) { ui.Fill(x + 10, ry, 3, 16, UiTheme.Accent); ui.Frame(x + 10, ry, w - 20, 16, UiTheme.Text); }
                ui.Text(Items[i], x + w / 2, ry + 4, on ? UiTheme.Text : UiTheme.TextDim, PixFont.Body, Align.Center);
            }
            var input = Host != null ? Host.Input : null;
            if (confirmQuit) DrawQuitBox(ui, input);
            else ui.Footer(input, "Back", "Resume", "Confirm", "Select");
        }

        void DrawQuitBox(PixelUI ui, MenuInput input)
        {
            int w = 200, h = 62, x = (PixelUI.W - w) / 2, y = 84;
            ui.Blend(0, 0, PixelUI.W, PixelUI.H, new Color32(0, 0, 0, 90));
            ui.Blend(x + 3, y + 3, w, h, UiTheme.Shadow);
            ui.Panel(x, y, w, h, UiTheme.Panel, UiTheme.Text);
            ui.Text("Quit to main menu?", x + w / 2, y + 9, UiTheme.Text, PixFont.Big, Align.Center);
            ui.Text("This game will not be saved.", x + w / 2, y + 23, UiTheme.TextDim, PixFont.Small, Align.Center);
            string[] opts = { "Yes", "No" };
            for (int i = 0; i < 2; i++)
            {
                int bw = 60, bx = x + w / 2 - bw - 6 + i * (bw + 12), by = y + 38;
                bool on = i == quitChoice;
                ui.Fill(bx, by, bw, 16, on ? (i == 0 ? UiTheme.Bad : UiTheme.Accent) : UiTheme.Bg1);
                if (!on) ui.Frame(bx, by, bw, 16, UiTheme.Line);
                ui.Text(opts[i], bx + bw / 2, by + 4, on ? UiTheme.Bg0 : UiTheme.TextDim, PixFont.Body, Align.Center);
            }
            ui.Footer(input, "Back", "No", "Confirm", "Select");
        }
    }

    /// <summary>Free camera from the pause menu: the camera reads the stick itself; this screen only shows prompts and leaves.</summary>
    public class FreeCameraScreen : UiScreen
    {
        readonly GameHud hud;
        public override bool Opaque => false;
        public FreeCameraScreen(GameHud hud) { this.hud = hud; }

        public override void Tick(MenuInput input, float dt)
        {
            if (input == null) return;
            if (input.Back || input.Start || input.Confirm)
            {
                hud.SetFreeCamera?.Invoke(false);
                Host?.Replace(new GamePauseMenu(hud));
            }
        }

        public override void Draw(PixelUI ui)
        {
            var input = Host != null ? Host.Input : null;
            ui.TextShadow("FREE CAMERA", PixelUI.W / 2, 8, UiTheme.Accent, UiTheme.Black, PixFont.Big, Align.Center);
            ui.Footer(input, "Stick", "Move", "PagePrev", "", "PageNext", "Zoom", "Back", "Done");
        }
    }
}
