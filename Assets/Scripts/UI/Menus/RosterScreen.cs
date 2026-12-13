using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Roster sheet for one team: depth-chart ordered table on the left, player card on the right.
    /// L1/R1 changes team, Square re-randomizes the selected player (Yes/No). Also opened by the
    /// exhibition screen as its "roster sheet". Sandbox-safe.
    /// </summary>
    public class RosterScreen : UiScreen
    {
        Team team;
        readonly TableView table;
        float time;
        float teamSlide;     // short slide when the team changes

        List<Player> Roster => team != null ? team.Roster : new List<Player>();
        Player Sel => Roster.Count > 0 ? Roster[Math.Max(0, Math.Min(Roster.Count - 1, table.Selected))] : null;

        /// <summary>Allow L1/R1 to change team (the exhibition screen may want to lock it).</summary>
        public bool AllowTeamChange = true;
        public Team Team => team;

        public RosterScreen(Team team)
        {
            this.team = team;
            table = new TableView(8, 50, 270, 12, 15);
            table.Add(new TableColumn("#", 24, Align.Right) { Text = r => Roster[r].Number.ToString() });
            table.Add(new TableColumn("NAME", 114) { Text = r => ShortName(Roster[r]) });
            table.Add(new TableColumn("POS", 32, Align.Center) { Text = r => Roster[r].Position, Color = r => r == table.Selected ? UiTheme.Text : PosColor });
            table.Add(new TableColumn("AGE", 30, Align.Right) { Text = r => Roster[r].Age.ToString(), Color = r => r == table.Selected ? UiTheme.Text : UiTheme.TextDim });
            table.Add(new TableColumn("SPD", 30, Align.Right) { Rating = r => Roster[r].Speed });
            table.Add(new TableColumn("OVR", 34, Align.Right) { Rating = r => Roster[r].Overall });
            table.GroupOf = r => Roster[r].Position;
        }

        static readonly Color32 PosColor = new Color32(232, 160, 72, 255);

        public static string ShortName(Player p)
        {
            string f = string.IsNullOrEmpty(p.FirstName) ? "" : p.FirstName.Substring(0, 1) + ". ";
            string s = (f + p.LastName).ToUpperInvariant();
            if (PixelUI.Measure(s) > 112) s = p.LastName.ToUpperInvariant();
            return s;
        }

        public int Selected { get => table.Selected; set { table.Selected = value; table.Clamp(); } }

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            teamSlide = Math.Max(0f, teamSlide - dt * 6f);
            SavedTick.Advance(dt);
            table.Count = Roster.Count;
            if (table.HandleInput(input)) return;
            if (input.Back) { Host?.Pop(); return; }
            if (AllowTeamChange && (input.PagePrev || input.PageNext)) { ChangeTeam(input.PageNext ? 1 : -1); return; }
            if (input.Action2 && team != null) { Host?.Push(new StaffScreen(team)); return; }
            var p = Sel;
            if (input.Action && p != null)
            {
                var t = team;
                Host?.Push(new ConfirmDialog("Randomize player?", () =>
                {
                    int idx = t.Roster.IndexOf(p);
                    LeagueGenerator.RandomizePlayer(GameSession.League, t, p, new System.Random());
                    // keep the cursor on the new player in the same spot
                    if (idx >= 0) table.Selected = Math.Min(idx, t.Roster.Count - 1);
                    TeamArt.Forget();
                    MenuServices.AutoSave("randomized player");
                }, ShortName(p) + "  " + p.Position));
            }
        }

        void ChangeTeam(int d)
        {
            var lg = GameSession.League;
            if (lg == null || lg.Teams.Count == 0 || team == null) return;
            int i = lg.Teams.IndexOf(team);
            team = lg.Teams[(i + d + lg.Teams.Count) % lg.Teams.Count];
            table.Selected = 0; table.Top = 0;
            teamSlide = 1f;
        }

        public override void Draw(PixelUI ui)
        {
            table.Count = Roster.Count;
            MenuArt.InnerBackdrop(ui, team, 380, 120);
            UiTheme.TitleBar(ui, "ROSTER");

            // team plate with L1/R1 hints
            int px = 30, pw = 226, py = 30;
            TeamPlate.Draw(ui, team, px, py, pw, true);
            if (AllowTeamChange)
            {
                MenuDraw.ArrowLeft(ui, px - 18, py + 4, UiTheme.TextDim);
                MenuDraw.ArrowRight(ui, px + pw + 14, py + 4, UiTheme.TextDim);
            }

            table.Draw(ui);
            var p = Sel;
            if (p != null) DrawCard(ui, p);

            var input = Host != null ? Host.Input : (lastInput ?? Fallback);
            if (AllowTeamChange)
                ui.Footer(input, "Back", "back", "PagePrev", "", "PageNext", "team", "Action", "randomize", "Action2", "staff");
            else
                ui.Footer(input, "Back", "back", "Action", "randomize", "Action2", "staff");
            SavedTick.Draw(ui);
        }

        // --------------------------- player card ---------------------------

        struct Stat { public string Label; public int Value; public Stat(string l, int v) { Label = l; Value = v; } }

        static List<Stat> StatsFor(Player p)
        {
            var all = new List<Stat>
            {
                new Stat("SPD", p.Speed), new Stat("STR", p.Strength), new Stat("AGI", p.Agility), new Stat("AWR", p.Awareness),
                new Stat("THP", p.ThrowPower), new Stat("THA", p.ThrowAccuracy), new Stat("CTH", p.Catching), new Stat("CAR", p.Carrying),
                new Stat("BLK", p.Blocking), new Stat("TKL", p.Tackling), new Stat("COV", p.Coverage), new Stat("KPW", p.KickPower),
                new Stat("KAC", p.KickAccuracy),
            };
            // the skills that matter for the position first
            string[] key;
            switch (p.Position)
            {
                case "QB": key = new[] { "THP", "THA", "AWR" }; break;
                case "RB": key = new[] { "SPD", "CAR", "AGI" }; break;
                case "WR": key = new[] { "SPD", "CTH", "AGI" }; break;
                case "TE": key = new[] { "CTH", "BLK", "STR" }; break;
                case "OL": key = new[] { "BLK", "STR", "AWR" }; break;
                case "DL": key = new[] { "TKL", "STR", "SPD" }; break;
                case "LB": key = new[] { "TKL", "COV", "AWR" }; break;
                case "CB": key = new[] { "COV", "SPD", "AGI" }; break;
                case "S": key = new[] { "COV", "TKL", "SPD" }; break;
                case "K": case "P": key = new[] { "KPW", "KAC" }; break;
                default: key = new[] { "BLK", "AWR" }; break;
            }
            var ordered = new List<Stat>();
            foreach (var k in key) ordered.Add(all.Find(s => s.Label == k));
            foreach (var s in all) if (Array.IndexOf(key, s.Label) < 0) ordered.Add(s);
            return ordered;
        }

        static int KeyCount(Player p) => p.Position == "K" || p.Position == "P" || p.Position == "LS" ? 2 : 3;

        void DrawCard(PixelUI ui, Player p)
        {
            int x = 288, w = 184, y = 30;
            int slide = (int)Math.Round(teamSlide * 10f);
            ui.Blend(x, y, w, 214, new Color32(0, 0, 0, 120));
            ui.Frame(x, y, w, 214, UiTheme.Line);

            // portrait on a floor spot
            var por = TeamArt.Portrait(team, true, p.Number, p.SkinTone);
            int pcx = x + 36;
            MenuArt.FloorSpot(ui, pcx, y + 82, 26);
            if (por != null) ui.Sprite(por, pcx - por.Width / 2 + slide, y + 84 - por.Height);

            // number + name + position
            int tx = x + 74;
            ui.TextShadow("#" + p.Number, tx, y + 8, UiTheme.Text, UiTheme.Black, PixFont.Big);
            ui.Text(p.Position, tx + PixelUI.Measure("#" + p.Number, PixFont.Big) + 6, y + 13, PosColor, PixFont.Body);
            string first = (p.FirstName ?? "").ToUpperInvariant(), last = (p.LastName ?? "").ToUpperInvariant();
            ui.Text(first, tx, y + 30, UiTheme.TextDim, PixFont.Body);
            ui.TextShadow(last, tx, y + 41, UiTheme.Text, UiTheme.Black, PixelUI.Measure(last, PixFont.Big) <= w - 80 ? PixFont.Big : PixFont.Body);
            ui.Text(p.Height + "  " + p.WeightLbs + " LB  AGE " + p.Age, tx, y + 62, UiTheme.TextDim, PixFont.Small);

            // overall badge
            ui.Text("OVR", tx, y + 74, UiTheme.TextDim, PixFont.Small);
            Rating.Number(ui, p.Overall, tx + 22, y + 71, Align.Left, PixFont.Big);

            // ratings: key skills first (larger), then the rest in two columns
            var stats = StatsFor(p);
            int keyN = KeyCount(p);
            int sy = y + 96;
            MenuDraw.Section(ui, "KEY", x + 8, sy, w - 16);
            sy += 10;
            for (int i = 0; i < keyN; i++)
            {
                var s = stats[i];
                ui.Text(s.Label, x + 10, sy + 1, UiTheme.Text, PixFont.Body);
                Rating.Bar(ui, s.Value, x + 40, sy + 3, w - 74, 5);
                Rating.Number(ui, s.Value, x + w - 10, sy, Align.Right);
                sy += 12;
            }
            sy += 3;
            MenuDraw.Section(ui, "ALL", x + 8, sy, w - 16);
            sy += 10;
            int colW = (w - 16) / 2;
            for (int i = keyN; i < stats.Count; i++)
            {
                int k = i - keyN;
                int cx = x + 8 + (k % 2) * colW, cy = sy + (k / 2) * 9;
                var s = stats[i];
                ui.Text(s.Label, cx + 2, cy, UiTheme.TextDim, PixFont.Small);
                Rating.Bar(ui, s.Value, cx + 22, cy + 1, colW - 44, 3);
                ui.Text(s.Value.ToString(), cx + colW - 6, cy, UiTheme.RatingColor(s.Value), PixFont.Small, Align.Right);
            }
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput Fallback => fallback ?? (fallback = new MenuInput());
    }
}
