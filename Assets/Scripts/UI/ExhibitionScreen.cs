using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Exhibition Game team-select screen (480x270 pixel UI).
    /// Left/Right switches focus between AWAY and HOME; Up/Down changes the focused team;
    /// PagePrev/PageNext (L1/R1) moves the P1 controller marker; Action (Square) picks random teams;
    /// Action2 (Triangle) opens the focused team's roster; Confirm (Cross) launches the loading screen.
    /// </summary>
    public class ExhibitionScreen : UiScreen
    {
        static string lastAwayId;
        static string lastHomeId;
        static bool lastUserIsHome;

        static League fallbackLeague;

        static readonly System.Random rng = new System.Random();
        float randomized;
        readonly MenuInput fallbackInput = new MenuInput();

        List<Team> teams = new List<Team>();
        int awayIndex;
        int homeIndex = 1;
        bool focusHome;
        bool userIsHome;

        float animTime;
        float markerT; // 0 = away, 1 = home

        readonly float[] awayBars = new float[4];
        readonly float[] homeBars = new float[4];
        readonly float[] awayTargets = new float[4];
        readonly float[] homeTargets = new float[4];

        MenuInput lastInput;

        static readonly string[] RatingLabels = { "OVERALL", "OFFENSE", "DEFENSE", "SPECIAL" };

        static readonly Color32 BarLit = new Color32(116, 214, 72, 255);
        static readonly Color32 BarLitHi = new Color32(174, 244, 126, 255);
        static readonly Color32 BarDim = new Color32(58, 74, 54, 255);
        static readonly Color32 BarOutline = new Color32(14, 18, 16, 255);
        static readonly Color32 ArrowBright = new Color32(116, 224, 78, 255);
        static readonly Color32 BadgeBlue = new Color32(28, 126, 224, 255);
        static readonly Color32 BadgeBlueHi = new Color32(84, 174, 252, 255);
        static readonly Color32 BadgeBlueDark = new Color32(14, 58, 124, 255);

        public ExhibitionScreen()
        {
            LoadTeams();
        }

        public override void OnEnter()
        {
            LoadTeams();
            animTime = 0f;
            markerT = userIsHome ? 1f : 0f;
            RefreshTargets(snap: true);
        }

        void LoadTeams()
        {
            League league = GameSession.League;
            if (league == null || league.Teams == null || league.Teams.Count < 2)
            {
                if (fallbackLeague == null) fallbackLeague = LeagueGenerator.CreateDefault(42);
                league = fallbackLeague;
            }
            teams = league.Teams;

            int a = FindIndex(lastAwayId);
            int h = FindIndex(lastHomeId);
            if (a < 0) a = 0;
            bool fresh = h < 0;
            if (fresh)
            {
                // first visit: the favorite team (last team the player picked, kept in the league save) plays at home
                int userIdx = FindIndex(league.UserTeamId);
                h = (userIdx >= 0 && userIdx != a) ? userIdx : (a == 0 ? 1 : 0);
                if (userIdx >= 0) lastUserIsHome = true;
            }
            if (a == h && teams.Count > 1) h = (a + 1) % teams.Count;

            awayIndex = a;
            homeIndex = h;
            userIsHome = lastUserIsHome;
            markerT = userIsHome ? 1f : 0f;
            RefreshTargets(snap: true);
        }

        int FindIndex(string teamId)
        {
            if (string.IsNullOrEmpty(teamId) || teams == null) return -1;
            for (int i = 0; i < teams.Count; i++)
                if (teams[i].Id == teamId) return i;
            return -1;
        }

        public override void Tick(MenuInput input, float dt)
        {
            lastInput = input;
            animTime += dt;
            randomized = Math.Max(0, randomized - dt);

            if (teams == null || teams.Count < 2) LoadTeams();

            if (input.Back)
            {
                SaveSelection();
                if (Host != null) Host.Pop();
                return;
            }

            if (input.Confirm)
            {
                SaveSelection();
                Team away = teams[awayIndex];
                Team home = teams[homeIndex];
                MatchSetup.Begin(away, home, userIsHome);
                if (Host != null) Host.Push(new LoadingScreen(SceneNames.Field));
                return;
            }

            if (input.Left) focusHome = false;
            if (input.Right) focusHome = true;

            if (input.Up) StepFocusedTeam(-1);
            if (input.Down) StepFocusedTeam(1);

            if (input.PagePrev)
            {
                userIsHome = false;
                SaveSelection();
            }
            if (input.PageNext)
            {
                userIsHome = true;
                SaveSelection();
            }

            if (input.Action)
            {
                RandomizeMatchup();
            }

            if (input.Action2)
            {
                SaveSelection();
                Team focused = focusHome ? teams[homeIndex] : teams[awayIndex];
                if (Host != null)
                {
                    var rs = new RosterScreen(focused);
                    rs.AllowTeamChange = false;
                    Host.Push(rs);
                }
                return;
            }

            // Animate rating bars and controller marker smoothly.
            float barSpeed = 14f * dt;
            for (int i = 0; i < 4; i++)
            {
                awayBars[i] = MoveToward(awayBars[i], awayTargets[i], barSpeed);
                homeBars[i] = MoveToward(homeBars[i], homeTargets[i], barSpeed);
            }
            float targetMarker = userIsHome ? 1f : 0f;
            markerT = MoveToward(markerT, targetMarker, 8f * dt);
        }

        void StepFocusedTeam(int delta)
        {
            int count = teams.Count;
            if (count < 2) return;
            if (focusHome)
            {
                int next = (homeIndex + delta + count) % count;
                if (next == awayIndex) next = (next + delta + count) % count;
                homeIndex = next;
            }
            else
            {
                int next = (awayIndex + delta + count) % count;
                if (next == homeIndex) next = (next + delta + count) % count;
                awayIndex = next;
            }
            SaveSelection();
            RefreshTargets(snap: false);
        }

        void RandomizeMatchup()
        {
            int count = teams.Count;
            if (count < 2) return;
            // Draw without replacement and change both columns, even on a fresh visit.
            int a = rng.Next(count-1);
            if (a >= awayIndex) a++;
            int h = rng.Next(count - (a==homeIndex ? 1 : 2));
            if (h >= Math.Min(a,homeIndex)) h++;
            if (a!=homeIndex && h >= Math.Max(a,homeIndex)) h++;
            awayIndex = a;
            homeIndex = h;
            randomized = 1.5f;
            SaveSelection();
            RefreshTargets(snap: false);
        }

        void SaveSelection()
        {
            if (teams == null || teams.Count < 2) return;
            lastAwayId = teams[awayIndex].Id;
            lastHomeId = teams[homeIndex].Id;
            lastUserIsHome = userIsHome;
            // remember the player's team as the favorite (saved with the league on the next autosave)
            var league = GameSession.League;
            if (league != null) league.UserTeamId = userIsHome ? lastHomeId : lastAwayId;
        }

        void RefreshTargets(bool snap)
        {
            if (teams == null || teams.Count < 2) return;
            Team away = teams[awayIndex];
            Team home = teams[homeIndex];

            awayTargets[0] = RatingToSegments(away.TeamOverall());
            awayTargets[1] = RatingToSegments(away.OffenseOverall());
            awayTargets[2] = RatingToSegments(away.DefenseOverall());
            awayTargets[3] = RatingToSegments(away.SpecialOverall());

            homeTargets[0] = RatingToSegments(home.TeamOverall());
            homeTargets[1] = RatingToSegments(home.OffenseOverall());
            homeTargets[2] = RatingToSegments(home.DefenseOverall());
            homeTargets[3] = RatingToSegments(home.SpecialOverall());

            if (snap)
            {
                for (int i = 0; i < 4; i++)
                {
                    awayBars[i] = awayTargets[i];
                    homeBars[i] = homeTargets[i];
                }
            }
        }

        static int RatingToSegments(int rating)
        {
            if (rating >= 80) return 5;
            if (rating >= 77) return 4;
            if (rating >= 74) return 3;
            if (rating >= 71) return 2;
            return 1;
        }

        static float MoveToward(float current, float target, float maxDelta)
        {
            if (Mathf.Abs(target - current) <= maxDelta) return target;
            return current + (target > current ? maxDelta : -maxDelta);
        }

        public override void Draw(PixelUI ui)
        {
            if (teams == null || teams.Count < 2) LoadTeams();
            Team away = teams[awayIndex];
            Team home = teams[homeIndex];
            MenuInput activeInput = lastInput ?? (Host != null ? Host.Input : fallbackInput);

            UiTheme.Backdrop(ui);
            UiTheme.TitleBar(ui, randomized>0 ? "NEW MATCHUP: " + away.Id + " AT " + home.Id : "EXHIBITION GAME");

            // Upper dark stage behind team logos and ratings
            ui.GradientV(0, 24, PixelUI.W, 108, new Color32(18, 21, 27, 255), new Color32(10, 12, 16, 255));

            // Subtle column highlight behind focused side
            int focusX = focusHome ? 306 : 4;
            ui.Blend(focusX, 26, 170, 104, new Color32(255, 255, 255, 10));

            // Team columns (name plate, emblem, AWAY/HOME, optional record)
            DrawTeamColumn(ui, away, isHome: false, focused: !focusHome);
            DrawTeamColumn(ui, home, isHome: true, focused: focusHome);

            // Center 4-row ratings comparison
            DrawCenterRatings(ui);

            // Spotlighted lower player showcase band
            DrawSpotlightBand(ui, away, home, activeInput);

            // Bottom prompt bar (concise labels so left prompts never collide with right-aligned Confirm)
            ui.Footer(activeInput,
                "Back", "back",
                "Action2", "roster",
                "Action", "random",
                "PagePrev", "",
                "PageNext", "switch side",
                "Confirm", "continue");
        }

        void DrawTeamColumn(PixelUI ui, Team team, bool isHome, bool focused)
        {
            int cx = isHome ? 388 : 92;
            int plateX = isHome ? 314 : 18;
            int plateW = 148;
            int plateY = 30;
            int plateH = 16;

            Color32 primary = Uniforms.Hex(team.PrimaryColor);
            Color32 secondary = Uniforms.Hex(team.SecondaryColor);
            Color32 trim = Uniforms.Hex(team.TrimColor);

            Color32 plateTop = focused ? ScaleColor(primary, 1.18f) : ScaleColor(primary, 0.78f);
            Color32 plateBot = focused ? ScaleColor(primary, 0.72f) : ScaleColor(primary, 0.48f);
            Color32 border = focused ? BrightenBorder(trim, secondary) : new Color32(86, 94, 108, 255);

            // Team name plate
            ui.GradientV(plateX, plateY, plateW, plateH, plateTop, plateBot);
            ui.Frame(plateX, plateY, plateW, plateH, border, 1);
            if (focused)
            {
                // Crisp outer highlight on top edge
                ui.Fill(plateX + 1, plateY + 1, plateW - 2, 1, new Color32(255, 255, 255, 70));
            }

            // Small helmet neatly inside the left edge of the plate
            PixelCanvas helmet = TeamArt.HelmetSmall(team, facingRight: !isHome);
            int helmetX = plateX + 2;
            int helmetY = plateY + (plateH - helmet.Height) / 2;
            ui.Sprite(helmet, helmetX, helmetY, 1, false, focused ? (byte)255 : (byte)205);

            // Team name inside plate (right of helmet)
            int textLeft = helmetX + helmet.Width + 2;
            int textAvail = (plateX + plateW - 4) - textLeft;
            int textCenterX = textLeft + textAvail / 2;
            DrawFittedTeamName(ui, team, textCenterX, plateY, plateH, textAvail, focused);

            // Focused column up/down arrows
            if (focused)
            {
                int arrowX = isHome ? 466 : 5;
                int bob = Mathf.RoundToInt(Mathf.Sin(animTime * 6f));
                DrawArrowUp(ui, arrowX, 34 - Math.Max(0, bob), ArrowBright);
                DrawArrowDown(ui, arrowX, 114 + Math.Max(0, bob), ArrowBright);
            }

            // Team emblem centered below plate
            PixelCanvas emblem = TeamArt.Emblem(team);
            int embX = cx - emblem.Width / 2;
            int embY = 51 + (52 - emblem.Height) / 2;
            ui.Sprite(emblem, embX, embY, 1, false, focused ? (byte)255 : (byte)190);

            // AWAY / HOME label
            string sideLabel = isHome ? "HOME" : "AWAY";
            Color32 labelCol = focused ? UiTheme.Text : UiTheme.TextDim;
            ui.TextShadow(sideLabel, cx, 106, labelCol, UiTheme.Black, PixFont.Title, Align.Center);

            // Show record only if team has played games
            if (!string.IsNullOrEmpty(team.Record) && (team.Wins + team.Losses + team.Ties) > 0)
            {
                ui.Text(team.Record, cx, 123, focused ? UiTheme.Accent : UiTheme.TextDim, PixFont.Small, Align.Center);
            }
        }

        static void DrawFittedTeamName(PixelUI ui, Team team, int centerX, int plateY, int plateH, int maxW, bool focused)
        {
            string full = (team.City + " " + team.Nickname).ToUpperInvariant();
            string shortName = (team.Id + " " + team.Nickname).ToUpperInvariant();

            string chosen;
            PixFont font;

            // Prefer bold Body font (FullName if it fits, else "ID NICKNAME" like the reference),
            // only dropping to Small if even the abbreviated name is too wide.
            if (PixelUI.Measure(full, PixFont.Body) <= maxW)
            {
                chosen = full;
                font = PixFont.Body;
            }
            else if (PixelUI.Measure(shortName, PixFont.Body) <= maxW)
            {
                chosen = shortName;
                font = PixFont.Body;
            }
            else if (PixelUI.Measure(full, PixFont.Small) <= maxW)
            {
                chosen = full;
                font = PixFont.Small;
            }
            else
            {
                chosen = PixelUI.Fit(shortName, maxW, PixFont.Small);
                font = PixFont.Small;
            }

            int ch = PixelUI.CapHeight(font);
            int ty = plateY + (plateH - ch) / 2;
            Color32 col = focused ? UiTheme.Text : new Color32(204, 210, 220, 255);
            ui.TextShadow(chosen, centerX, ty, col, UiTheme.Black, font, Align.Center);
        }

        void DrawCenterRatings(PixelUI ui)
        {
            const int segCount = 5;
            const int segW = 5;
            const int segH = 14;
            const int segGap = 2;
            int totalBarW = segCount * segW + (segCount - 1) * segGap; // 33 px

            int awayBarLeft = 204 - totalBarW; // 171..204
            int homeBarLeft = 276;             // 276..309

            for (int r = 0; r < 4; r++)
            {
                int rowY = 36 + r * 23;
                int labelH = PixelUI.CapHeight(PixFont.Body);
                int labelY = rowY + (segH - labelH) / 2;

                // Center rating label
                ui.TextShadow(RatingLabels[r], 240, labelY, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Center);

                // AWAY 5-segment bar (fills inward from right to left, matching reference symmetry)
                int awayLit = Mathf.Clamp(Mathf.RoundToInt(awayBars[r]), 0, segCount);
                for (int s = 0; s < segCount; s++)
                {
                    int sx = awayBarLeft + s * (segW + segGap);
                    int inwardIdx = (segCount - 1) - s; // 0 = rightmost (closest to label)
                    bool lit = inwardIdx < awayLit;
                    DrawRatingSegment(ui, sx, rowY, segW, segH, lit, !focusHome);
                }

                // HOME 5-segment bar (fills inward from left to right, matching reference symmetry)
                int homeLit = Mathf.Clamp(Mathf.RoundToInt(homeBars[r]), 0, segCount);
                for (int s = 0; s < segCount; s++)
                {
                    int sx = homeBarLeft + s * (segW + segGap);
                    bool lit = s < homeLit;
                    DrawRatingSegment(ui, sx, rowY, segW, segH, lit, focusHome);
                }
            }
        }

        static void DrawRatingSegment(PixelUI ui, int x, int y, int w, int h, bool lit, bool sideFocused)
        {
            ui.Fill(x - 1, y - 1, w + 2, h + 2, BarOutline);
            if (lit)
            {
                Color32 main = sideFocused ? BarLit : ScaleColor(BarLit, 0.85f);
                Color32 hi = sideFocused ? BarLitHi : ScaleColor(BarLitHi, 0.85f);
                ui.Fill(x, y, w, h, main);
                ui.Fill(x, y, w, 2, hi);
                ui.Fill(x, y + h - 2, w, 2, ScaleColor(main, 0.72f));
            }
            else
            {
                ui.Fill(x, y, w, h, BarDim);
                ui.Fill(x, y + h - 2, w, 2, ScaleColor(BarDim, 0.75f));
            }
        }

        void DrawSpotlightBand(PixelUI ui, Team away, Team home, MenuInput activeInput)
        {
            const int bandTop = 132;
            const int bandH = 112; // 132..244

            // Metallic top trim
            ui.Fill(0, bandTop, PixelUI.W, 1, new Color32(42, 46, 54, 255));
            ui.Fill(0, bandTop + 1, PixelUI.W, 1, new Color32(150, 158, 170, 255));
            ui.Fill(0, bandTop + 2, PixelUI.W, 1, new Color32(84, 90, 102, 255));

            // Studio backdrop gradient (vertical) + smooth horizontal spotlight falloff (no hard seams)
            ui.GradientV(0, bandTop + 3, PixelUI.W, 85, new Color32(48, 52, 60, 255), new Color32(90, 96, 108, 255));
            ui.GradientV(0, bandTop + 88, PixelUI.W, 24, new Color32(124, 130, 142, 255), new Color32(42, 46, 54, 255));

            // Smooth horizontal center spotlight + edge vignette via GradientH
            ui.GradientH(0, bandTop + 3, 240, bandH - 3, new Color32(0, 0, 0, 72), new Color32(255, 255, 255, 34));
            ui.GradientH(240, bandTop + 3, 240, bandH - 3, new Color32(255, 255, 255, 34), new Color32(0, 0, 0, 72));

            // Soft ground shadows under players
            DrawFloorShadow(ui, 106, 232, 30, 6);
            DrawFloorShadow(ui, 374, 232, 30, 6);

            // Pick featured star player for each team (number + skin tone)
            PickShowcasePlayer(away, out int awayNum, out int awaySkin);
            PickShowcasePlayer(home, out int homeNum, out int homeSkin);

            PixelCanvas awayPortrait = TeamArt.Portrait(away, home: false, awayNum, awaySkin);
            PixelCanvas homePortrait = TeamArt.Portrait(home, home: true, homeNum, homeSkin);

            int awayBob = Mathf.RoundToInt(Mathf.Sin(animTime * 3.4f) * 1.2f);
            int homeBob = Mathf.RoundToInt(Mathf.Sin(animTime * 3.4f + 1.6f) * 1.2f);

            int awayPx = 106 - awayPortrait.Width / 2;
            int awayPy = 234 - awayPortrait.Height + awayBob;
            int homePx = 374 - homePortrait.Width / 2;
            int homePy = 234 - homePortrait.Height + homeBob;

            ui.Sprite(awayPortrait, awayPx, awayPy, 1, false, 255);
            ui.Sprite(homePortrait, homePx, homePy, 1, false, 255);

            // Controller P1 marker sliding between AWAY (168) and HOME (312)
            int markerX = Mathf.RoundToInt(Mathf.Lerp(168f, 312f, SmoothStep(markerT)));
            int markerY = 182;
            DrawControllerMarker(ui, markerX, markerY, userIsHome);

            // Grey CPU badge matching the P1 badge size/style on the non-user side
            int cpuX = userIsHome ? 168 : 312;
            DrawCpuBadge(ui, cpuX, markerY);

            // Bottom rim of band
            ui.Fill(0, bandTop + bandH - 1, PixelUI.W, 1, new Color32(18, 20, 26, 255));
        }

        void DrawCpuBadge(PixelUI ui, int cx, int cy)
        {
            Color32 rim = new Color32(42, 46, 54, 255);
            Color32 body = new Color32(84, 90, 102, 255);
            Color32 hi = new Color32(124, 132, 146, 255);

            ui.Fill(cx - 8, cy - 9, 16, 18, rim);
            ui.Fill(cx - 9, cy - 8, 18, 16, rim);
            ui.Fill(cx - 7, cy - 8, 14, 16, body);
            ui.Fill(cx - 8, cy - 7, 16, 14, body);
            ui.Fill(cx - 6, cy - 7, 12, 3, hi);

            int ch = PixelUI.CapHeight(PixFont.Small);
            ui.TextShadow("CPU", cx, cy - ch / 2, UiTheme.Text, rim, PixFont.Small, Align.Center);
        }

        void DrawControllerMarker(PixelUI ui, int cx, int cy, bool pointingRight)
        {
            // Circular blue pixel badge (18x18) with "1" inside
            ui.Fill(cx - 8, cy - 9, 16, 18, BadgeBlueDark);
            ui.Fill(cx - 9, cy - 8, 18, 16, BadgeBlueDark);
            ui.Fill(cx - 7, cy - 8, 14, 16, BadgeBlue);
            ui.Fill(cx - 8, cy - 7, 16, 14, BadgeBlue);
            ui.Fill(cx - 6, cy - 7, 12, 3, BadgeBlueHi);

            int ch = PixelUI.CapHeight(PixFont.Body);
            ui.TextShadow("1", cx, cy - ch / 2, UiTheme.Text, BadgeBlueDark, PixFont.Body, Align.Center);

            // Small green directional arrow pointing toward the controlled player
            int pulse = Mathf.RoundToInt(Mathf.Sin(animTime * 6f));
            if (pointingRight)
            {
                DrawArrowRight(ui, cx + 13 + Math.Max(0, pulse), cy - 3, ArrowBright);
            }
            else
            {
                DrawArrowLeft(ui, cx - 18 - Math.Max(0, pulse), cy - 3, ArrowBright);
            }
        }

        static void DrawFloorShadow(PixelUI ui, int cx, int cy, int rx, int ry)
        {
            // Three concentric alpha-blended ellipses for a soft feathered studio floor shadow
            DrawAlphaEllipse(ui, cx, cy, rx, ry, new Color32(0, 0, 0, 38));
            DrawAlphaEllipse(ui, cx, cy, (rx * 4) / 5, Math.Max(2, (ry * 4) / 5), new Color32(0, 0, 0, 56));
            DrawAlphaEllipse(ui, cx, cy, (rx * 3) / 5, Math.Max(1, (ry * 3) / 5), new Color32(0, 0, 0, 72));
        }

        static void DrawAlphaEllipse(PixelUI ui, int cx, int cy, int rx, int ry, Color32 c)
        {
            if (rx <= 0 || ry <= 0) return;
            for (int dy = -ry; dy <= ry; dy++)
            {
                float ny = dy / (float)ry;
                float inside = 1f - ny * ny;
                if (inside < 0f) continue;
                int halfW = Mathf.RoundToInt(rx * Mathf.Sqrt(inside));
                if (halfW > 0) ui.Blend(cx - halfW, cy + dy, halfW * 2, 1, c);
            }
        }

        static void PickShowcasePlayer(Team team, out int number, out int skinTone)
        {
            number = 12;
            skinTone = 2;
            if (team == null || team.Roster == null || team.Roster.Count == 0) return;

            Player best = team.Roster[0];
            for (int i = 1; i < team.Roster.Count; i++)
            {
                Player p = team.Roster[i];
                if (p.Overall > best.Overall) best = p;
            }
            number = best.Number;
            skinTone = best.SkinTone;
        }

        static void DrawArrowUp(PixelUI ui, int x, int y, Color32 c)
        {
            for (int row = 0; row < 5; row++)
                ui.Fill(x + 4 - row, y + row, row * 2 + 1, 1, c);
        }

        static void DrawArrowDown(PixelUI ui, int x, int y, Color32 c)
        {
            for (int row = 0; row < 5; row++)
                ui.Fill(x + row, y + row, (4 - row) * 2 + 1, 1, c);
        }

        static void DrawArrowLeft(PixelUI ui, int x, int y, Color32 c)
        {
            for (int col = 0; col < 4; col++)
                ui.Fill(x + col, y + (3 - col), 1, col * 2 + 1, c);
        }

        static void DrawArrowRight(PixelUI ui, int x, int y, Color32 c)
        {
            for (int col = 0; col < 4; col++)
                ui.Fill(x + col, y + col, 1, (3 - col) * 2 + 1, c);
        }

        static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static Color32 ScaleColor(Color32 c, float s)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * s), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * s), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * s), 0, 255),
                c.a);
        }

        static Color32 BrightenBorder(Color32 trim, Color32 secondary)
        {
            int lum = (trim.r * 3 + trim.g * 6 + trim.b) / 10;
            return lum > 90 ? trim : secondary;
        }
    }
}
