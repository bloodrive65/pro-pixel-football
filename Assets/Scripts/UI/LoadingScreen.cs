using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProPixelFootball
{
    /// <summary>
    /// Broadcast-style player ratings loading screen (480x270 pixel UI).
    /// Cycles through key position groups from MatchSetup.UserTeam and CpuTeam (or a neutral
    /// practice roster when MatchSetup.Active is false), showing color-coded ratings and
    /// short definitions while asynchronously loading the target scene.
    /// </summary>
    public class LoadingScreen : UiScreen
    {
        const float MinHoldSeconds = 5.0f;
        const float GroupCycleSeconds = 3.5f;
        const float EarlyConfirmDelay = 0.5f;

        static League fallbackLeague;

        readonly string sceneName;
        readonly MenuInput fallbackInput = new MenuInput();

        readonly List<GroupSlide> slides = new List<GroupSlide>();
        int slideIndex;
        float elapsed;
        float slideTimer;

        AsyncOperation loadOp;
        bool activated;
        bool previewReady; // optional sandbox preview override

        MenuInput lastInput;

        static readonly Color32 HeaderGold = new Color32(244, 178, 56, 255);
        static readonly Color32 HighlightRowFill = new Color32(66, 126, 48, 145);
        static readonly Color32 FootballLeather = new Color32(158, 72, 34, 255);
        static readonly Color32 FootballShade = new Color32(104, 42, 18, 255);

        struct StatCol
        {
            public string Code;
            public string FullName;
            public string Definition;
            public Func<Player, int> Getter;

            public StatCol(string code, string fullName, string definition, Func<Player, int> getter)
            {
                Code = code;
                FullName = fullName;
                Definition = definition;
                Getter = getter;
            }
        }

        class GroupSlide
        {
            public Team Team;
            public string GroupTitle;
            public bool IsHomeTeam;
            public bool IsPractice;
            public List<Player> Players = new List<Player>();
            public StatCol[] Columns;
        }

        static readonly StatCol ColOvr = new StatCol("OVR", "OVERALL", "Combined player rating for this position.", p => p.Overall);
        static readonly StatCol ColSpd = new StatCol("SPD", "SPEED", "Top running speed and open-field burst.", p => p.Speed);
        static readonly StatCol ColStr = new StatCol("STR", "STRENGTH", "Power on blocks, tackles, and stiff arms.", p => p.Strength);
        static readonly StatCol ColAgi = new StatCol("AGI", "AGILITY", "Cutting sharpness, elusiveness, and recovery.", p => p.Agility);
        static readonly StatCol ColAwr = new StatCol("AWR", "AWARENESS", "Play recognition, vision, and reaction speed.", p => p.Awareness);
        static readonly StatCol ColThp = new StatCol("THP", "THROW POWER", "Maximum pass distance and ball velocity.", p => p.ThrowPower);
        static readonly StatCol ColTha = new StatCol("THA", "THROW ACCURACY", "Pass placement accuracy on all routes.", p => p.ThrowAccuracy);
        static readonly StatCol ColCat = new StatCol("CAT", "CATCHING", "Hands reliability on contested catches.", p => p.Catching);
        static readonly StatCol ColCar = new StatCol("CAR", "CARRYING", "Ball security and resistance to fumbles.", p => p.Carrying);
        static readonly StatCol ColBlk = new StatCol("BLK", "BLOCKING", "Pass protection and run-lane sealing.", p => p.Blocking);
        static readonly StatCol ColTak = new StatCol("TAK", "TACKLING", "Ability to bring ball carriers down cleanly.", p => p.Tackling);
        static readonly StatCol ColCov = new StatCol("COV", "COVERAGE", "Staying with receivers and breaking up passes.", p => p.Coverage);
        static readonly StatCol ColKpw = new StatCol("KPW", "KICK POWER", "Maximum field goal and punt distance.", p => p.KickPower);
        static readonly StatCol ColKac = new StatCol("KAC", "KICK ACCURACY", "Precision on field goals and directional punts.", p => p.KickAccuracy);

        public LoadingScreen(string sceneName)
        {
            this.sceneName = string.IsNullOrEmpty(sceneName) ? SceneNames.Field : sceneName;
            BuildSlides();
        }

        /// <summary>Allows sandbox preview tools to inspect the ready-to-continue state.</summary>
        public void SetPreviewState(int groupIdx, float timeSeconds, bool ready)
        {
            if (slides.Count > 0) slideIndex = ((groupIdx % slides.Count) + slides.Count) % slides.Count;
            elapsed = timeSeconds;
            previewReady = ready;
        }

        public override void OnEnter()
        {
            elapsed = 0f;
            slideTimer = 0f;
            slideIndex = 0;
            activated = false;
            BuildSlides();

            if (Host != null)
            {
                loadOp = SceneManager.LoadSceneAsync(sceneName);
                if (loadOp != null) loadOp.allowSceneActivation = false;
            }
        }

        void BuildSlides()
        {
            slides.Clear();

            Team userTeam;
            Team cpuTeam;
            bool userIsHome = true;
            bool isPractice = !MatchSetup.Active;

            if (MatchSetup.Active && MatchSetup.Home != null && MatchSetup.Away != null)
            {
                userTeam = MatchSetup.UserTeam;
                cpuTeam = MatchSetup.CpuTeam;
                userIsHome = MatchSetup.UserIsHome;
            }
            else
            {
                League league = GameSession.League;
                if (league == null || league.Teams == null || league.Teams.Count < 2)
                {
                    if (fallbackLeague == null) fallbackLeague = LeagueGenerator.CreateDefault(7);
                    league = fallbackLeague;
                }
                userTeam = league.FindTeam(league.UserTeamId) ?? league.Teams[0];
                cpuTeam = league.Teams[0] == userTeam ? league.Teams[1] : league.Teams[0];
                userIsHome = true;
            }

            AddSlide(userTeam, "QUARTERBACKS", userIsHome, isPractice,
                new[] { "QB" }, 3,
                new[] { ColOvr, ColThp, ColTha, ColAwr, ColSpd, ColAgi });

            AddSlide(userTeam, "RUNNING BACKS", userIsHome, isPractice,
                new[] { "RB" }, 4,
                new[] { ColOvr, ColSpd, ColAgi, ColCar, ColStr, ColCat });

            AddSlide(userTeam, "RECEIVERS", userIsHome, isPractice,
                new[] { "WR", "TE" }, 4,
                new[] { ColOvr, ColSpd, ColCat, ColAgi, ColAwr, ColBlk });

            AddSlide(cpuTeam, isPractice ? "DEFENSE" : "OPPONENT DEFENSE", !userIsHome, isPractice,
                new[] { "DL", "LB", "CB", "S" }, 4,
                new[] { ColOvr, ColTak, ColCov, ColSpd, ColStr, ColAwr });

            AddSlide(userTeam, "SPECIAL TEAMS", userIsHome, isPractice,
                new[] { "K", "P" }, 3,
                new[] { ColOvr, ColKpw, ColKac, ColAwr, ColSpd, ColStr });
        }

        void AddSlide(Team team, string title, bool isHome, bool isPractice, string[] positions, int maxRows, StatCol[] cols)
        {
            if (team == null || team.Roster == null) return;
            var matched = new List<Player>();
            for (int i = 0; i < team.Roster.Count; i++)
            {
                Player p = team.Roster[i];
                for (int j = 0; j < positions.Length; j++)
                {
                    if (p.Position == positions[j])
                    {
                        matched.Add(p);
                        break;
                    }
                }
            }
            matched.Sort((a, b) => b.Overall.CompareTo(a.Overall));
            if (matched.Count > maxRows) matched.RemoveRange(maxRows, matched.Count - maxRows);
            if (matched.Count == 0) return;

            slides.Add(new GroupSlide
            {
                Team = team,
                GroupTitle = title,
                IsHomeTeam = isHome,
                IsPractice = isPractice,
                Players = matched,
                Columns = cols,
            });
        }

        bool IsSceneReady => Host != null ? (loadOp != null && loadOp.progress >= 0.9f) : previewReady;

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            elapsed += dt;
            slideTimer += dt;

            if (slides.Count > 1)
            {
                if (input.Right || input.PageNext)
                {
                    slideIndex = (slideIndex + 1) % slides.Count;
                    slideTimer = 0f;
                }
                else if (input.Left || input.PagePrev)
                {
                    slideIndex = (slideIndex - 1 + slides.Count) % slides.Count;
                    slideTimer = 0f;
                }
                else if (slideTimer >= GroupCycleSeconds)
                {
                    slideTimer = 0f;
                    slideIndex = (slideIndex + 1) % slides.Count;
                }
            }

            if (Host != null && loadOp == null && !activated && elapsed >= MinHoldSeconds)
            {
                // async load could not start: fall back to a plain load so the player never gets stuck here
                activated = true;
                UiHost.LoadScene(sceneName);
            }

            if (Host != null && loadOp != null && !activated)
            {
                bool ready = loadOp.progress >= 0.9f;
                if (ready && (elapsed >= MinHoldSeconds || (input.Confirm && elapsed >= EarlyConfirmDelay)))
                {
                    activated = true;
                    loadOp.allowSceneActivation = true;
                }
            }
        }

        public override void Draw(PixelUI ui)
        {
            if (slides.Count == 0) BuildSlides();
            GroupSlide slide = slides[slideIndex];
            MenuInput activeInput = lastInput ?? (Host != null ? Host.Input : fallbackInput);

            // Dark dramatic backdrop
            UiTheme.Backdrop(ui);
            ui.GradientV(0, 0, PixelUI.W, PixelUI.H, new Color32(10, 12, 18, 255), new Color32(16, 18, 24, 255));

            // Faint big player art centered behind the screen
            DrawBackgroundShowcase(ui, slide);

            // Top title
            ui.TextShadow("RATINGS", 240, 5, UiTheme.Text, UiTheme.Black, PixFont.Title, Align.Center);

            // Team & position group header bar
            DrawTeamBanner(ui, slide);

            // Framed ratings table
            DrawRatingsTable(ui, slide);

            // Two-column rating code definitions underneath
            DrawDefinitions(ui, slide);

            // Bottom loading status & continue prompt
            DrawBottomStatus(ui, activeInput);
        }

        void DrawBackgroundShowcase(PixelUI ui, GroupSlide slide)
        {
            if (slide.Team == null || slide.Players.Count == 0) return;
            Player star = slide.Players[0];
            PixelCanvas portrait = TeamArt.Portrait(slide.Team, slide.IsHomeTeam, star.Number, star.SkinTone);
            int scale = 3;
            int w = portrait.Width * scale;
            int h = portrait.Height * scale;
            int x = (PixelUI.W - w) / 2;
            int y = (PixelUI.H - h) / 2 + 12;
            ui.Sprite(portrait, x, y, scale, false, 34);
        }

        void DrawTeamBanner(PixelUI ui, GroupSlide slide)
        {
            const int x = 16;
            const int y = 25;
            const int w = 448;
            const int h = 15;

            Color32 primary = slide.IsPractice
                ? new Color32(46, 52, 64, 255)
                : Uniforms.Hex(slide.Team.PrimaryColor);
            Color32 barTop = ScaleColor(primary, 0.92f);
            Color32 barBot = ScaleColor(primary, 0.52f);

            ui.GradientV(x, y, w, h, barTop, barBot);
            ui.Frame(x, y, w, h, new Color32(120, 128, 142, 255), 1);

            // Small helmet on left
            PixelCanvas helmet = TeamArt.HelmetSmall(slide.Team, facingRight: true);
            ui.Sprite(helmet, x + 3, y + (h - helmet.Height) / 2, 1, false, 255);

            string teamTitle = slide.IsPractice
                ? "PRACTICE SQUAD"
                : (slide.Team.City + " " + slide.Team.Nickname).ToUpperInvariant();
            int ch = PixelUI.CapHeight(PixFont.Body);
            int ty = y + (h - ch) / 2;
            // Position group title on right + slide pips
            int pipsW = slides.Count * 7;
            int groupRight = x + w - 8 - pipsW - 6;
            int groupW = ui.TextShadow(slide.GroupTitle, groupRight, ty, HeaderGold, UiTheme.Black, PixFont.Body, Align.Right);

            int teamLeft = x + helmet.Width + 7;
            int maxTeamW = Math.Max(60, (groupRight - groupW - 10) - teamLeft);
            string fittedTeam = PixelUI.Fit(teamTitle, maxTeamW, PixFont.Body);
            ui.TextShadow(fittedTeam, teamLeft, ty, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Left);

            int pipStartX = x + w - 6 - pipsW;
            int pipY = y + h / 2 - 1;
            for (int i = 0; i < slides.Count; i++)
            {
                Color32 pipCol = i == slideIndex ? HeaderGold : new Color32(90, 96, 108, 255);
                ui.Fill(pipStartX + i * 7, pipY, 4, 3, pipCol);
            }
        }

        void DrawRatingsTable(PixelUI ui, GroupSlide slide)
        {
            const int x = 16;
            const int y = 43;
            const int w = 448;
            const int h = 84;

            // Solid dark interior so background art never muddies the rating numbers
            ui.Fill(x, y, w, h, new Color32(11, 14, 20, 255));

            // Crisp outer frame
            ui.Frame(x, y, w, h, UiTheme.Text, 1);

            // Column X anchors
            const int numX = 52;       // right-aligned jersey number
            const int nameX = 62;      // left-aligned "E. ROSALES"
            const int posX = 194;      // centered position
            const int firstStatX = 236;
            const int statStep = 39;   // 236, 275, 314, 353, 392, 431 (right edge = 464)

            // Header row
            int hdrY = y + 5;
            ui.TextShadow("#", numX, hdrY, HeaderGold, UiTheme.Black, PixFont.Body, Align.Right);
            ui.TextShadow("NAME", nameX, hdrY, HeaderGold, UiTheme.Black, PixFont.Body, Align.Left);
            ui.TextShadow("POS", posX, hdrY, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Center);

            for (int c = 0; c < slide.Columns.Length; c++)
            {
                int cx = firstStatX + c * statStep;
                Color32 col = c == 0 ? HeaderGold : UiTheme.Text;
                ui.TextShadow(slide.Columns[c].Code, cx, hdrY, col, UiTheme.Black, PixFont.Body, Align.Center);
            }

            // Thin divider below header
            ui.Fill(x + 4, y + 17, w - 8, 1, new Color32(72, 78, 92, 255));

            // Player rows (up to 4)
            int rowCount = Math.Min(4, slide.Players.Count);
            for (int r = 0; r < rowCount; r++)
            {
                Player p = slide.Players[r];
                int ry = y + 21 + r * 15;

                if (r == 0)
                {
                    ui.Blend(x + 2, ry - 2, w - 4, 13, HighlightRowFill);
                    DrawMiniFootball(ui, x + 6, ry + 1);
                }

                ui.TextShadow(p.Number.ToString(), numX, ry, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Right);
                ui.TextShadow(FormatPlayerName(p), nameX, ry, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Left);
                ui.TextShadow(p.Position, posX, ry, HeaderGold, UiTheme.Black, PixFont.Body, Align.Center);

                for (int c = 0; c < slide.Columns.Length; c++)
                {
                    int val = slide.Columns[c].Getter(p);
                    int cx = firstStatX + c * statStep;
                    Color32 valCol = UiTheme.RatingColor(val);
                    ui.TextShadow(val.ToString(), cx, ry, valCol, UiTheme.Black, PixFont.Body, Align.Center);
                }
            }
        }

        void DrawDefinitions(PixelUI ui, GroupSlide slide)
        {
            const int leftX = 22;
            const int rightX = 248;
            const int colW = 210;
            const int topY = 138;
            const int rowH = 32;

            // Subtle dark scrim so definitions stay crisp over the background player portrait
            ui.Blend(16, 132, 448, 102, new Color32(8, 10, 15, 115));

            int smallH = PixelUI.LineHeight(PixFont.Small);

            for (int i = 0; i < slide.Columns.Length && i < 6; i++)
            {
                StatCol sc = slide.Columns[i];
                bool rightCol = i >= 3;
                int x = rightCol ? rightX : leftX;
                int y = topY + (i % 3) * rowH;

                // Color-headed title: FULL NAME (CODE)
                int nameW = ui.TextShadow(sc.FullName, x, y, HeaderGold, UiTheme.Black, PixFont.Small, Align.Left);
                ui.TextShadow(" (" + sc.Code + ")", x + nameW, y, UiTheme.Text, UiTheme.Black, PixFont.Small, Align.Left);

                // Concise definition line(s)
                ui.TextWrapped(sc.Definition, x, y + smallH + 2, colW, new Color32(218, 224, 234, 255), PixFont.Small, 2);
            }
        }

        void DrawBottomStatus(PixelUI ui, MenuInput activeInput)
        {
            const int bottomY = 248;

            if (IsSceneReady)
            {
                ui.Prompt(16, bottomY, activeInput, "Confirm", "continue", UiTheme.Text);
            }

            int dots = ((int)(elapsed * 2.5f)) % 3 + 1;
            string dotStr = dots == 1 ? "." : (dots == 2 ? ".." : "...");
            string targetLabel = sceneName == SceneNames.Field ? "FIELD" : "GAME";
            string status = IsSceneReady ? "FIELD READY" : ("NOW LOADING " + targetLabel + dotStr);

            Color32 statusCol = IsSceneReady ? UiTheme.Good : UiTheme.Text;
            ui.TextShadow(status, PixelUI.W - 16, bottomY, statusCol, UiTheme.Black, PixFont.Body, Align.Right);
        }

        static string FormatPlayerName(Player p)
        {
            if (p == null) return "";
            string s = p.ShortName.ToUpperInvariant();
            return PixelUI.Fit(s, 118, PixFont.Body);
        }

        static void DrawMiniFootball(PixelUI ui, int x, int y)
        {
            // 11x7 pixel football icon
            ui.Fill(x + 2, y, 7, 1, FootballLeather);
            ui.Fill(x + 1, y + 1, 9, 5, FootballLeather);
            ui.Fill(x, y + 2, 11, 3, FootballLeather);
            ui.Fill(x + 1, y + 5, 9, 1, FootballShade);
            ui.Fill(x + 2, y + 6, 7, 1, FootballShade);
            // White stripes & laces
            ui.Fill(x + 2, y + 1, 1, 5, UiTheme.Text);
            ui.Fill(x + 8, y + 1, 1, 5, UiTheme.Text);
            ui.Fill(x + 4, y + 3, 3, 1, UiTheme.Text);
            ui.Fill(x + 5, y + 2, 1, 3, UiTheme.Text);
        }

        static Color32 ScaleColor(Color32 c, float s)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * s), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * s), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * s), 0, 255),
                c.a);
        }
    }
}
