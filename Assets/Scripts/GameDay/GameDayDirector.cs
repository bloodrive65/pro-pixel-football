using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Runs the field scene. With a match set up (MatchSetup.Active):
    ///   pregame intro (camera glides from behind the bottom end zone to midfield under the matchup band)
    ///   → coin toss at midfield → opening drive (PracticePlay stand-in) with the scorebug.
    /// Without one: practice mode (same HUD and pause menu, no teams or clock).
    /// Put it on one GameObject in the field scene; it finds the camera and PracticePlay itself.
    /// </summary>
    public class GameDayDirector : MonoBehaviour
    {
        public const float IntroGlideSeconds = 8.6f;
        public const float TossGlideSeconds = 1.0f;
        public const float OpeningSpot = 45f;      // own 35 after the opening kickoff touchback (yards from the end line)
        public const float RunoffAfterPlay = 20f;  // game clock seconds that run between plays

        public enum Phase { Intro, CoinToss, Game, Practice }
        public Phase Current { get; private set; }

        FieldCameraController cam;
        PracticePlay play;
        UiHost host;
        Sprite stadium;
        CoinToss toss;
        PregameIntro intro;
        GameHud hud;
        readonly GameHudState state = new GameHudState();
        bool paused, pendingRunoff;
        bool changePossession;          // set at a touchdown / safety / turnover on downs; applied once PracticePlay is set again
        float nextSpot = OpeningSpot;   // where the new offense starts
        float playClock = -1f;
        int playsThisDrive, yardsThisDrive, playsSinceTicker, tickerTurn;
        int downAtSnap = 1;
        readonly int[] carries = new int[2], rushYards = new int[2];   // [0] = away, [1] = home

        public const float PlayClockSeconds = 40f;
        public const float TickerSeconds = 6.5f;
        public const int PlaysBetweenTickers = 3;

        void Start()
        {
            cam = FindFirstObjectByType<FieldCameraController>();
            play = FindFirstObjectByType<PracticePlay>();
            host = UiHost.Create("Game HUD", 50, true);

            if (play != null)
            {
                play.PlayStarted += OnPlayStarted;
                play.PlayEnded += OnPlayEnded;
            }

            if (MatchSetup.Active && MatchSetup.Home != null && MatchSetup.Away != null) BeginIntro();
            else BeginPractice();
        }

        void OnDestroy()
        {
            if (stadium != null) { Destroy(stadium.texture); Destroy(stadium); }
            if (play != null)
            {
                play.PlayStarted -= OnPlayStarted;
                play.PlayEnded -= OnPlayEnded;
            }
            Time.timeScale = 1f;
        }

        // ---------------- pregame ----------------

        void BeginIntro()
        {
            var field = GameObject.Find("Field")?.GetComponent<SpriteRenderer>();
            if (field != null)
            {
                var style = new FieldStyle {
                    BottomEndZone = Uniforms.Hex(MatchSetup.Home.PrimaryColor),
                    TopEndZone = Uniforms.Hex(MatchSetup.Away.PrimaryColor),
                    BottomEndZoneText = MatchSetup.Home.Nickname.ToUpperInvariant(),
                    TopEndZoneText = MatchSetup.Away.Nickname.ToUpperInvariant()
                };
                stadium = FieldPainter.PaintField(style,MatchSetup.Home).ToSprite(new Vector2(.5f,.5f),"Home turf");
                field.sprite = stadium;
            }
            Current = Phase.Intro;
            if (play != null)
            {
                play.InputEnabled = false;
                play.gameObject.SetActive(false);   // nobody lined up on the field during the intro and the toss
            }

            toss = gameObject.AddComponent<CoinToss>();
            toss.Stage();                       // the captains are already at midfield when the camera gets there

            if (cam != null)
            {
                // Start behind the bottom end zone and drift up the field to midfield.
                cam.JumpTo(FieldSpace.ToWorld(-2f, FieldSpace.FieldWidth * 0.5f));
                cam.GlideTo(CoinToss.FocusPoint, IntroGlideSeconds, FieldCameraController.Ease.InOut);
            }

            intro = new PregameIntro(MatchSetup.Away, MatchSetup.Home);
            intro.Completed = BeginCoinToss;
            host.Push(intro);
        }

        void BeginCoinToss()
        {
            if (Current != Phase.Intro) return;
            Current = Phase.CoinToss;
            if (host.Top == intro) host.Pop();
            intro = null;
            // If the intro was skipped the camera is still on its way: finish the move quickly.
            if (cam != null && (cam.Gliding || (cam.Position - CoinToss.FocusPoint).sqrMagnitude > 0.01f))
                cam.GlideTo(CoinToss.FocusPoint, TossGlideSeconds, FieldCameraController.Ease.InOut);
            toss.Begin(host, BeginGame);
        }

        void BeginGame()
        {
            Current = Phase.Game;
            if (toss != null) { Destroy(toss); toss = null; }

            state.Practice = false;
            state.Home = MatchSetup.Home;
            state.Away = MatchSetup.Away;
            state.HomeHasBall = MatchSetup.HomeReceivesOpeningKick;
            state.Quarter = 1;
            state.Clock = 15f * 60f;

            if (play != null)
            {
                play.gameObject.SetActive(true);
                play.SetupDrive(OpeningSpot, true);   // picks the receiving team from MatchSetup
                play.InputEnabled = true;
            }
            if (cam != null) cam.ReleaseToFollow();
            playClock = PlayClockSeconds;
            PushHud();
            string stadium = MatchSetup.Stadium;
            if (!string.IsNullOrEmpty(stadium)) hud.ShowTicker("LIVE", stadium + "  -  " + MatchSetup.Weather + ", " + MatchSetup.Temperature + " F", TickerSeconds);
        }

        // ---------------- practice ----------------

        void BeginPractice()
        {
            Current = Phase.Practice;
            state.Practice = true;
            if (play != null) play.InputEnabled = true;
            if (cam != null) cam.ReleaseToFollow();
            PushHud();
        }

        void PushHud()
        {
            hud = new GameHud(state)
            {
                Snap = () => { if (play != null && !paused) play.Snap(); },
                SetPaused = SetPaused,
                SetFreeCamera = on => { if (cam != null) cam.SetFree(on); },
                QuitToMenu = QuitToMenu,
            };
            host.Push(hud);
        }

        void SetPaused(bool on)
        {
            paused = on;
            if (play != null) play.SetPaused(on);
        }

        void QuitToMenu()
        {
            SetPaused(false);
            MatchSetup.End();
            UiHost.LoadScene(SceneNames.MainMenu);
        }

        // ---------------- game flow ----------------

        void OnPlayStarted()
        {
            host.Sound.Snap();
            downAtSnap = play != null ? play.Down : 1;
            playClock = -1f;
            if (Current != Phase.Game) return;
            if (pendingRunoff) { RunClock(RunoffAfterPlay); pendingRunoff = false; }
        }

        void OnPlayEnded(PracticePlay.PlayResult r)
        {
            host.Sound.End(r.Touchdown, r.OutOfBounds);
            if (hud == null) return;
            bool game = Current == Phase.Game;
            int side = state.HomeHasBall ? 1 : 0;
            if (game)
            {
                carries[side]++;
                rushYards[side] += r.Yards;
                playsThisDrive++;
                yardsThisDrive += r.Yards;
                playsSinceTicker++;
            }
            pendingRunoff = !r.Touchdown && !r.Safety && !r.TurnoverOnDowns && !r.OutOfBounds;

            if (r.Touchdown)
            {
                if (game)
                {
                    if (state.HomeHasBall) state.HomeScore += 7; else state.AwayScore += 7;   // touchdown plus the extra point
                    QueuePossessionChange(OpeningSpot);
                }
                hud.ShowBanner("TOUCHDOWN");
            }
            else if (r.Safety)
            {
                if (game)
                {
                    if (state.HomeHasBall) state.AwayScore += 2; else state.HomeScore += 2;
                    QueuePossessionChange(OpeningSpot);
                }
                hud.ShowBanner("SAFETY");
            }
            else if (r.TurnoverOnDowns)
            {
                // the other team takes over where the ball was downed, now attacking up the screen
                if (game) QueuePossessionChange(Mathf.Clamp(120f - Mathf.Round(r.EndSpot), 11f, 99f));
                hud.ShowBanner("TURNOVER ON DOWNS", false);
            }
            else if (r.FirstDown) hud.ShowBanner("FIRST DOWN");
            else if (game && playsSinceTicker >= PlaysBetweenTickers) ShowStatTicker();
        }

        void QueuePossessionChange(float spot)
        {
            changePossession = true;
            nextSpot = spot;
        }

        void ApplyPossessionChange()
        {
            changePossession = false;
            state.HomeHasBall = !state.HomeHasBall;
            Team o = state.HomeHasBall ? state.Home : state.Away, d = state.HomeHasBall ? state.Away : state.Home;
            play.SetupDrive(nextSpot, true);
            play.SetTeams(o, state.HomeHasBall, d, !state.HomeHasBall);   // after SetupDrive, which re-applies the opening teams
            playsThisDrive = yardsThisDrive = 0;
            playClock = PlayClockSeconds;
        }

        /// <summary>Occasional broadcast ticker under the scorebug: rushing totals, the current drive, the weather.</summary>
        void ShowStatTicker()
        {
            playsSinceTicker = 0;
            int side = state.HomeHasBall ? 1 : 0;
            Team off = state.Offense;
            switch (tickerTurn++ % 3)
            {
                case 0:
                {
                    var rb = BestAt(off, "RB");
                    string who = rb != null ? rb.ShortName : GameHudState.Abbr(off);
                    hud.ShowTicker("RUSHING", who + "  " + carries[side] + " CAR  " + rushYards[side] + " YDS", TickerSeconds);
                    break;
                }
                case 1:
                    hud.ShowTicker("THIS DRIVE", playsThisDrive + (playsThisDrive == 1 ? " PLAY  " : " PLAYS  ") + yardsThisDrive + " YDS", TickerSeconds);
                    break;
                default:
                {
                    hud.ShowTicker("RUSHING", GameHudState.Abbr(state.Away) + " " + rushYards[0] + " YDS  /  " +
                        GameHudState.Abbr(state.Home) + " " + rushYards[1] + " YDS", TickerSeconds);
                    break;
                }
            }
        }

        static Player BestAt(Team t, string pos)
        {
            if (t == null || t.Roster == null) return null;
            Player best = null;
            foreach (var p in t.Roster)
                if (p != null && p.Position == pos && (best == null || p.Overall > best.Overall)) best = p;
            return best;
        }

        void RunClock(float seconds)
        {
            if (state.Final) return;
            state.Clock -= seconds;
            if (state.Clock > 0f) return;
            if (state.Quarter >= 4)
            {
                state.Clock = 0f;
                state.Final = true;
                hud?.ShowBanner("FINAL");
                return;
            }
            state.Quarter++;
            state.Clock = 15f * 60f;
            hud?.ShowBanner(state.Quarter == 3 ? "HALFTIME" : "END OF " + GameHudState.Ordinal(state.Quarter - 1).ToUpperInvariant(), false);
        }

        void Update()
        {
            if (play == null || hud == null) return;
            float dt = Time.deltaTime;
            bool live = play.Current == PracticePlay.State.Live;
            bool preSnap = play.Current == PracticePlay.State.PreSnap;

            if (Current == Phase.Game && !paused)
            {
                if (changePossession && preSnap && !hud.BannerActive) ApplyPossessionChange();
                if (live) RunClock(dt);                 // the game clock runs while the ball is live
                if (preSnap)
                {
                    if (playClock < 0f) playClock = PlayClockSeconds;
                    playClock = Mathf.Max(0f, playClock - dt);
                }
            }

            state.Down = play.Down;
            state.ToGo = play.ToGo;
            state.LineOfScrimmage = play.LineOfScrimmage;
            state.FirstDownLine = play.FirstDownLine;
            state.PlayClock = Current == Phase.Game && preSnap && !changePossession ? Mathf.CeilToInt(playClock) : -1;
            state.CanSnap = !paused && preSnap && !changePossession && host.Top == hud && !state.Final;
        }
    }
}
