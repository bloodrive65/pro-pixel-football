using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProPixelFootball
{
    /// <summary>
    /// Main menu and league screens, built in code. UI rules (see docs/GAME_PLAN.md):
    ///  1. Instant response: every action fires on the button press, in the same frame.
    ///  2. Always clear what is selected: one bright highlight bar, nothing else looks like it.
    ///  3. Anything that changes or replaces data asks first (Yes / No, No is pre-selected).
    ///  4. Changes auto-save right away and the header says so ("Saved 12:31 AM").
    /// </summary>
    public class MenuApp : MonoBehaviour
    {
        // ---- Look ----
        public static readonly Color Bg = Hex("#0E1A11");
        public static readonly Color Panel = Hex("#16261A");
        public static readonly Color Bar = Hex("#0A120C");
        public static readonly Color Highlight = Hex("#F2C230");
        public static readonly Color TextMain = Hex("#F1F3EA");
        public static readonly Color TextDim = Hex("#7F8C80");
        public static readonly Color TextOnHighlight = Hex("#111511");
        public static readonly Color Good = Hex("#6BD36B");

        const int VisibleRows = 15;
        const float RowH = 46f, ListX = 60f, ListY = -190f, ListW = 1140f;

        Font font;
        RectTransform root;
        Text titleText, subtitleText, saveText, footerText, detailText, toastText;
        Text[] headerTexts;
        Image highlight, detailSwatchA, detailSwatchB, toastBg;
        GameObject dialog;
        Text dialogText, dialogYes, dialogNo;
        Image dialogYesBg, dialogNoBg;
        readonly List<Text[]> rowTexts = new List<Text[]>();
        readonly MenuInput input = new MenuInput();
        readonly Stack<MenuScreen> stack = new Stack<MenuScreen>();

        float toastTimer;
        bool dialogOpen, dialogYesSelected;
        Action dialogOnYes;

        MenuScreen Top => stack.Peek();

        void Start()
        {
            font = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildLayout();
            SaveSystem.Saved += OnSaved;
            Push(new TitleScreen());
        }

        void OnDestroy() => SaveSystem.Saved -= OnSaved;

        void OnSaved(string reason) => Toast("Saved");

        // ---------------- Navigation ----------------

        public void Push(MenuScreen s) { s.App = this; stack.Push(s); s.OnEnter(); Refresh(); }
        public void Pop() { if (stack.Count > 1) { stack.Pop(); Top.OnEnter(); Refresh(); } }
        public void Replace(MenuScreen s) { stack.Pop(); Push(s); }
        public void GoToTitle() { while (stack.Count > 1) stack.Pop(); Top.OnEnter(); Refresh(); }

        public void Confirm(string message, Action onYes)
        {
            dialogOpen = true;
            dialogYesSelected = false;   // safe default
            dialogOnYes = onYes;
            dialogText.text = message;
            dialog.SetActive(true);
            Refresh();
        }

        public void Toast(string message)
        {
            toastText.text = message;
            toastTimer = 2.2f;
        }

        public MenuInput Input => input;

        void Update()
        {
            input.Poll();

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(toastTimer / 0.3f);
                toastText.color = new Color(TextOnHighlight.r, TextOnHighlight.g, TextOnHighlight.b, a);
                toastBg.color = new Color(Good.r, Good.g, Good.b, a);
            }
            else if (toastBg.color.a > 0f) { toastBg.color = Color.clear; toastText.color = Color.clear; }

            if (dialogOpen)
            {
                if (input.Left || input.Right || input.Up || input.Down) dialogYesSelected = !dialogYesSelected;
                if (input.Confirm)
                {
                    bool yes = dialogYesSelected;
                    CloseDialog();
                    if (yes) dialogOnYes?.Invoke();
                }
                else if (input.Back) CloseDialog();
                Refresh();
                return;
            }

            var s = Top;
            int count = s.Rows.Count;
            bool changed = false;
            if (count > 0)
            {
                if (input.Up) { s.Selected = Wrap(s.Selected - 1, count); changed = true; }
                if (input.Down) { s.Selected = Wrap(s.Selected + 1, count); changed = true; }
                if (input.Left && s.PageStep > 0) { s.Selected = Mathf.Max(0, s.Selected - s.PageStep); changed = true; }
                if (input.Right && s.PageStep > 0) { s.Selected = Mathf.Min(count - 1, s.Selected + s.PageStep); changed = true; }
            }
            if (input.Confirm && count > 0 && s.Rows[s.Selected].Enabled) { s.OnConfirm(s.Selected); changed = true; }
            else if (input.Back) { s.OnBack(); changed = true; }
            else if (input.Action && count > 0) { s.OnAction(s.Selected); changed = true; }
            else if (input.Action2 && count > 0) { s.OnAction2(s.Selected); changed = true; }
            else if (input.PagePrev) { s.OnPage(-1); changed = true; }
            else if (input.PageNext) { s.OnPage(1); changed = true; }

            if (changed || Time.frameCount % 20 == 0) Refresh();
        }

        void CloseDialog() { dialogOpen = false; dialog.SetActive(false); }

        static int Wrap(int i, int n) => (i % n + n) % n;

        // ---------------- Drawing ----------------

        public void Refresh()
        {
            if (stack.Count == 0) return;
            var s = Top;
            titleText.text = s.Title;
            subtitleText.text = s.Subtitle ?? "";
            var league = GameSession.League;
            saveText.text = league != null && !string.IsNullOrEmpty(league.LastSaved)
                ? "All changes saved  " + ShortTime(league.LastSaved) : "";

            // Columns
            var cols = s.Columns;
            for (int c = 0; c < headerTexts.Length; c++) headerTexts[c].text = "";
            for (int r = 0; r < rowTexts.Count; r++)
                for (int c = 0; c < rowTexts[r].Length; c++) rowTexts[r][c].text = "";

            // Header labels (drawn in the header row texts).
            if (s.Header != null)
            {
                string[] h = s.Header.Split('|');
                for (int c = 0; c < h.Length && c < cols.Length && c < headerTexts.Length; c++)
                {
                    var t = headerTexts[c];
                    t.rectTransform.anchoredPosition = new Vector2(cols[c].X, 0);
                    t.rectTransform.sizeDelta = new Vector2(cols[c].W, 24);
                    t.alignment = cols[c].Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    t.text = h[c];
                }
            }

            int top = Mathf.Clamp(s.Selected - VisibleRows / 2, 0, Mathf.Max(0, s.Rows.Count - VisibleRows));
            s.ScrollTop = top;
            for (int i = 0; i < VisibleRows; i++)
            {
                int idx = top + i;
                var texts = rowTexts[i];
                if (idx >= s.Rows.Count) continue;
                var row = s.Rows[idx];
                bool sel = idx == s.Selected && !dialogOpen;
                for (int c = 0; c < texts.Length; c++)
                {
                    if (c >= cols.Length || c >= row.Cells.Length) continue;
                    var t = texts[c];
                    var rt = t.rectTransform;
                    rt.anchoredPosition = new Vector2(cols[c].X, 0);
                    rt.sizeDelta = new Vector2(cols[c].W, RowH);
                    t.alignment = cols[c].Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    t.text = row.Cells[c];
                    t.color = idx == s.Selected ? TextOnHighlight : row.Enabled ? (row.Dim ? TextDim : TextMain) : TextDim;
                }
            }

            bool hasSel = s.Rows.Count > 0;
            highlight.gameObject.SetActive(hasSel);
            if (hasSel)
            {
                highlight.rectTransform.anchoredPosition = new Vector2(ListX - 16, ListY - (s.Selected - top) * RowH);
                highlight.color = dialogOpen ? TextDim : Highlight;
            }

            // Detail panel
            detailText.text = hasSel ? s.Detail(s.Selected) ?? "" : "";
            Color a = Color.clear, b = Color.clear;
            bool sw = hasSel && s.Swatch(s.Selected, out a, out b);
            detailSwatchA.gameObject.SetActive(sw);
            detailSwatchB.gameObject.SetActive(sw);
            if (sw) { detailSwatchA.color = a; detailSwatchB.color = b; }

            // Footer prompts (device-aware)
            footerText.text = dialogOpen
                ? input.Name("Confirm") + ": Choose     " + input.Name("Back") + ": Cancel"
                : s.Footer(input);

            if (dialogOpen)
            {
                dialogYesBg.color = dialogYesSelected ? Highlight : Panel;
                dialogNoBg.color = dialogYesSelected ? Panel : Highlight;
                dialogYes.color = dialogYesSelected ? TextOnHighlight : TextMain;
                dialogNo.color = dialogYesSelected ? TextMain : TextOnHighlight;
            }
        }

        static string ShortTime(string stamp)
        {
            return DateTime.TryParse(stamp, out var t) ? t.ToString("h:mm tt") : stamp;
        }

        void BuildLayout()
        {
            var canvasGo = new GameObject("Menu Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            Rect(root, "Background", 0, 0, 1920, 1080, Bg, stretch: true);
            Rect(root, "Header", 0, 0, 1920, 150, Bar, topStretch: true);
            Rect(root, "Header Stripe", 0, -150, 1920, 6, Highlight, topStretch: true);
            titleText = Label(root, "Title", 60, -40, 1300, 50, 40, TextMain, TextAnchor.UpperLeft);
            subtitleText = Label(root, "Subtitle", 60, -100, 1300, 30, 16, TextDim, TextAnchor.UpperLeft);
            saveText = Label(root, "Save Status", -60, -56, 700, 30, 16, Good, TextAnchor.UpperRight, rightAnchor: true);

            var headGo = new GameObject("Column Headers", typeof(RectTransform));
            var hrt = headGo.GetComponent<RectTransform>();
            hrt.SetParent(root, false);
            TopLeft(hrt, ListX, -164, ListW, 24);
            headerTexts = new Text[8];
            for (int c = 0; c < headerTexts.Length; c++) headerTexts[c] = Label(hrt, "Head " + c, 0, 0, 200, 24, 16, TextDim, TextAnchor.MiddleLeft);
            highlight = Rect(root, "Selection", ListX - 16, ListY, ListW + 32, RowH, Highlight);
            for (int i = 0; i < VisibleRows; i++)
            {
                var rowGo = new GameObject("Row " + i, typeof(RectTransform));
                var rrt = rowGo.GetComponent<RectTransform>();
                rrt.SetParent(root, false);
                TopLeft(rrt, ListX, ListY - i * RowH, ListW, RowH);
                var texts = new Text[8];
                for (int c = 0; c < texts.Length; c++)
                    texts[c] = Label(rrt, "Col " + c, 0, 0, 200, RowH, 24, TextMain, TextAnchor.MiddleLeft);
                rowTexts.Add(texts);
            }

            Rect(root, "Detail Panel", 1250, -190, 610, 700, Panel);
            detailSwatchA = Rect(root, "Swatch A", 1280, -214, 120, 40, Color.white);
            detailSwatchB = Rect(root, "Swatch B", 1400, -214, 60, 40, Color.white);
            detailText = Label(root, "Detail", 1280, -270, 560, 600, 16, TextMain, TextAnchor.UpperLeft);
            detailText.lineSpacing = 1.6f;

            Rect(root, "Footer", 0, -1000, 1920, 80, Bar, topStretch: true);
            footerText = Label(root, "Footer Prompts", 60, -1026, 1800, 30, 16, TextMain, TextAnchor.MiddleLeft);

            toastBg = Rect(root, "Toast", 810, -170, 300, 44, Color.clear);
            toastText = Label(toastBg.rectTransform, "Toast Text", 0, 0, 300, 44, 16, Color.clear, TextAnchor.MiddleCenter);

            // Confirm dialog
            dialog = new GameObject("Dialog", typeof(RectTransform));
            var drt = dialog.GetComponent<RectTransform>();
            drt.SetParent(root, false);
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            var dim = Rect(drt, "Dim", 0, 0, 1920, 1080, new Color(0, 0, 0, 0.7f), stretch: true);
            Rect(drt, "Box Border", 456, -336, 1008, 408, Highlight);
            Rect(drt, "Box", 460, -340, 1000, 400, Panel);
            dialogText = Label(drt, "Message", 500, -380, 920, 200, 16, TextMain, TextAnchor.UpperCenter);
            dialogText.lineSpacing = 1.6f;
            dialogYesBg = Rect(drt, "Yes", 640, -620, 280, 70, Panel);
            dialogNoBg = Rect(drt, "No", 1000, -620, 280, 70, Highlight);
            dialogYes = Label(dialogYesBg.rectTransform, "Yes Text", 0, 0, 280, 70, 24, TextMain, TextAnchor.MiddleCenter);
            dialogNo = Label(dialogNoBg.rectTransform, "No Text", 0, 0, 280, 70, 24, TextOnHighlight, TextAnchor.MiddleCenter);
            dialogYes.text = "YES"; dialogNo.text = "NO";
            dialog.SetActive(false);
        }

        // ---- tiny UI helpers ----

        static void TopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        Image Rect(RectTransform parent, string name, float x, float y, float w, float h, Color c, bool stretch = false, bool topStretch = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
            else if (topStretch) { rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1); rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(0, h); }
            else TopLeft(rt, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Label(RectTransform parent, string name, float x, float y, float w, float h, int size, Color c, TextAnchor anchor, bool rightAnchor = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (rightAnchor)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(1, 1);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(w, h);
            }
            else TopLeft(rt, x, y, w, h);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        public static void LoadScene(string name)
        {
            SceneManager.LoadScene(name);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    // =====================================================================
    // Screens
    // =====================================================================

    public struct MenuColumn
    {
        public float X, W; public bool Right;
        public MenuColumn(float x, float w, bool right = false) { X = x; W = w; Right = right; }
    }

    public class MenuRow
    {
        public string[] Cells;
        public bool Enabled = true;
        public bool Dim;
        public object Tag;
        public MenuRow(params string[] cells) { Cells = cells; }
    }

    public abstract class MenuScreen
    {
        public MenuApp App;
        public int Selected, ScrollTop;
        public readonly List<MenuRow> Rows = new List<MenuRow>();
        public virtual string Title => "";
        public virtual string Subtitle => "";
        public virtual string Header => null;
        public virtual int PageStep => 0;       // left/right jumps this many rows (0 = off)
        public virtual MenuColumn[] Columns => new[] { new MenuColumn(0, 1100) };
        public virtual void OnEnter() { }
        public virtual void OnConfirm(int i) { }
        public virtual void OnBack() => App.Pop();
        public virtual void OnAction(int i) { }
        public virtual void OnAction2(int i) { }
        public virtual void OnPage(int dir) { }
        public virtual string Detail(int i) => null;
        public virtual bool Swatch(int i, out Color a, out Color b) { a = b = Color.clear; return false; }
        public virtual string Footer(MenuInput inp) => inp.Name("Confirm") + ": Select     " + inp.Name("Back") + ": Back";
        protected League L => GameSession.League;
    }

    // ---------------- Title ----------------

    public class TitleScreen : MenuScreen
    {
        public override string Title => "PRO PIXEL FOOTBALL";
        public override string Subtitle => "Version " + Application.version + "  -  Main Menu";

        public override void OnEnter()
        {
            GameSession.EnsureLoaded();
            Rows.Clear();
            if (L != null) Rows.Add(new MenuRow("Continue League") { Tag = "continue" });
            Rows.Add(new MenuRow("New League") { Tag = "new" });
            Rows.Add(new MenuRow("Practice Field") { Tag = "practice" });
            Rows.Add(new MenuRow("Quit") { Tag = "quit" });
            Selected = Mathf.Clamp(Selected, 0, Rows.Count - 1);
        }

        public override void OnConfirm(int i)
        {
            switch ((string)Rows[i].Tag)
            {
                case "continue": App.Push(new LeagueHubScreen()); break;
                case "new":
                    if (L == null) { GameSession.NewLeague(); App.Push(new LeagueHubScreen()); }
                    else App.Confirm("Start a new league?\n\nThis replaces your current league.\nThe old one is kept as a backup.",
                        () => { GameSession.NewLeague(); OnEnter(); App.Push(new LeagueHubScreen()); });
                    break;
                case "practice": MenuApp.LoadScene("PracticeField"); break;
                case "quit": MenuApp.Quit(); break;
            }
        }

        public override void OnBack() { }

        public override string Detail(int i)
        {
            switch ((string)Rows[i].Tag)
            {
                case "continue": return L.Name + "\n\nSeason " + L.Season + "\n" + L.Teams.Count + " teams\n\nLast saved\n" + L.LastSaved;
                case "new": return "Create a fresh league:\n\n32 teams\n53 players per team\nCoaches and mascots\n\nEveryone is randomized.\nYou can re-randomize\nanyone later.";
                case "practice": return "Look around the field and\nrun a practice play.\n\nPause to move the camera\nyourself.";
                case "quit": return "Close the game.\n\nYour league is already\nsaved.";
            }
            return null;
        }

        public override string Footer(MenuInput inp) => inp.Name("Confirm") + ": Select";
    }

    // ---------------- League hub ----------------

    public class LeagueHubScreen : MenuScreen
    {
        public override string Title => L.Name.ToUpperInvariant();
        public override string Subtitle => "Season " + L.Season + "  -  Saves: " + SaveSystem.Folder;

        public override void OnEnter()
        {
            Rows.Clear();
            Rows.Add(new MenuRow("Teams and Rosters") { Tag = "teams" });
            Rows.Add(new MenuRow("Standings and Schedule") { Tag = "soon", Enabled = false, Dim = true });
            Rows.Add(new MenuRow("Play a Game") { Tag = "soon", Enabled = false, Dim = true });
            Rows.Add(new MenuRow("Re-randomize Whole League") { Tag = "rerandom" });
            Rows.Add(new MenuRow("Main Menu") { Tag = "title" });
        }

        public override void OnConfirm(int i)
        {
            switch ((string)Rows[i].Tag)
            {
                case "teams": App.Push(new TeamsScreen()); break;
                case "rerandom":
                    App.Confirm("Re-randomize the whole league?\n\nEvery player, coach and mascot\non all 32 teams gets replaced.\nTeam names and colors stay.",
                        () => { LeagueGenerator.RandomizeWholeLeague(L, new System.Random()); GameSession.AutoSave("re-randomized league"); App.Refresh(); });
                    break;
                case "title": App.GoToTitle(); break;
            }
        }

        public override string Detail(int i)
        {
            switch ((string)Rows[i].Tag)
            {
                case "teams": return "View all 32 teams, their\nrosters, coaches and\nmascots.\n\nRe-randomize a player,\na coach or a whole team.";
                case "soon": return "Coming soon.";
                case "rerandom": return "Replaces every person in\nthe league with new random\nones.\n\nYou'll be asked first.";
                case "title": return "Back to the main menu.";
            }
            return null;
        }
    }

    // ---------------- Teams ----------------

    public class TeamsScreen : MenuScreen
    {
        public override string Title => "TEAMS";
        public override string Subtitle => "32 teams  -  " + L.ConferenceNames[0] + " and " + L.ConferenceNames[1];
        public override string Header => "DIVISION|TEAM|OVR";
        public override int PageStep => 4;
        public override MenuColumn[] Columns => new[] { new MenuColumn(0, 330), new MenuColumn(330, 680), new MenuColumn(1010, 110, true) };

        public override void OnEnter()
        {
            Rows.Clear();
            foreach (var t in L.Teams)
            {
                string div = (t.Conference == 0 ? "IRON " : "GOLD ") + L.DivisionNames[t.Division].ToUpperInvariant();
                Rows.Add(new MenuRow(div, t.FullName, t.TeamOverall().ToString()) { Tag = t });
            }
        }

        public override void OnConfirm(int i) => App.Push(new RosterScreen((Team)Rows[i].Tag));
        public override void OnAction2(int i) => App.Push(new StaffScreen((Team)Rows[i].Tag));

        public override void OnAction(int i)
        {
            var t = (Team)Rows[i].Tag;
            App.Confirm("Re-randomize the " + t.FullName + "?\n\nAll 53 players, the coaches\nand the mascot get replaced.",
                () => { LeagueGenerator.RandomizeTeamPeople(L, t, new System.Random()); GameSession.AutoSave("re-randomized " + t.Id); OnEnter(); App.Refresh(); });
        }

        public override string Detail(int i)
        {
            var t = (Team)Rows[i].Tag;
            return t.FullName.ToUpperInvariant() + "\n" + t.Id + "  -  " + L.ConferenceNames[t.Conference] + " " + L.DivisionNames[t.Division] +
                   "\n\nTeam rating   " + t.TeamOverall() +
                   "\nPlayers       " + t.Roster.Count +
                   "\n\nHead coach\n" + t.HeadCoach.FullName + " (" + t.HeadCoach.Style + ")" +
                   "\n\nMascot\n" + t.Mascot.Name;
        }

        public override bool Swatch(int i, out Color a, out Color b)
        {
            var t = (Team)Rows[i].Tag;
            a = MenuApp.Hex(t.PrimaryColor); b = MenuApp.Hex(t.SecondaryColor);
            return true;
        }

        public override string Footer(MenuInput inp) =>
            inp.Name("Confirm") + ": Roster    " + inp.Name("Action2") + ": Coaches and Mascot    " + inp.Name("Action") + ": Re-randomize Team    " + inp.Name("Back") + ": Back";
    }

    // ---------------- Roster ----------------

    public class RosterScreen : MenuScreen
    {
        Team team;
        public RosterScreen(Team t) { team = t; }

        public override string Title => team.FullName.ToUpperInvariant();
        public override string Subtitle => "Roster  -  " + team.Roster.Count + " players  -  Team rating " + team.TeamOverall();
        public override string Header => "#|POS|NAME|OVR|AGE|HT|WT";
        public override int PageStep => 10;
        public override MenuColumn[] Columns => new[]
        {
            new MenuColumn(0, 60, true), new MenuColumn(90, 80), new MenuColumn(180, 500), new MenuColumn(690, 90, true),
            new MenuColumn(790, 90, true), new MenuColumn(890, 120, true), new MenuColumn(1020, 110, true),
        };

        public override void OnEnter()
        {
            Rows.Clear();
            foreach (var p in team.Roster)
                Rows.Add(new MenuRow(p.Number.ToString(), p.Position, p.FullName, p.Overall.ToString(), p.Age.ToString(), p.Height, p.WeightLbs.ToString()) { Tag = p });
            Selected = Mathf.Clamp(Selected, 0, Rows.Count - 1);
        }

        public override void OnPage(int dir)
        {
            int i = L.Teams.IndexOf(team);
            team = L.Teams[(i + dir + L.Teams.Count) % L.Teams.Count];
            Selected = 0;
            OnEnter();
        }

        public override void OnAction(int i)
        {
            var p = (Player)Rows[i].Tag;
            App.Confirm("Re-randomize " + p.FullName + "?\n\n" + p.Position + " #" + p.Number + " is replaced by a new\nrandom player (same position\nand number).",
                () =>
                {
                    LeagueGenerator.RandomizePlayer(L, team, p, new System.Random());
                    GameSession.AutoSave("re-randomized player");
                    OnEnter();
                    App.Refresh();
                });
        }

        public override string Detail(int i)
        {
            var p = (Player)Rows[i].Tag;
            string s = p.FullName.ToUpperInvariant() + "\n" + p.Position + "  #" + p.Number + "   OVR " + p.Overall +
                       "\nAge " + p.Age + "   " + p.Height + "   " + p.WeightLbs + " lbs\n";
            s += "\nSpeed        " + p.Speed + "\nStrength     " + p.Strength + "\nAgility      " + p.Agility + "\nAwareness    " + p.Awareness;
            switch (p.Position)
            {
                case "QB": s += "\nThrow power  " + p.ThrowPower + "\nThrow acc.   " + p.ThrowAccuracy; break;
                case "RB": s += "\nCarrying     " + p.Carrying + "\nCatching     " + p.Catching; break;
                case "WR": s += "\nCatching     " + p.Catching + "\nCarrying     " + p.Carrying; break;
                case "TE": s += "\nCatching     " + p.Catching + "\nBlocking     " + p.Blocking; break;
                case "OL": case "LS": s += "\nBlocking     " + p.Blocking; break;
                case "DL": case "LB": s += "\nTackling     " + p.Tackling + "\nCoverage     " + p.Coverage; break;
                case "CB": case "S": s += "\nCoverage     " + p.Coverage + "\nTackling     " + p.Tackling; break;
                case "K": case "P": s += "\nKick power   " + p.KickPower + "\nKick acc.    " + p.KickAccuracy; break;
            }
            return s;
        }

        public override bool Swatch(int i, out Color a, out Color b)
        {
            a = MenuApp.Hex(team.PrimaryColor); b = MenuApp.Hex(team.SecondaryColor);
            return false;
        }

        public override string Footer(MenuInput inp) =>
            inp.Name("Action") + ": Re-randomize Player    " + inp.Name("Pages") + ": Change Team    Left / Right: Page    " + inp.Name("Back") + ": Back";
    }

    // ---------------- Coaches and mascot ----------------

    public class StaffScreen : MenuScreen
    {
        readonly Team team;
        public StaffScreen(Team t) { team = t; }
        public override string Title => team.FullName.ToUpperInvariant();
        public override string Subtitle => "Coaches and Mascot";
        public override MenuColumn[] Columns => new[] { new MenuColumn(0, 480), new MenuColumn(480, 640) };

        public override void OnEnter()
        {
            Rows.Clear();
            Rows.Add(new MenuRow("Head Coach", team.HeadCoach.FullName) { Tag = team.HeadCoach });
            Rows.Add(new MenuRow("Off. Coordinator", team.OffensiveCoordinator.FullName) { Tag = team.OffensiveCoordinator });
            Rows.Add(new MenuRow("Def. Coordinator", team.DefensiveCoordinator.FullName) { Tag = team.DefensiveCoordinator });
            Rows.Add(new MenuRow("Mascot", team.Mascot.Name) { Tag = team.Mascot });
        }

        public override void OnConfirm(int i) => OnAction(i);

        public override void OnAction(int i)
        {
            object tag = Rows[i].Tag;
            string who = Rows[i].Cells[1];
            App.Confirm("Re-randomize " + who + "?", () =>
            {
                var rng = new System.Random();
                if (tag is Coach c) LeagueGenerator.RandomizeCoach(c, rng);
                else if (tag is Mascot) team.Mascot = new Mascot { Name = who.Split(' ')[0] + " " + team.Nickname, AppearanceSeed = rng.Next() };
                GameSession.AutoSave("re-randomized staff");
                OnEnter();
                App.Refresh();
            });
        }

        public override string Detail(int i)
        {
            if (Rows[i].Tag is Coach c)
                return c.Role.ToUpperInvariant() + "\n" + c.FullName + "\n\nAge     " + c.Age + "\nStyle   " + c.Style;
            return "MASCOT\n" + team.Mascot.Name + "\n\nLook is randomized and\nshows up on the sideline\nonce mascot art is in.";
        }

        public override string Footer(MenuInput inp) =>
            inp.Name("Action") + " or " + inp.Name("Confirm") + ": Re-randomize    " + inp.Name("Back") + ": Back";
    }
}
