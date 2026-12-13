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
        CoinToss toss;
        PregameIntro intro;
        GameHud hud;
        readonly GameHudState state = new GameHudState();
        bool paused, pendingRunoff;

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
            Current = Phase.Intro;
            if (play != null) play.InputEnabled = false;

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
                play.SetupDrive(OpeningSpot, true);
                play.InputEnabled = true;
            }
            if (cam != null) cam.ReleaseToFollow();
            PushHud();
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
            if (Current != Phase.Game) return;
            if (pendingRunoff) { RunClock(RunoffAfterPlay); pendingRunoff = false; }
        }

        void OnPlayEnded(PracticePlay.PlayResult r)
        {
            if (hud == null) return;
            if (r.Touchdown)
            {
                if (Current == Phase.Game)
                {
                    // touchdown plus the extra point
                    if (state.HomeHasBall) state.HomeScore += 7; else state.AwayScore += 7;
                    pendingRunoff = false;
                }
                hud.ShowBanner("TOUCHDOWN");
            }
            else
            {
                if (r.FirstDown) hud.ShowBanner("FIRST DOWN");
                pendingRunoff = true;
            }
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
            // the game clock runs while the ball is live
            if (Current == Phase.Game && !paused && play.Current == PracticePlay.State.Live) RunClock(Time.deltaTime);

            state.Down = play.Down;
            state.ToGo = play.ToGo;
            state.LineOfScrimmage = play.LineOfScrimmage;
            state.FirstDownLine = play.FirstDownLine;
            state.CanSnap = !paused && play.Current == PracticePlay.State.PreSnap && host.Top == hud;
        }
    }
}
