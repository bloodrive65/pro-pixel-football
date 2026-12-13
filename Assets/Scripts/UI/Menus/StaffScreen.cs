using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Coaching staff and mascot of one team. Square re-randomizes the selected one (Yes/No). Sandbox-safe.</summary>
    public class StaffScreen : UiScreen
    {
        Team team;
        int selected;
        float time;
        static readonly string[] MascotPrefixes = { "Big", "Captain", "Sir", "Rowdy", "Lucky", "Mighty", "Major", "Sparky", "Rocky", "Buster", "Duke", "Champ" };
        static readonly string[] Roles = { "HEAD COACH", "OFFENSE", "DEFENSE", "MASCOT" };

        public StaffScreen(Team team) { this.team = team; }
        public int Selected { get => selected; set => selected = Math.Max(0, Math.Min(3, value)); }

        Coach CoachAt(int i) => i == 0 ? team.HeadCoach : i == 1 ? team.OffensiveCoordinator : i == 2 ? team.DefensiveCoordinator : null;

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            time += dt;
            SavedTick.Advance(dt);
            if (input.Up) { selected = (selected + 3) % 4; return; }
            if (input.Down) { selected = (selected + 1) % 4; return; }
            if (input.Back) { Host?.Pop(); return; }
            if (input.PagePrev || input.PageNext)
            {
                var lg = GameSession.League;
                if (lg != null && lg.Teams.Count > 0)
                {
                    int i = lg.Teams.IndexOf(team);
                    team = lg.Teams[(i + (input.PageNext ? 1 : -1) + lg.Teams.Count) % lg.Teams.Count];
                }
                return;
            }
            if (input.Action || input.Confirm)
            {
                var t = team;
                int sel = selected;
                string q = sel == 3 ? "Randomize mascot?" : "Randomize coach?";
                Host?.Push(new ConfirmDialog(q, () =>
                {
                    var rng = new System.Random();
                    var c = CoachAt(sel);
                    if (c != null) LeagueGenerator.RandomizeCoach(c, rng);
                    else
                    {
                        string baseName = t.Mascot != null && !string.IsNullOrEmpty(t.Mascot.Name) && t.Mascot.Name.Contains(" ")
                            ? t.Mascot.Name.Substring(t.Mascot.Name.IndexOf(' ') + 1) : t.Nickname;
                        string prefix = MascotPrefixes[rng.Next(MascotPrefixes.Length)];
                        t.Mascot = new Mascot { Name = prefix + " " + baseName, AppearanceSeed = rng.Next() };
                    }
                    MenuServices.AutoSave(sel == 3 ? "randomized mascot" : "randomized coach");
                }));
            }
        }

        public override void Draw(PixelUI ui)
        {
            MenuArt.InnerBackdrop(ui, team, 240, 120);
            UiTheme.TitleBar(ui, "STAFF");

            int px = 127, pw = 226, py = 30;
            TeamPlate.Draw(ui, team, px, py, pw, true);
            MenuDraw.ArrowLeft(ui, px - 18, py + 4, UiTheme.TextDim);
            MenuDraw.ArrowRight(ui, px + pw + 14, py + 4, UiTheme.TextDim);

            // four cards in a row: three coaches and the mascot
            int cw = 106, ch = 170, gap = 8;
            int x0 = (PixelUI.W - (cw * 4 + gap * 3)) / 2, y0 = 56;
            for (int i = 0; i < 4; i++) DrawCard(ui, i, x0 + i * (cw + gap), y0, cw, ch, i == selected);

            var input = Host != null ? Host.Input : (lastInput ?? Fallback);
            ui.Footer(input, "Back", "back", "PagePrev", "", "PageNext", "team", "Action", "randomize");
            SavedTick.Draw(ui);
        }

        void DrawCard(PixelUI ui, int i, int x, int y, int w, int h, bool sel)
        {
            if (sel)
            {
                ui.GradientV(x, y, w, h, new Color32(86, 89, 95, 255), new Color32(40, 42, 46, 255));
                ui.Frame(x - 1, y - 1, w + 2, h + 2, UiTheme.Text);
                ui.Frame(x - 2, y - 2, w + 4, h + 4, UiTheme.Black);
            }
            else
            {
                ui.Blend(x, y, w, h, new Color32(0, 0, 0, 130));
                ui.Frame(x, y, w, h, UiTheme.Line);
            }
            int cx = x + w / 2;
            ui.Text(Roles[i], cx, y + 6, sel ? UiTheme.Text : UiTheme.TextDim, PixFont.Small, Align.Center);
            ui.Fill(x + 10, y + 15, w - 20, 1, sel ? UiTheme.TextDim : UiTheme.Line);

            // art: a coach in a team-color polo with a headset / the mascot emblem
            int artBottom = y + 98;
            MenuArt.FloorSpot(ui, cx, artBottom, 30);
            if (i < 3)
            {
                var c = CoachAt(i);
                var art = StaffArt.Coach(team, c != null ? c.SkinTone : 0, c != null ? c.AppearanceSeed : 0, i);
                ui.Sprite(art, cx - art.Width / 2, artBottom - art.Height + 1);
                string first = c != null ? (c.FirstName ?? "").ToUpperInvariant() : "";
                string last = c != null ? (c.LastName ?? "").ToUpperInvariant() : "";
                ui.Text(first, cx, y + 108, UiTheme.TextDim, PixFont.Body, Align.Center);
                FitText(ui, last, cx, y + 119, w - 8, sel);
                if (c != null)
                {
                    ui.Text("AGE " + c.Age, cx, y + 140, UiTheme.TextDim, PixFont.Small, Align.Center);
                    ui.Text((c.Style ?? "").ToUpperInvariant(), cx, y + 150, sel ? UiTheme.Text : UiTheme.TextDim, PixFont.Small, Align.Center);
                }
            }
            else
            {
                var art = StaffArt.Mascot(team);
                ui.Sprite(art, cx - art.Width / 2, artBottom - art.Height + 1);
                string name = team.Mascot != null ? (team.Mascot.Name ?? "") : "";
                string[] parts = name.ToUpperInvariant().Split(new[] { ' ' }, 2);
                ui.Text(parts.Length > 1 ? parts[0] : "", cx, y + 108, UiTheme.TextDim, PixFont.Body, Align.Center);
                FitText(ui, parts.Length > 1 ? parts[1] : parts[0], cx, y + 119, w - 8, sel);
            }
        }

        static void FitText(PixelUI ui, string s, int cx, int y, int maxW, bool sel)
        {
            var font = PixelUI.Measure(s, PixFont.Big) <= maxW ? PixFont.Big : PixFont.Body;
            ui.TextShadow(s, cx, y, UiTheme.Text, UiTheme.Black, font, Align.Center);
        }

        MenuInput lastInput;
        static MenuInput fallback;
        static MenuInput Fallback => fallback ?? (fallback = new MenuInput());
    }

    /// <summary>Little code-drawn staff art: a coach bust and the mascot (team emblem for now). Cached.</summary>
    public static class StaffArt
    {
        static readonly Dictionary<string, PixelCanvas> cache = new Dictionary<string, PixelCanvas>();
        static readonly Color32[] Skins =
        {
            new Color32(255, 219, 172, 255), new Color32(241, 194, 125, 255), new Color32(224, 172, 105, 255),
            new Color32(198, 134, 66, 255), new Color32(141, 85, 36, 255), new Color32(92, 56, 32, 255),
        };

        /// <summary>Coach bust ~40x56: cap or bare head, team polo, headset. Do not modify the returned canvas.</summary>
        public static PixelCanvas Coach(Team team, int skinTone, int seed, int role)
        {
            string key = "c" + team.Id + "_" + team.PrimaryColor + "_" + skinTone + "_" + seed + "_" + role;
            if (cache.TryGetValue(key, out var hit)) return hit;
            var rng = new System.Random(seed);
            var c = new PixelCanvas(40, 56, new Color32(0, 0, 0, 0));
            Color32 skin = Skins[Math.Abs(skinTone) % Skins.Length];
            Color32 skinD = Shade(skin, 0.78f);
            Color32 prim = Uniforms.Hex(team.PrimaryColor), sec = Uniforms.Hex(team.SecondaryColor);
            Color32 primD = Shade(prim, 0.7f), ol = new Color32(16, 14, 14, 255);
            Color32 hair = rng.Next(4) == 0 ? new Color32(200, 200, 196, 255) : rng.Next(2) == 0 ? new Color32(40, 28, 20, 255) : new Color32(90, 62, 36, 255);
            bool cap = rng.Next(3) != 0;
            bool glasses = rng.Next(4) == 0;

            // helper: y from top
            void P(int x, int y, Color32 col) => c.Set(x, 55 - y, col);
            void R(int x, int y, int w, int h, Color32 col) { for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) P(xx, yy, col); }

            // shoulders / polo
            R(4, 38, 32, 18, prim);
            R(3, 40, 1, 16, ol); R(36, 40, 1, 16, ol); R(4, 37, 32, 1, ol);
            R(4, 50, 32, 6, primD);
            R(15, 37, 10, 4, sec);           // collar
            R(17, 41, 6, 1, sec);
            R(19, 42, 2, 5, Shade(prim, 0.85f)); // placket
            R(27, 43, 4, 3, sec);            // chest logo
            // neck
            R(16, 33, 8, 5, skinD);
            // head
            R(12, 13, 16, 21, skin);
            R(11, 15, 1, 17, ol); R(28, 15, 1, 17, ol); R(13, 34, 14, 1, ol); R(12, 33, 1, 1, ol); R(27, 33, 1, 1, ol);
            R(10, 21, 2, 5, skinD); R(28, 21, 2, 5, skinD);     // ears
            // face
            R(15, 22, 3, 2, ol); R(22, 22, 3, 2, ol);           // eyes
            R(15, 20, 3, 1, Shade(hair, 0.8f)); R(22, 20, 3, 1, Shade(hair, 0.8f));
            if (glasses) { R(14, 21, 5, 4, new Color32(30, 30, 34, 255)); R(21, 21, 5, 4, new Color32(30, 30, 34, 255)); R(19, 22, 2, 1, ol); R(15, 22, 3, 2, new Color32(120, 150, 170, 255)); R(22, 22, 3, 2, new Color32(120, 150, 170, 255)); }
            R(19, 25, 2, 3, skinD);                              // nose
            R(17, 30, 6, 1, Shade(skin, 0.55f));                 // mouth
            if (rng.Next(3) == 0) R(14, 28, 12, 5, Shade(hair, 0.9f)); // beard
            if (cap)
            {
                R(11, 8, 18, 8, prim); R(11, 7, 18, 1, ol); R(10, 8, 1, 8, ol); R(29, 8, 1, 8, ol);
                R(10, 15, 22, 2, primD); R(10, 17, 22, 1, ol);   // brim (facing slightly right)
                R(18, 10, 4, 3, sec);                            // cap logo
            }
            else
            {
                R(12, 10, 16, 5, hair); R(11, 12, 1, 6, hair); R(28, 12, 1, 6, hair); R(12, 9, 16, 1, ol);
            }
            // headset: band over the head, ear cup, mic boom
            R(9, 18, 3, 7, new Color32(30, 30, 34, 255));
            R(9, 14, 2, 4, new Color32(30, 30, 34, 255));
            R(12, 27, 1, 1, new Color32(30, 30, 34, 255)); R(13, 28, 3, 1, new Color32(30, 30, 34, 255)); R(16, 29, 1, 1, new Color32(60, 60, 64, 255));
            cache[key] = c;
            return c;
        }

        /// <summary>Mascot art: the team emblem (mascot costumes come later). Do not modify.</summary>
        public static PixelCanvas Mascot(Team team) => TeamArt.Emblem(team);

        static Color32 Shade(Color32 c, float f) => new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
    }
}
