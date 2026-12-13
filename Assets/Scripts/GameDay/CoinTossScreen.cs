using System;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>What the winner of the toss (or the team receiving the deferred choice) picked.</summary>
    public enum TossChoice { Receive, Kick, Defer }

    /// <summary>
    /// The coin toss: rules, pacing and the dialogue box. Sandbox-safe (no native Unity calls), so it can be
    /// ticked and drawn in previews. The <see cref="CoinToss"/> MonoBehaviour reads the public state every frame
    /// to pose the referee and move the coin in the world.
    ///
    /// Real order: the VISITING team calls it, the coin goes up, the winner chooses receive / kick / defer,
    /// a deferral hands the opening choice to the other team (who receive).
    /// Timing (seconds, without input): see the Beat constants below; the whole sequence is about 13 to 15 s.
    /// Confirm advances a text beat early. Choices never time out and fire on the press.
    /// </summary>
    public class CoinTossScreen : UiScreen
    {
        // ---- pacing (seconds) ----
        public const float BeatWelcome = 1.5f;
        public const float BeatCpuCall = 0.9f;      // "Gunners call it."  (CPU visitor thinking)
        public const float BeatCallLine = 1.3f;     // "Gunners call heads."
        public const float BeatUserCallLine = 0.9f;
        public const float BeatWindup = 0.4f;       // ref brings the coin to the thumb
        public const float FlightTime = 1.5f;       // coin in the air
        public const float BeatLanded = 0.5f;       // bounce and settle
        public const float BeatResult = 1.2f;       // "It's tails."
        public const float BeatWinner = 1.5f;       // "Gunners win the toss."
        public const float BeatCpuChoose = 0.7f;    // "Gunners..." (CPU winner deciding)
        public const float BeatChoiceLine = 1.6f;   // "Gunners defer to the second half."
        public const float BeatFinal = 1.9f;        // "Titans will receive."
        public const float BoxSlide = 0.22f;
        public const float MinBeforeSkip = 0.2f;    // ignore a Confirm in the very first moment of a line

        // ---- world geometry, yards relative to the center of the 50 (x = across, y = along) ----
        public static readonly Vector2 RefSpot = new Vector2(0f, 3.0f);
        public static readonly Vector2 CoinStart = new Vector2(0.4f, 3.0f);
        public static readonly Vector2 CoinLand = new Vector2(0.3f, 1.2f);
        public const float CoinStartHeight = 1.4f;
        public const float CoinApexTime = 0.7f;

        public enum Step { Welcome, CallPrompt, CpuCall, CallLine, Windup, Flight, Landed, Result, Winner, ChoicePrompt, CpuChoose, ChoiceLine, Final, Outro, Done }

        public readonly Team Away, Home;
        public readonly bool UserIsHome;
        readonly System.Random rng;

        // ---- public state (read by CoinToss to drive the world) ----
        public Step Current { get; private set; } = Step.Welcome;
        public float StepTime { get; private set; }
        public float TotalTime { get; private set; }
        public bool CallHeads { get; private set; }
        public bool ResultHeads { get; private set; }
        public bool HomeWon { get; private set; }
        public TossChoice WinnerChoice { get; private set; }
        public bool HomeReceives { get; private set; }
        public bool Finished => Current == Step.Done;
        public string Line { get; private set; } = "";
        public Team EmblemTeam { get; private set; }

        public Team Winner => HomeWon ? Home : Away;
        public Team Loser => HomeWon ? Away : Home;
        public Team Receiver => HomeReceives ? Home : Away;
        public Team Kicker => HomeReceives ? Away : Home;
        public bool UserIsVisitor => !UserIsHome;
        public bool UserWon => HomeWon == UserIsHome;

        /// <summary>Called once when the sequence is over (after the box slides away).</summary>
        public Action Completed;

        string[] options;
        int selected;
        float boxIn;          // 0..1 slide-in amount

        public override bool Opaque => false;

        public CoinTossScreen(Team away, Team home, bool userIsHome, int seed)
        {
            Away = away; Home = home; UserIsHome = userIsHome;
            rng = new System.Random(seed * 7919 + 17);
            // Decide the CPU behaviour up front so previews are repeatable.
            ResultHeads = rng.Next(2) == 0;
            EmblemTeam = home;
            Enter(Step.Welcome);
        }

        static string N(Team t) => t == null ? "Team" : t.Nickname;

        // =====================================================================
        // Flow
        // =====================================================================

        void Enter(Step s)
        {
            Current = s;
            StepTime = 0f;
            options = null;
            switch (s)
            {
                case Step.Welcome:
                    Line = "Captains, meet at midfield.";
                    EmblemTeam = Home;
                    break;
                case Step.CallPrompt:
                    Line = N(Away) + ", call it.";
                    EmblemTeam = Away;
                    options = new[] { "HEADS", "TAILS" };
                    selected = 0;
                    break;
                case Step.CpuCall:
                    Line = N(Away) + " call it...";
                    EmblemTeam = Away;
                    CallHeads = rng.Next(100) < 55;
                    break;
                case Step.CallLine:
                    Line = N(Away) + " call " + (CallHeads ? "heads." : "tails.");
                    EmblemTeam = Away;
                    HomeWon = CallHeads != ResultHeads;
                    break;
                case Step.Result:
                    Line = "It's " + (ResultHeads ? "heads." : "tails.");
                    break;
                case Step.Winner:
                    Line = N(Winner) + " win the toss.";
                    EmblemTeam = Winner;
                    break;
                case Step.ChoicePrompt:
                    Line = N(Winner) + ", your choice.";
                    EmblemTeam = Winner;
                    options = new[] { "RECEIVE", "KICK", "DEFER" };
                    selected = 0;
                    break;
                case Step.CpuChoose:
                    Line = N(Winner) + " choose...";
                    EmblemTeam = Winner;
                    int r = rng.Next(100);
                    WinnerChoice = r < 82 ? TossChoice.Defer : r < 97 ? TossChoice.Receive : TossChoice.Kick;
                    break;
                case Step.ChoiceLine:
                    EmblemTeam = Winner;
                    HomeReceives = WinnerChoice == TossChoice.Receive ? HomeWon : !HomeWon;
                    Line = WinnerChoice == TossChoice.Defer ? N(Winner) + " defer to the second half."
                         : WinnerChoice == TossChoice.Receive ? N(Winner) + " elect to receive."
                         : N(Winner) + " elect to kick.";
                    break;
                case Step.Final:
                    if (WinnerChoice == TossChoice.Receive) { Line = N(Kicker) + " will kick off."; EmblemTeam = Kicker; }
                    else { Line = N(Receiver) + " will receive."; EmblemTeam = Receiver; }
                    break;
            }
        }

        void Next()
        {
            switch (Current)
            {
                case Step.Welcome: Enter(UserIsVisitor ? Step.CallPrompt : Step.CpuCall); break;
                case Step.CallPrompt: Enter(Step.CallLine); break;
                case Step.CpuCall: Enter(Step.CallLine); break;
                case Step.CallLine: Enter(Step.Windup); break;
                case Step.Windup: Enter(Step.Flight); break;
                case Step.Flight: Enter(Step.Landed); break;
                case Step.Landed: Enter(Step.Result); break;
                case Step.Result: Enter(Step.Winner); break;
                case Step.Winner: Enter(UserWon ? Step.ChoicePrompt : Step.CpuChoose); break;
                case Step.ChoicePrompt: Enter(Step.ChoiceLine); break;
                case Step.CpuChoose: Enter(Step.ChoiceLine); break;
                case Step.ChoiceLine: Enter(Step.Final); break;
                case Step.Final: Enter(Step.Outro); break;
                case Step.Outro:
                    Enter(Step.Done);
                    Completed?.Invoke();
                    break;
            }
        }

        float Duration(Step s)
        {
            switch (s)
            {
                case Step.Welcome: return BeatWelcome;
                case Step.CpuCall: return BeatCpuCall;
                case Step.CallLine: return UserIsVisitor ? BeatUserCallLine : BeatCallLine;
                case Step.Windup: return BeatWindup;
                case Step.Flight: return FlightTime;
                case Step.Landed: return BeatLanded;
                case Step.Result: return BeatResult;
                case Step.Winner: return BeatWinner;
                case Step.CpuChoose: return BeatCpuChoose;
                case Step.ChoiceLine: return BeatChoiceLine;
                case Step.Final: return BeatFinal;
                case Step.Outro: return BoxSlide;
                default: return float.PositiveInfinity;   // prompts wait for the player
            }
        }

        static bool Skippable(Step s) =>
            s == Step.Welcome || s == Step.CpuCall || s == Step.CallLine || s == Step.Result ||
            s == Step.Winner || s == Step.CpuChoose || s == Step.ChoiceLine || s == Step.Final;

        public override void Tick(MenuInput input, float dt)
        {
            if (Current == Step.Done) return;
            TotalTime += dt;
            StepTime += dt;
            boxIn = Current == Step.Outro ? Mathf.Clamp01(1f - StepTime / BoxSlide) : Mathf.Clamp01(boxIn + dt / BoxSlide);

            if (options != null)
            {
                if (input != null)
                {
                    int n = options.Length;
                    if (input.Up || input.Left) selected = (selected + n - 1) % n;
                    if (input.Down || input.Right) selected = (selected + 1) % n;
                    if (input.Confirm)
                    {
                        if (Current == Step.CallPrompt) CallHeads = selected == 0;
                        else WinnerChoice = selected == 0 ? TossChoice.Receive : selected == 1 ? TossChoice.Kick : TossChoice.Defer;
                        Next();
                    }
                }
                return;
            }

            if (input != null && input.Confirm && Skippable(Current) && StepTime >= MinBeforeSkip) { Next(); return; }
            if (StepTime >= Duration(Current)) Next();
        }

        /// <summary>Preview helper: run with no input for a while (fixed steps).</summary>
        public void Advance(float seconds, float step = 1f / 60f)
        {
            for (float t = 0; t < seconds; t += step) Tick(null, step);
        }

        /// <summary>Preview / AI helper: make a choice on an open prompt as if the player pressed it.</summary>
        public void Choose(int index)
        {
            if (options == null) return;
            selected = Mathf.Clamp(index, 0, options.Length - 1);
            var fake = new MenuInput { Confirm = true };
            Tick(fake, 0f);
        }

        // =====================================================================
        // World state for CoinToss
        // =====================================================================

        /// <summary>Referee pose for the current moment (the ref points toward the away team on the left, home on the right).</summary>
        public RefPose RefereePose
        {
            get
            {
                float t = StepTime;
                bool flick = ((int)(TotalTime / 0.28f)) % 2 == 0;
                switch (Current)
                {
                    case Step.Welcome: return t < 1.2f ? (flick ? RefPose.TalkA : RefPose.TalkB) : RefPose.Stand;
                    case Step.CallPrompt:
                    case Step.CpuCall: return RefPose.PointLeft;                      // visitors stand on the left
                    case Step.CallLine: return t < 0.6f ? RefPose.TalkA : RefPose.Hold;
                    case Step.Windup: return RefPose.Hold;
                    case Step.Flight: return t < 0.35f ? RefPose.Flip : RefPose.Watch;
                    case Step.Landed: return RefPose.Watch;
                    case Step.Result: return t < 0.5f ? RefPose.Watch : RefPose.TalkA;
                    case Step.Winner: return HomeWon ? RefPose.PointRight : RefPose.PointLeft;
                    case Step.ChoicePrompt:
                    case Step.CpuChoose: return RefPose.Stand;
                    case Step.ChoiceLine:
                        if (t < 0.9f)
                            return WinnerChoice == TossChoice.Kick ? RefPose.Kick : WinnerChoice == TossChoice.Receive ? RefPose.Receive : (flick ? RefPose.TalkA : RefPose.TalkB);
                        return HomeWon ? RefPose.PointRight : RefPose.PointLeft;
                    case Step.Final:
                        if (t < 0.9f) return RefPose.Receive;                           // catching motion: the receiving team
                        return HomeReceives ? RefPose.PointRight : RefPose.PointLeft;
                    default: return RefPose.Stand;
                }
            }
        }

        public bool CoinVisible => Current >= Step.Flight;
        public bool CoinOnGround => Current > Step.Flight;

        /// <summary>Coin position on the ground plane (yards from the center of the 50) and height above it (yards).</summary>
        public void CoinPosition(out Vector2 ground, out float height)
        {
            if (Current == Step.Flight)
            {
                float t = Mathf.Clamp(StepTime, 0f, FlightTime);
                float T = FlightTime, h0 = CoinStartHeight, ta = CoinApexTime;
                float g = h0 / (T * T * 0.5f - ta * T);
                float v = g * ta;
                height = Mathf.Max(0f, h0 + v * t - 0.5f * g * t * t);
                ground = Vector2.Lerp(CoinStart, CoinLand, t / T);
                return;
            }
            ground = CoinLand;
            height = 0f;
            if (Current == Step.Landed && StepTime < 0.24f) height = 0.35f * Mathf.Sin(Mathf.PI * StepTime / 0.24f);
        }

        /// <summary>Spin frame of the coin while it is in the air (8 frames).</summary>
        public int CoinSpinFrame => Mathf.FloorToInt(StepTime / 0.045f) % OfficialsArt.CoinSpinFrames;

        /// <summary>Do the winning captains celebrate (after the result)?</summary>
        public bool WinnerCelebrates => Current == Step.Winner && StepTime < 1.3f;

        // =====================================================================
        // Dialogue box
        // =====================================================================

        public const int BoxW = 260, BoxH = 76;

        public override void Draw(PixelUI ui)
        {
            if (Current == Step.Done) return;
            float e = 1f - (1f - boxIn) * (1f - boxIn);              // ease-out
            int bx = (PixelUI.W - BoxW) / 2;
            int by = PixelUI.H - 8 - Mathf.RoundToInt(BoxH * e) - Mathf.RoundToInt((1f - e) * 8f);
            if (e <= 0.001f) return;

            // drop shadow + frame
            ui.Blend(bx + 3, by + 3, BoxW, BoxH, UiTheme.Shadow);
            ui.Fill(bx, by, BoxW, BoxH, UiTheme.Line);
            ui.GradientV(bx + 1, by + 1, BoxW - 2, BoxH - 2, UiTheme.PanelHi, UiTheme.Bg0);
            // title strip with the line
            ui.GradientV(bx + 2, by + 2, BoxW - 4, 16, PixelUI.Mix(UiTheme.PanelHi, UiTheme.Text, 0.18f), UiTheme.Panel);
            ui.Fill(bx + 2, by + 18, BoxW - 4, 1, UiTheme.Line);
            string line = PixelUI.Fit(Line, BoxW - 12, PixFont.Body);
            int ty = by + 2 + (16 - PixelUI.CapHeight(PixFont.Body)) / 2;
            ui.TextShadow(line, bx + BoxW / 2, ty, UiTheme.Text, UiTheme.Black, PixFont.Body, Align.Center);

            // team emblem on the left
            int ex = bx + 6, ey = by + 22, es = 50;
            ui.Fill(ex, ey, es, es, UiTheme.Line);
            ui.Fill(ex + 1, ey + 1, es - 2, es - 2, UiTheme.Bg0);
            if (EmblemTeam != null)
            {
                var em = TeamArt.Emblem(EmblemTeam);
                if (em != null) ui.SpriteCentered(em, ex + es / 2, ey + es / 2);
            }

            // the coin
            int coinCx = bx + BoxW / 2, coinCy = by + 22 + es / 2;
            ui.Blend(coinCx - 14, coinCy + 16, 28, 2, new Color32(0, 0, 0, 90));      // contact shadow
            ui.SpriteCentered(BigCoin(), coinCx, coinCy);
            DrawGlint(ui, coinCx, coinCy);

            // choices on the right
            if (options != null)
            {
                int ox = bx + BoxW - 76, ow = 70, oh = 13, gap = 2;
                int total = options.Length * oh + (options.Length - 1) * gap;
                int oy = by + 22 + (es - total) / 2;
                for (int i = 0; i < options.Length; i++)
                {
                    int y = oy + i * (oh + gap);
                    bool sel = i == selected;
                    if (sel)
                    {
                        ui.Fill(ox, y, ow, oh, UiTheme.Accent);
                        ui.Fill(ox - 5, y + 4, 2, 5, UiTheme.Accent);            // pointer
                        ui.Fill(ox - 3, y + 3, 1, 7, UiTheme.Accent);
                    }
                    else
                    {
                        ui.Fill(ox, y, ow, oh, UiTheme.Line);
                        ui.Fill(ox + 1, y + 1, ow - 2, oh - 2, UiTheme.Panel);
                    }
                    ui.Text(options[i], ox + ow / 2, y + (oh - PixelUI.CapHeight(PixFont.Body)) / 2, sel ? UiTheme.Bg0 : UiTheme.TextDim, PixFont.Body, Align.Center);
                }
            }
            else if (Current >= Step.CallLine && Current <= Step.Result)
            {
                // the call, as a small tag on the right
                int rx = bx + BoxW - 41;
                int ry = by + 22 + es / 2 - 12;
                ui.Text("CALL", rx, ry, UiTheme.TextDim, PixFont.Small, Align.Center);
                ui.Text(CallHeads ? "HEADS" : "TAILS", rx, ry + 10, UiTheme.Text, PixFont.Body, Align.Center);
                if (Current == Step.Result)
                {
                    bool right = CallHeads == ResultHeads;
                    ui.Text(right ? "WON" : "LOST", rx, ry + 22, right ? UiTheme.Good : UiTheme.Bad, PixFont.Small, Align.Center);
                }
            }
        }

        PixelCanvas BigCoin()
        {
            // Standing coin before the toss (heads up), spinning while in the air, the result after it lands.
            if (Current == Step.Flight) return OfficialsArt.CoinLargeSpin(CoinSpinFrame, true);
            if (Current > Step.Flight) return OfficialsArt.CoinLarge(ResultHeads);
            if (Current == Step.Windup) return OfficialsArt.CoinLargeSpin(StepTime < BeatWindup * 0.5f ? 0 : 1, true);
            return OfficialsArt.CoinLarge(true);
        }

        void DrawGlint(PixelUI ui, int cx, int cy)
        {
            // A small star of light sweeps across the coin right after it lands, and now and then while waiting.
            float t;
            if (Current == Step.Result) t = StepTime / 0.5f;
            else if (Current < Step.Windup) t = (TotalTime % 2.6f) / 0.5f;
            else return;
            if (t < 0f || t > 1f) return;
            int gx = cx - 10 + Mathf.RoundToInt(16f * t), gy = cy - 8 + Mathf.RoundToInt(10f * t);
            int arm = t < 0.2f || t > 0.8f ? 1 : 2;
            var c = OfficialsArt.GoldShine;
            ui.Fill(gx, gy, 1, 1, UiTheme.Text);
            for (int i = 1; i <= arm; i++)
            {
                ui.Fill(gx - i, gy, 1, 1, c); ui.Fill(gx + i, gy, 1, 1, c);
                ui.Fill(gx, gy - i, 1, 1, c); ui.Fill(gx, gy + i, 1, 1, c);
            }
        }
    }
}
