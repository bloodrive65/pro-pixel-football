using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    // =====================================================================
    // Shared menu widgets. Sandbox-safe: no native Unity calls in here.
    // Every screen in the game should use these so the whole UI feels the same.
    // =====================================================================

    /// <summary>
    /// Hooks the menus use for things that need the Unity runtime (saving, the save folder,
    /// opening a folder). MenuApp fills them in; in sandbox previews they stay null and are skipped.
    /// </summary>
    public static class MenuServices
    {
        public static Action<string> SaveHook;          // set by MenuApp: GameSession.AutoSave
        public static Func<string> SaveFolderHook;      // set by MenuApp: SaveSystem.Folder
        public static Action OpenSaveFolderHook;        // set by MenuApp: opens the folder in Explorer
        public static Func<string> VersionHook;         // set by MenuApp: Application.version

        /// <summary>Saves the league right away and shows the small "saved" tick.</summary>
        public static void AutoSave(string reason)
        {
            if (SaveHook != null)
            {
                try { SaveHook(reason); SavedTick.Show(reason); }
                catch (Exception) { SavedTick.ShowFailed(); }
            }
            else SavedTick.Show(reason);
        }

        public static string SaveFolder => SaveFolderHook != null ? SaveFolderHook() : "C:/Games/Pro Pixel Football/Saves";
        public static string Version => VersionHook != null ? VersionHook() : "0.1";
    }

    /// <summary>
    /// Small, unobtrusive "saved" tick in the bottom-right corner above the footer.
    /// Call <see cref="Advance"/> from your screen's Tick and <see cref="Draw"/> at the end of Draw.
    /// </summary>
    public static class SavedTick
    {
        const float Duration = 1.6f;
        static float timer;
        static bool failed;

        static string message;
        public static void Show(string reason=null)
        {
            timer = Duration; failed = false;
            message = reason != null && reason.StartsWith("randomized") ? reason + " / saved" : "saved";
        }
        public static void ShowFailed() { timer = Duration * 2f; failed = true; }
        public static void Advance(float dt) { if (timer > 0f) timer = Math.Max(0f, timer - dt); }
        public static bool Visible => timer > 0f;

        public static void Draw(PixelUI ui)
        {
            if (timer <= 0f) return;
            float total = failed ? Duration * 2f : Duration;
            float age = total - timer;
            // Slide in quickly, hold, fade out at the end.
            float a = age < 0.12f ? age / 0.12f : timer < 0.35f ? timer / 0.35f : 1f;
            byte alpha = (byte)Mathf.Clamp(a * 255f, 0f, 255f);
            string label = failed ? "not saved" : message;
            int tw = PixelUI.Measure(label, PixFont.Small);
            int w = tw + 17, h = 11;
            int x = PixelUI.W - w - 6, y = PixelUI.H - 22 - h;
            ui.Blend(x, y, w, h, WithA(UiTheme.Black, (byte)(alpha * 0.8f)));
            Color32 c = failed ? UiTheme.Bad : UiTheme.Good;
            // tick mark (or a cross when the save failed)
            Color32 ca = WithA(c, alpha);
            if (!failed)
            {
                ui.Blend(x + 3, y + 5, 1, 2, ca); ui.Blend(x + 4, y + 6, 1, 2, ca); ui.Blend(x + 5, y + 7, 1, 1, ca);
                ui.Blend(x + 6, y + 5, 1, 2, ca); ui.Blend(x + 7, y + 4, 1, 1, ca); ui.Blend(x + 8, y + 3, 1, 1, ca); ui.Blend(x + 9, y + 2, 1, 1, ca);
            }
            else
            {
                for (int i = 0; i < 6; i++) { ui.Blend(x + 3 + i, y + 2 + i, 1, 1, ca); ui.Blend(x + 8 - i, y + 2 + i, 1, 1, ca); }
            }
            if (alpha > 200) ui.Text(label, x + 13, y + 2, WithA(UiTheme.Text, 255), PixFont.Small);
            else if (alpha > 90) ui.Text(label, x + 13, y + 2, UiTheme.TextDim, PixFont.Small);
        }

        static Color32 WithA(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);
    }

    // ---------------------------------------------------------------------
    // Table / list view
    // ---------------------------------------------------------------------

    /// <summary>One column of a <see cref="TableView"/>.</summary>
    public class TableColumn
    {
        public string Header;
        public int Width;
        public Align Align = Align.Left;
        /// <summary>Text for a row (row index). Leave null if you only use <see cref="Custom"/>.</summary>
        public Func<int, string> Text;
        /// <summary>Optional text color per row (default: white, rows dimmed by <see cref="TableView.RowDim"/>).</summary>
        public Func<int, Color32> Color;
        /// <summary>Optional custom painter: (ui, row, cellX, cellY, selected). Cell height = RowHeight.</summary>
        public Action<PixelUI, int, int, int, bool> Custom;
        /// <summary>Rating column: the value is drawn colored with UiTheme.RatingColor.</summary>
        public Func<int, int> Rating;

        public TableColumn(string header, int width, Align align = Align.Left) { Header = header; Width = width; Align = align; }
    }

    /// <summary>
    /// Scrolling table with a header row, one bright selected row, page jumps and a scroll indicator.
    /// Usage: create once, add columns, set Count, call HandleInput(input) in Tick and Draw(ui) in Draw.
    /// Up/Down move one row, Left/Right jump one page (set PageWithLeftRight = false to keep them for yourself).
    /// </summary>
    public class TableView
    {
        public int X, Y, Width, RowHeight, VisibleRows;
        public readonly List<TableColumn> Columns = new List<TableColumn>();
        public int Count;
        public int Selected;
        public int Top;
        public bool ShowHeader = true;
        public bool PageWithLeftRight = true;
        public bool Wrap = true;
        public bool Focused = true;             // false draws the highlight in a quieter grey
        public PixFont Font = PixFont.Body;
        public Func<int, bool> RowDim;          // optional: dim a row (e.g. injured or backup)
        public Func<int, string> GroupOf;       // optional: rows with a new group value get a thin divider above them

        public const int HeaderHeight = 12;

        public TableView(int x, int y, int width, int rowHeight, int visibleRows)
        {
            X = x; Y = y; Width = width; RowHeight = rowHeight; VisibleRows = visibleRows;
        }

        public TableColumn Add(TableColumn c) { Columns.Add(c); return c; }

        public int Height => (ShowHeader ? HeaderHeight : 0) + RowHeight * VisibleRows;

        /// <summary>Handles Up/Down (and Left/Right page jumps). Returns true if the selection moved.</summary>
        public bool HandleInput(MenuInput input)
        {
            if (Count <= 0) return false;
            int before = Selected;
            if (input.Up) Selected = Selected > 0 ? Selected - 1 : (Wrap ? Count - 1 : 0);
            else if (input.Down) Selected = Selected < Count - 1 ? Selected + 1 : (Wrap ? 0 : Count - 1);
            else if (PageWithLeftRight && input.Left) Selected = Math.Max(0, Selected - VisibleRows);
            else if (PageWithLeftRight && input.Right) Selected = Math.Min(Count - 1, Selected + VisibleRows);
            Clamp();
            return Selected != before;
        }

        public void Clamp()
        {
            if (Count <= 0) { Selected = 0; Top = 0; return; }
            Selected = Math.Max(0, Math.Min(Count - 1, Selected));
            if (Selected < Top) Top = Selected;
            if (Selected >= Top + VisibleRows) Top = Selected - VisibleRows + 1;
            Top = Math.Max(0, Math.Min(Top, Math.Max(0, Count - VisibleRows)));
        }

        public void Draw(PixelUI ui)
        {
            Clamp();
            int y = Y;
            int textOff = Math.Max(0, (RowHeight - PixelUI.CapHeight(Font) + 1) / 2);
            if (ShowHeader)
            {
                int cx = X + 4;
                foreach (var c in Columns)
                {
                    if (!string.IsNullOrEmpty(c.Header))
                        ui.Text(c.Header, AnchorX(cx, c), y + 2, UiTheme.TextDim, PixFont.Small, c.Align);
                    cx += c.Width;
                }
                ui.Fill(X, y + HeaderHeight - 2, Width, 1, UiTheme.Line);
                y += HeaderHeight;
            }

            for (int i = 0; i < VisibleRows; i++)
            {
                int row = Top + i;
                if (row >= Count) break;
                int ry = y + i * RowHeight;
                bool sel = row == Selected;
                if (sel) MenuDraw.SelectBand(ui, X, ry, Width - 4, RowHeight, Focused);
                else if ((row & 1) == 1) ui.Blend(X, ry, Width - 4, RowHeight, new Color32(255, 255, 255, 6));
                if (GroupOf != null && row > Top && GroupOf(row) != GroupOf(row - 1))
                    ui.Fill(X + 2, ry, Width - 8, 1, UiTheme.Line);

                bool dim = RowDim != null && RowDim(row);
                int cx = X + 4;
                foreach (var c in Columns)
                {
                    if (c.Custom != null) c.Custom(ui, row, cx, ry, sel);
                    if (c.Rating != null)
                    {
                        int v = c.Rating(row);
                        ui.TextShadow(v.ToString(), AnchorX(cx, c), ry + textOff, UiTheme.RatingColor(v), UiTheme.Black, Font, c.Align);
                    }
                    else if (c.Text != null)
                    {
                        string s = c.Text(row) ?? "";
                        Color32 col = c.Color != null ? c.Color(row) : (sel ? UiTheme.Text : dim ? UiTheme.TextDim : UiTheme.Text);
                        if (sel) ui.TextShadow(s, AnchorX(cx, c), ry + textOff, col, UiTheme.Black, Font, c.Align);
                        else ui.Text(s, AnchorX(cx, c), ry + textOff, col, Font, c.Align);
                    }
                    cx += c.Width;
                }
            }

            // Scroll indicator on the right edge (only when the list is longer than the view).
            if (Count > VisibleRows)
            {
                int trackH = RowHeight * VisibleRows;
                int sx = X + Width - 2;
                ui.Fill(sx, y, 2, trackH, UiTheme.Panel);
                int thumbH = Math.Max(6, trackH * VisibleRows / Count);
                int thumbY = y + (trackH - thumbH) * Top / Math.Max(1, Count - VisibleRows);
                ui.Fill(sx, thumbY, 2, thumbH, UiTheme.TextDim);
            }
        }

        static int AnchorX(int cellX, TableColumn c)
        {
            switch (c.Align)
            {
                case Align.Center: return cellX + c.Width / 2;
                case Align.Right: return cellX + c.Width - 4;
                default: return cellX;
            }
        }
    }

    // ---------------------------------------------------------------------
    // Yes / No confirm dialog
    // ---------------------------------------------------------------------

    /// <summary>
    /// Yes/No dialog drawn over the current screen. "No" is preselected. Confirm on Yes pops the dialog
    /// and then runs onYes (so onYes may push/replace screens). Back or Confirm on No just closes it.
    /// Usage: Host.Push(new ConfirmDialog("Randomize player?", () => { ... }));
    /// </summary>
    public class ConfirmDialog : UiScreen
    {
        readonly string question;
        readonly string detail;
        readonly Action onYes;
        readonly Action onNo;
        readonly string yesLabel, noLabel;
        public bool YesSelected;                // false = No (default)
        Rect yesArea, noArea;
        public void Click(Vector2 p, MenuInput input)
        {
            if (!yesArea.Contains(p) && !noArea.Contains(p)) return;
            YesSelected = yesArea.Contains(p);
            input.Confirm = true;
        }
        float t;

        public override bool Opaque => false;

        public ConfirmDialog(string question, Action onYes, string detail = null, string yesLabel = "Yes", string noLabel = "No", Action onNo = null)
        {
            this.question = question; this.onYes = onYes; this.detail = detail;
            this.yesLabel = yesLabel; this.noLabel = noLabel; this.onNo = onNo;
        }

        MenuInput lastInput;

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            t += dt;
            SavedTick.Advance(dt);
            if (input.Left || input.Right || input.Up || input.Down) { YesSelected = !YesSelected; return; }
            if (input.Back) { Close(); onNo?.Invoke(); return; }
            if (input.Confirm)
            {
                Close();
                if (YesSelected) onYes?.Invoke(); else onNo?.Invoke();
            }
        }

        void Close() { if (Host != null) Host.Pop(); }

        public override void Draw(PixelUI ui)
        {
            ui.Blend(0, 0, PixelUI.W, PixelUI.H, new Color32(0, 0, 0, 170));
            int w = Math.Max(200, Math.Max(PixelUI.Measure(question, PixFont.Big) + 40, detail != null ? PixelUI.Measure(detail) + 40 : 0));
            int h = detail != null ? 80 : 66;
            int x = (PixelUI.W - w) / 2, y = (PixelUI.H - h) / 2 - 8;
            ui.GradientV(x, y, w, h, UiTheme.PanelHi, UiTheme.Panel);
            ui.Frame(x, y, w, h, UiTheme.Line);
            ui.Frame(x - 1, y - 1, w + 2, h + 2, UiTheme.Black);
            ui.Fill(x, y, w, 2, UiTheme.Text);
            int ty = y + 12;
            ui.TextShadow(question, PixelUI.W / 2, ty, UiTheme.Text, UiTheme.Black, PixFont.Big, Align.Center);
            ty += PixelUI.LineHeight(PixFont.Big) + 4;
            if (detail != null) { ui.Text(detail, PixelUI.W / 2, ty, UiTheme.TextDim, PixFont.Body, Align.Center); ty += PixelUI.LineHeight(PixFont.Body) + 4; }

            int bw = 64, bh = 18, gap = 14;
            int by = y + h - bh - 10;
            int bx0 = PixelUI.W / 2 - bw - gap / 2, bx1 = PixelUI.W / 2 + gap / 2;
            yesArea = new Rect(bx0,by,bw,bh);
            noArea = new Rect(bx1,by,bw,bh);
            DrawButton(ui, bx0, by, bw, bh, yesLabel, YesSelected);
            DrawButton(ui, bx1, by, bw, bh, noLabel, !YesSelected);
            if (lastInput != null) ui.Footer(lastInput, "Back", "cancel", "Confirm", "select");

            SavedTick.Draw(ui);
        }

        void DrawButton(PixelUI ui, int x, int y, int w, int h, string label, bool sel)
        {
            if (sel)
            {
                float pulse = 0.5f + 0.5f * (float)Math.Sin(t * 6.0);
                ui.Fill(x, y, w, h, UiTheme.Text);
                ui.Frame(x - 2, y - 2, w + 4, h + 4, Lerp(UiTheme.TextDim, UiTheme.Text, pulse));
                ui.Text(label, x + w / 2, y + (h - PixelUI.CapHeight() + 1) / 2, UiTheme.Black, PixFont.Body, Align.Center);
            }
            else
            {
                ui.Fill(x, y, w, h, UiTheme.Bg0);
                ui.Frame(x, y, w, h, UiTheme.Line);
                ui.Text(label, x + w / 2, y + (h - PixelUI.CapHeight() + 1) / 2, UiTheme.TextDim, PixFont.Body, Align.Center);
            }
        }

        static Color32 Lerp(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);
    }

    // ---------------------------------------------------------------------
    // Team name plate, rating numbers and bars, small drawing helpers
    // ---------------------------------------------------------------------

    public static class TeamPlate
    {
        public const int Height = 14;

        /// <summary>
        /// Team name plate: team-color bar with a trim border, small helmet on the left, name in white.
        /// (x, y) = top-left. full = "BOSTON HARBORMEN", otherwise "BOS HARBORMEN".
        /// </summary>
        public static void Draw(PixelUI ui, Team team, int x, int y, int w, bool full = false, bool helmetRight = false)
        {
            if (team == null) return;
            Color32 p = Uniforms.Hex(team.PrimaryColor);
            Color32 s = Uniforms.Hex(team.SecondaryColor);
            Color32 dark = Mul(p, 0.62f);
            ui.GradientV(x, y, w, Height, Lift(p, 0.10f), dark);
            ui.Fill(x, y, w, 1, Lift(p, 0.35f));
            ui.Frame(x - 1, y - 1, w + 2, Height + 2, s);
            ui.Frame(x - 2, y - 2, w + 4, Height + 4, UiTheme.Black);

            string name = (full ? team.City + " " + team.Nickname : team.Id + " " + team.Nickname).ToUpperInvariant();
            if (full && PixelUI.Measure(name) > w - 30) name = (team.Id + " " + team.Nickname).ToUpperInvariant();
            Color32 tc = Luma(p) > 170 ? UiTheme.Black : UiTheme.Text;
            Color32 sh = Luma(p) > 170 ? Lift(p, 0.4f) : UiTheme.Black;
            int cx = x + w / 2 + (helmetRight ? -8 : 8);
            ui.TextShadow(name, cx, y + (Height - PixelUI.CapHeight() + 1) / 2, tc, sh, PixFont.Body, Align.Center);

            var helm = TeamArt.HelmetSmall(team, !helmetRight);
            if (helm != null)
            {
                int hx = helmetRight ? x + w - helm.Width + 3 : x - 3;
                ui.Sprite(helm, hx, y + Height / 2 - helm.Height / 2, 1, false);
            }
        }

        public static int Luma(Color32 c) => (c.r * 299 + c.g * 587 + c.b * 114) / 1000;
        public static Color32 Mul(Color32 c, float f) => new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
        public static Color32 Lift(Color32 c, float f) =>
            new Color32((byte)(c.r + (255 - c.r) * f), (byte)(c.g + (255 - c.g) * f), (byte)(c.b + (255 - c.b) * f), c.a);
    }

    public static class Rating
    {
        /// <summary>Rating number in its rating color with a dark shadow. Returns the width.</summary>
        public static int Number(PixelUI ui, int value, int x, int y, Align align = Align.Left, PixFont font = PixFont.Body, int scale = 1)
            => ui.TextShadow(value.ToString(), x, y, UiTheme.RatingColor(value), UiTheme.Black, font, align, scale);

        /// <summary>Horizontal bar (0..99) filled in the rating color over a dark track. (x, y) = top-left.</summary>
        public static void Bar(PixelUI ui, int value, int x, int y, int w, int h = 4)
        {
            value = Math.Max(0, Math.Min(99, value));
            ui.Fill(x, y, w, h, UiTheme.Bg0);
            int fw = Math.Max(1, w * value / 99);
            Color32 c = UiTheme.RatingColor(value);
            ui.Fill(x, y, fw, h, c);
            ui.Fill(x, y, fw, 1, TeamPlate.Lift(c, 0.35f));
            // quarter ticks, like a broadcast graphic
            for (int i = 1; i < 4; i++) ui.Fill(x + w * i / 4, y, 1, h, new Color32(0, 0, 0, 255));
        }

        /// <summary>Segmented bar (like the reference matchup screen): 'segments' blocks, lit by value.</summary>
        public static void Segments(PixelUI ui, int value, int x, int y, int segments, int segW, int segH, int gap = 2, bool rightToLeft = false)
        {
            Color32 c = UiTheme.RatingColor(value);
            Color32 off = TeamPlate.Mul(c, 0.32f);
            float lit = Math.Max(0, Math.Min(99, value - 40)) / 59f * segments; // 40 = empty, 99 = full
            for (int i = 0; i < segments; i++)
            {
                int k = rightToLeft ? segments - 1 - i : i;
                int sx = x + k * (segW + gap);
                ui.Fill(sx, y, segW, segH, i < Math.Round(lit) ? c : off);
            }
        }
    }

    /// <summary>Little shared drawing helpers (selection band, arrows, football icon, section headers).</summary>
    public static class MenuDraw
    {
        /// <summary>The one selection highlight used everywhere: a bright spotlight band with a white edge.</summary>
        public static void SelectBand(PixelUI ui, int x, int y, int w, int h, bool focused = true)
        {
            if (focused)
            {
                ui.GradientV(x, y, w, h, new Color32(118, 122, 128, 255), new Color32(70, 73, 78, 255));
                ui.Fill(x, y, w, 1, new Color32(170, 174, 180, 255));
                ui.Fill(x, y + h - 1, w, 1, new Color32(30, 31, 34, 255));
                ui.Fill(x, y, 2, h, UiTheme.Text);
            }
            else
            {
                ui.Fill(x, y, w, h, new Color32(48, 50, 54, 255));
                ui.Fill(x, y, 2, h, UiTheme.TextDim);
            }
        }

        public static void ArrowUp(PixelUI ui, int x, int y, Color32 c)
        {
            ui.Fill(x + 1, y, 2, 1, c); ui.Fill(x, y + 1, 4, 1, c);
        }

        public static void ArrowDown(PixelUI ui, int x, int y, Color32 c)
        {
            ui.Fill(x, y, 4, 1, c); ui.Fill(x + 1, y + 1, 2, 1, c);
        }

        /// <summary>Left/right chevrons used for "L1/R1 changes team" plates. size ≈ 4x7.</summary>
        public static void ArrowLeft(PixelUI ui, int x, int y, Color32 c)
        {
            for (int i = 0; i < 4; i++) ui.Fill(x + i, y + 3 - i, 1, 1 + i * 2, c);
        }

        public static void ArrowRight(PixelUI ui, int x, int y, Color32 c)
        {
            for (int i = 0; i < 4; i++) ui.Fill(x + 3 - i, y + 3 - i, 1, 1 + i * 2, c);
        }

        /// <summary>Small section label with a thin rule after it: "RATINGS ———".</summary>
        public static void Section(PixelUI ui, string label, int x, int y, int w)
        {
            int tw = ui.Text(label, x, y, UiTheme.TextDim, PixFont.Small);
            int ly = y + PixelUI.LineHeight(PixFont.Small) / 2;
            if (w - tw - 4 > 0) ui.Fill(x + tw + 4, ly, w - tw - 4, 1, UiTheme.Line);
        }

        static PixelCanvas football;

        /// <summary>A brown pixel football with white laces (13x8), cached. Do not modify.</summary>
        public static PixelCanvas Football()
        {
            if (football != null) return football;
            var c = new PixelCanvas(13, 8, new Color32(0, 0, 0, 0));
            Color32 o = new Color32(20, 12, 8, 255), b = new Color32(140, 74, 38, 255), hi = new Color32(184, 106, 60, 255), w = new Color32(245, 245, 240, 255);
            string[] rows =
            {
                // top row first
                "...ooooooo...",
                ".oobbhhhbboo.",
                "obbwbwbwbwbbo",
                "obwwwwwwwwwbo",
                "obbwbwbwbwbbo",
                "oobbbbbbbbboo",
                ".oobbbbbbboo.",
                "...ooooooo...",
            };
            for (int r = 0; r < rows.Length; r++)
                for (int x = 0; x < 13; x++)
                {
                    char ch = rows[r][x];
                    Color32 col = ch == 'o' ? o : ch == 'b' ? b : ch == 'h' ? hi : ch == 'w' ? w : new Color32(0, 0, 0, 0);
                    c.Set(x, c.Height - 1 - r, col);
                }
            football = c;
            return c;
        }
    }
}
