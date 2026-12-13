using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>All 32 teams: helmet, name, division, overall. Side card shows the selected team. Sandbox-safe.</summary>
    public class TeamsScreen : UiScreen
    {
        readonly TableView table;
        float time;
        static int remember;

        League L => GameSession.League;
        List<Team> Teams => L != null ? L.Teams : new List<Team>();
        Team Sel => Teams.Count > 0 ? Teams[Math.Max(0, Math.Min(Teams.Count - 1, table.Selected))] : null;

        public TeamsScreen()
        {
            table = new TableView(8, 30, 272, 15, 13);
            table.Add(new TableColumn("", 20) { Custom = (ui, r, x, y, s) => ui.Sprite(TeamArt.HelmetSmall(Teams[r], true), x - 2, y + 1) });
            table.Add(new TableColumn("TEAM", 160) { Text = r => TeamName(Teams[r], 154) });
            table.Add(new TableColumn("DIV", 54) { Custom = (ui, r, x, y, s) => ui.Text(DivisionShort(Teams[r]), x, y + 5, s ? UiTheme.Text : UiTheme.TextDim, PixFont.Small) });
            table.Add(new TableColumn("OVR", 34, Align.Right) { Rating = r => Teams[r].TeamOverall() });
            table.GroupOf = r => Teams[r].Conference + "-" + Teams[r].Division;
            table.Selected = remember;
        }

        /// <summary>"BOSTON HARBORMEN", or "PHI FOUNDERS" when the full name is too wide.</summary>
        public static string TeamName(Team t, int maxW)
        {
            string full = (t.City + " " + t.Nickname).ToUpperInvariant();
            if (PixelUI.Measure(full) <= maxW) return full;
            return PixelUI.Fit((t.Id + " " + t.Nickname).ToUpperInvariant(), maxW);
        }

        public static string DivisionShort(Team t)
        {
            var lg = GameSession.League;
            string conf = lg != null && t.Conference < lg.ConferenceNames.Length ? lg.ConferenceNames[t.Conference] : "";
            string div = lg != null && t.Division < lg.DivisionNames.Length ? lg.DivisionNames[t.Division] : "";
            return (conf.Replace(" Conference", "") + " " + div).ToUpperInvariant();
        }

        public static string DivisionName(Team t)
        {
            var lg = GameSession.League;
            string conf = lg != null && t.Conference < lg.ConferenceNames.Length ? lg.ConferenceNames[t.Conference] : "Conf";
            string div = lg != null && t.Division < lg.DivisionNames.Length ? lg.DivisionNames[t.Division] : "";
            conf = conf.Replace(" Conference", "");
            return (conf + " " + div).ToUpperInvariant();
        }

        public int Selected { get => table.Selected; set { table.Selected = value; table.Clamp(); } }

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            SavedTick.Advance(dt);
            table.Count = Teams.Count;
            if (table.HandleInput(input)) { remember = table.Selected; return; }
            if (input.Back) { Host?.Pop(); return; }
            var t = Sel;
            if (t == null) return;
            if (input.Confirm) Host?.Push(new RosterScreen(t));
            else if (input.Action2) Host?.Push(new StaffScreen(t));
            else if (input.Action)
                Host?.Push(new ConfirmDialog("Randomize team?", () =>
                {
                    LeagueGenerator.RandomizeTeamPeople(L, t, new System.Random());
                    TeamArt.Forget();
                    MenuServices.AutoSave("randomized " + t.Id);
                }, "New players, coaches and mascot"));
        }

        public override void Draw(PixelUI ui)
        {
            table.Count = Teams.Count;
            var t = Sel;
            MenuArt.InnerBackdrop(ui, t, 376, 110);
            UiTheme.TitleBar(ui, "TEAMS");
            table.Draw(ui);
            if (t != null) DrawCard(ui, t);
            var inp = Host != null ? Host.Input : (lastInput ?? Fallback);
            ui.Footer(inp, "Back", "back", "Action", "randomize", "Action2", "staff", "Confirm", "roster");
            SavedTick.Draw(ui);
        }

        void DrawCard(PixelUI ui, Team t)
        {
            int x = 290, w = 182, cx = x + w / 2;
            // emblem on a spotlight pool
            var em = TeamArt.EmblemLarge(t);
            MenuArt.FloorSpot(ui, cx, 132, 54);
            if (em != null) ui.Sprite(em, cx - em.Width / 2, 128 - em.Height + 2);

            TeamPlate.Draw(ui, t, x + 8, 140, w - 16, true);

            int ry = 164;
            RatingRow(ui, "OVERALL", t.TeamOverall(), x + 8, ry, w - 16);
            RatingRow(ui, "OFFENSE", t.OffenseOverall(), x + 8, ry + 14, w - 16);
            RatingRow(ui, "DEFENSE", t.DefenseOverall(), x + 8, ry + 28, w - 16);
            RatingRow(ui, "SPECIAL", t.SpecialOverall(), x + 8, ry + 42, w - 16);

            int sy = ry + 60;
            ui.Text("COACH", x + 8, sy, UiTheme.TextDim, PixFont.Small);
            ui.Text(t.HeadCoach != null ? t.HeadCoach.FullName.ToUpperInvariant() : "", x + 46, sy - 1, UiTheme.Text);
        }

        public static void RatingRow(PixelUI ui, string label, int value, int x, int y, int w)
        {
            ui.Text(label, x, y + 1, UiTheme.TextDim, PixFont.Small);
            Rating.Segments(ui, value, x + 46, y, 8, 11, 7, 2);
            Rating.Number(ui, value, x + w, y - 1, Align.Right);
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput Fallback => fallback ?? (fallback = new MenuInput());
    }
}
