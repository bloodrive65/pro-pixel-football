using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Settings: the only place technical things live (controls, save folder, display, league reset).
    /// Sandbox-safe: runtime actions go through MenuServices hooks.
    /// </summary>
    public class SettingsScreen : UiScreen
    {
        enum Row { Controls, Fullscreen, Volume, SaveFolder, ShuffleLeague, NewLeague }
        static readonly Row[] Rows = { Row.Controls, Row.Fullscreen, Row.Volume, Row.SaveFolder, Row.ShuffleLeague, Row.NewLeague };

        /// <summary>Fullscreen get/set hooks (set by MenuApp).</summary>
        public static Func<bool> FullscreenGet;
        public static Action<bool> FullscreenSet;

        int selected;
        float time;
        public int Selected { get => selected; set => selected = Math.Max(0, Math.Min(Rows.Length - 1, value)); }

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            SavedTick.Advance(dt);
            if (input.Up) { selected = (selected + Rows.Length - 1) % Rows.Length; return; }
            if (input.Down) { selected = (selected + 1) % Rows.Length; return; }
            if (input.Back) { Host?.Pop(); return; }
            var row = Rows[selected];
            if (row == Row.Volume && (input.Left || input.Right || input.Confirm))
            {
                StadiumSound.SetLevel(input.Confirm ? (StadiumSound.Level==0 ? 70 : 0) :
                    StadiumSound.Level+(input.Right ? 10 : -10));
                return;
            }
            if (row == Row.Fullscreen && (input.Left || input.Right || input.Confirm))
            {
                FullscreenSet?.Invoke(!Fullscreen);
                fullscreenShown = !Fullscreen;
                return;
            }
            if (!input.Confirm) return;
            switch (row)
            {
                case Row.Controls: Host?.Push(new ControlsScreen()); break;
                case Row.SaveFolder: MenuServices.OpenSaveFolderHook?.Invoke(); break;
                case Row.ShuffleLeague:
                    Host?.Push(new ConfirmDialog("Randomize league?", () =>
                    {
                        if (GameSession.League == null) return;
                        LeagueGenerator.RandomizeWholeLeague(GameSession.League, new System.Random());
                        TeamArt.Forget();
                        MenuServices.AutoSave("randomized league");
                    }, "Every player, coach and mascot"));
                    break;
                case Row.NewLeague:
                    Host?.Push(new ConfirmDialog("Start new league?", () =>
                    {
                        MenuApp.NewLeague();
                        TeamArt.Forget();
                        SavedTick.Show();
                    }, "The old one is kept as a backup"));
                    break;
            }
        }

        bool? fullscreenShown;
        bool Fullscreen => fullscreenShown ?? (FullscreenGet != null && FullscreenGet());

        static string Label(Row r)
        {
            switch (r)
            {
                case Row.Controls: return "CONTROLS";
                case Row.Volume: return "VOLUME";
                case Row.Fullscreen: return "FULLSCREEN";
                case Row.SaveFolder: return "SAVE FOLDER";
                case Row.ShuffleLeague: return "RANDOMIZE LEAGUE";
                default: return "NEW LEAGUE";
            }
        }

        public override void Draw(PixelUI ui)
        {
            MenuArt.InnerBackdrop(ui);
            UiTheme.TitleBar(ui, "SETTINGS");

            int x = 100, w = 280, y0 = 50, step = 24, h = 20;
            ui.Blend(x - 8, y0 - 8, w + 16, step * Rows.Length + 12, new Color32(0, 0, 0, 120));
            ui.Frame(x - 8, y0 - 8, w + 16, step * Rows.Length + 12, UiTheme.Line);
            for (int i = 0; i < Rows.Length; i++)
            {
                int y = y0 + i * step;
                bool sel = i == selected;
                if (sel) MenuDraw.SelectBand(ui, x - 4, y - 2, w + 8, h, true);
                int ty = y - 2 + (h - PixelUI.CapHeight(PixFont.Body) + 1) / 2;
                Color32 c = sel ? UiTheme.Text : new Color32(160, 163, 170, 255);
                if (sel) ui.TextShadow(Label(Rows[i]), x + 6, ty, c, UiTheme.Black);
                else ui.Text(Label(Rows[i]), x + 6, ty, c);
                DrawValue(ui, Rows[i], x + w - 4, ty, sel);
            }

            // details for the selected row, under the list
            int dy = y0 + step * Rows.Length + 14;
            if (Rows[selected] == Row.SaveFolder)
            {
                string path = MenuServices.SaveFolder;
                ui.Panel(40, dy, PixelUI.W - 80, 22, UiTheme.Bg0, UiTheme.Line);
                ui.Text(Fit(path, PixelUI.W - 96, PixFont.Small), PixelUI.W / 2, dy + 8, UiTheme.TextDim, PixFont.Small, Align.Center);
            }

            ui.Text("v" + MenuServices.Version, PixelUI.W - 8, PixelUI.H - 34, UiTheme.TextDim, PixFont.Small, Align.Right);

            var input = Host != null ? Host.Input : (lastInput ?? Fallback);
            string confirmLabel = Rows[selected] == Row.SaveFolder ? "open" : Rows[selected] == Row.Fullscreen ? "toggle" : "select";
            ui.Footer(input, "Back", "back", "Confirm", confirmLabel);
            SavedTick.Draw(ui);
        }

        void DrawValue(PixelUI ui, Row r, int rightX, int ty, bool sel)
        {
            switch (r)
            {
                case Row.Volume:
                    ui.Text("< " + StadiumSound.Level + "% >",rightX-7,ty,UiTheme.Text,PixFont.Body,Align.Right);
                    break;
                case Row.Fullscreen:
                {
                    string v = Fullscreen ? "ON" : "OFF";
                    Color32 c = Fullscreen ? UiTheme.Good : UiTheme.TextDim;
                    int vw = PixelUI.Measure(v);
                    if (sel)
                    {
                        MenuDraw.ArrowLeft(ui, rightX - vw - 12, ty + 1, UiTheme.Text);
                        MenuDraw.ArrowRight(ui, rightX - 3, ty + 1, UiTheme.Text);
                        ui.Text(v, rightX - 7, ty, c, PixFont.Body, Align.Right);
                    }
                    else ui.Text(v, rightX - 7, ty, c, PixFont.Body, Align.Right);
                    break;
                }
                case Row.Controls:
                case Row.SaveFolder:
                    MenuDraw.ArrowRight(ui, rightX - 3, ty + 1, sel ? UiTheme.Text : UiTheme.TextDim);
                    break;
            }
        }

        /// <summary>Shortens a path from the left with "..." so it fits.</summary>
        static string Fit(string s, int maxW, PixFont font)
        {
            if (s == null) return "";
            if (PixelUI.Measure(s, font) <= maxW) return s;
            while (s.Length > 4 && PixelUI.Measure("..." + s, font) > maxW) s = s.Substring(1);
            return "..." + s;
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput Fallback => fallback ?? (fallback = new MenuInput());
    }

    /// <summary>Controls reference for every device. Read-only.</summary>
    public class ControlsScreen : UiScreen
    {
        // action, keyboard, PlayStation, Xbox, Switch
        static readonly string[][] MenuRows =
        {
            new[] { "MOVE", "ARROWS", "D-PAD", "D-PAD", "D-PAD" },
            new[] { "SELECT", "ENTER", "CROSS", "A", "B" },
            new[] { "BACK", "ESC", "CIRCLE", "B", "A" },
            new[] { "RANDOMIZE", "R", "SQUARE", "X", "Y" },
            new[] { "STAFF", "T", "TRIANGLE", "Y", "X" },
            new[] { "TEAM", "Q / E", "L1 / R1", "LB / RB", "L / R" },
        };
        static readonly string[][] FieldRows =
        {
            new[] { "CAMERA", "WASD", "L STICK", "L STICK", "L STICK" },
            new[] { "ZOOM", "Q / E", "L1 / R1", "LB / RB", "L / R" },
            new[] { "SNAP", "SPACE", "CROSS", "A", "B" },
            new[] { "PAUSE", "P / ESC", "OPTIONS", "MENU", "+" },
            new[] { "MAIN MENU", "BACKSPACE", "CIRCLE", "B", "A" },
        };
        static readonly string[] Heads = { "", "KEYBOARD", "PLAYSTATION", "XBOX", "SWITCH" };
        static readonly int[] ColX = { 28, 128, 226, 316, 394 };
        float time;

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            SavedTick.Advance(dt);
            if (input.Back || input.Confirm) Host?.Pop();
        }

        public override void Draw(PixelUI ui)
        {
            MenuArt.InnerBackdrop(ui);
            UiTheme.TitleBar(ui, "CONTROLS");
            var input = Host != null ? Host.Input : (lastInput ?? Fallback);
            int active = 1 + (int)input.Device;   // highlight the column of the device in use

            int y = 32;
            ui.Blend(20, y - 4, 440, 210, new Color32(0, 0, 0, 120));
            ui.Fill(ColX[active] - 6, y - 4, 86, 210, new Color32(255, 255, 255, 14));
            for (int c = 1; c < Heads.Length; c++)
                ui.Text(Heads[c], ColX[c], y, c == active ? UiTheme.Text : UiTheme.TextDim, PixFont.Small);
            y += 12;
            y = Block(ui, "MENUS", MenuRows, y, active);
            y += 6;
            Block(ui, "ON THE FIELD", FieldRows, y, active);

            ui.Footer(input, "Back", "back");
            SavedTick.Draw(ui);
        }

        static int Block(PixelUI ui, string title, string[][] rows, int y, int active)
        {
            MenuDraw.Section(ui, title, 30, y, 420);
            y += 11;
            foreach (var r in rows)
            {
                ui.Text(r[0], ColX[0], y, UiTheme.Text, PixFont.Body);
                for (int c = 1; c < r.Length; c++)
                    ui.Text(r[c], ColX[c], y, c == active ? UiTheme.Text : UiTheme.TextDim, PixFont.Body);
                y += 13;
            }
            return y;
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput Fallback => fallback ?? (fallback = new MenuInput());
    }
}
