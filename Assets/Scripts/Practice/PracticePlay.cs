using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProPixelFootball
{
    /// <summary>
    /// 11 on 11 run play with animated players. Everyone lines up in stances, the center snaps to the
    /// shotgun QB, the QB hands off, linemen engage and drive their man, receivers stalk-block, the runner
    /// follows his blocks (or the user steers him with the stick / WASD), defenders read, shed and pursue,
    /// and the tackle ends in a fall, a short pile, a whistle and players getting up and walking back to the
    /// next line of scrimmage. Downs and distance continue from play to play.
    ///
    /// The offense always moves UP the screen (camera behind the offense).
    /// Field coordinates in yards: x = across from the left sideline, y = along from the bottom end line.
    /// </summary>
    public class PracticePlay : MonoBehaviour
    {
        // Legacy fields kept so the scene builder still compiles; no longer used (sprites are built at runtime).
        [HideInInspector] public Sprite OffenseSprite;
        [HideInInspector] public Sprite DefenseSprite;

        public float StartLine = 35f;            // own 25 (yards from the bottom end line)
        public bool UserControlsCarrier = true;  // stick / WASD steers the user's controlled player

        public enum State { PreSnap, Live, Whistle }

        public struct PlayResult
        {
            public float StartSpot, EndSpot;     // yards from the bottom end line (0..120)
            public int Yards;
            public bool FirstDown, Touchdown;
            public bool OutOfBounds, TurnoverOnDowns, Safety;
            public string Text;                  // short line, e.g. "Gain of 6"
        }

        public event Action PlayStarted;
        public event Action<PlayResult> PlayEnded;

        public State Current { get; private set; } = State.PreSnap;
        public bool Paused { get; private set; }
        public bool InputEnabled = true;
        public string Status { get; private set; } = "";
        public float LineOfScrimmage => los;
        public float FirstDownLine => firstDown;
        public int Down { get; private set; } = 1;
        public int ToGo => Mathf.Max(1, Mathf.CeilToInt(firstDown - los - 0.01f));
        public bool GoalToGo => firstDown >= 110f;
        public float BallAcross => ballAcross;
        public Vector3 BallWorld => FieldSpace.ToWorld(ballPos.y, ballPos.x);
        /// <summary>True when everyone is set in his stance and the ball can be snapped.</summary>
        public bool ReadyForSnap => Current == State.PreSnap;
        public PlayResult LastResult { get; private set; }

        // ------------------------------------------------------------------ roles and formation

        enum Role { C, LG, RG, LT, RT, TE, WRL, WRR, QB, RB, Slot, DTL, DTR, DEL, DER, LBL, MLB, LBR, CBL, CBR, SL, SR }

        // (yards across from the ball, yards from the line: negative = offense's backfield)
        static readonly Vector2[] OffenseSpots =
        {
            new Vector2(0f, -0.9f), new Vector2(-1.7f, -1.1f), new Vector2(1.7f, -1.1f),   // C, LG, RG
            new Vector2(-3.4f, -1.3f), new Vector2(3.4f, -1.3f),                           // LT, RT
            new Vector2(5.2f, -1.4f),                                                      // TE
            new Vector2(-18f, -1.2f), new Vector2(16f, -1.5f),                             // WR left, WR right
            new Vector2(0f, -5.0f),                                                        // QB (shotgun)
            new Vector2(-1.8f, -5.2f),                                                     // RB
            new Vector2(-10.5f, -1.8f),                                                    // slot
        };
        static readonly Vector2[] DefenseSpots =
        {
            new Vector2(-2.5f, 1.3f), new Vector2(0.9f, 1.3f), new Vector2(-4.6f, 1.4f), new Vector2(4.7f, 1.4f), // DT, DT, DE, DE
            new Vector2(-4.2f, 5f), new Vector2(0.3f, 5.2f), new Vector2(4.4f, 5f),                            // LBs
            new Vector2(-17.5f, 6f), new Vector2(15.5f, 6f),                                                   // CBs
            new Vector2(-8f, 12f), new Vector2(8f, 12f),                                                       // safeties
        };
        // offense index -> the defender he blocks (-1 = none)
        static readonly int[] BlockAssign = { 1, 0, 5, 2, 3, 6, 7, 8, -1, -1, 4 };
        static readonly int[] DefaultOffNumbers = { 62, 66, 71, 77, 74, 88, 11, 84, 7, 27, 17 };
        static readonly int[] DefaultDefNumbers = { 93, 97, 91, 99, 52, 54, 56, 21, 24, 31, 38 };

        enum Mode { Set, Free, Engaged, Carrier, Diving, Falling, Ground, GettingUp, Returning, Celebrate }

        class Agent
        {
            public PlayerActor actor;
            public bool offense;
            public int index;
            public Role role;
            public Vector2 pos, vel, spot;
            public float maxSpeed, accel, strength;
            public Mode mode;
            public PlayerPose stance;
            public Agent target, engaged;
            public float engageTime, shedTime, cooldown, groundUntil, modeTime, setDelay;
            public bool triedTackle, arrived;
            public PlayerFacing homeFacing;
        }

        readonly List<Agent> off = new List<Agent>();
        readonly List<Agent> def = new List<Agent>();
        readonly List<Agent> all = new List<Agent>();
        Agent carrier, userAgent, tackler;

        float los, firstDown, playTime, whistleTime, holeX;
        float ballAcross = FieldSpace.FieldWidth * 0.5f;
        Vector2 ballPos;                 // where the ball is now (yards)
        enum BallState { Center, Snap, Held, Ground }
        BallState ball;
        Agent holder;
        bool userTookOver, handedOff, spotPlaced, resetToStart;
        PlayResult pending;
        System.Random rng = new System.Random(1234);

        Transform losLine, firstDownLine;
        SpriteRenderer ballSr, ringSr;
        Sprite[] ringFrames;
        float ringTime;
        TeamColors offColors, defColors;

        // ------------------------------------------------------------------ setup

        void Start()
        {
            los = StartLine;
            firstDown = los + 10f;
            losLine = MakeLine("Line of Scrimmage", new Color32(40, 90, 220, 255));
            firstDownLine = MakeLine("First Down Line", new Color32(250, 212, 40, 255));
            for (int i = 0; i < 11; i++) off.Add(MakeAgent(true, i));
            for (int i = 0; i < 11; i++) def.Add(MakeAgent(false, i));
            all.AddRange(off); all.AddRange(def);

            var bgo = new GameObject("Football");
            bgo.transform.SetParent(transform, false);
            ballSr = bgo.AddComponent<SpriteRenderer>();
            ballSr.sprite = PlayerSprites.Football(true);
            bgo.AddComponent<YSort>().Offset = 2;

            var rgo = new GameObject("Selection Ring");
            rgo.transform.SetParent(transform, false);
            ringSr = rgo.AddComponent<SpriteRenderer>();
            ringFrames = new[] { RingSprite(false), RingSprite(true) };
            ringSr.sprite = ringFrames[0];
            ringSr.sortingOrder = 3;     // on the grass, under every player

            ApplyTeams();
            LineUp(true);
            StartCoroutine(Prewarm());
        }

        Agent MakeAgent(bool offense, int i)
        {
            var a = new Agent { offense = offense, index = i, role = (Role)(offense ? i : 11 + i) };
            a.actor = PlayerActor.Create(transform, (offense ? "Offense " : "Defense ") + a.role, TeamColors.Home(), 0);
            a.actor.Manual = true;
            a.homeFacing = offense ? PlayerFacing.Up : PlayerFacing.Down;
            a.stance = StanceFor(a.role);
            return a;
        }

        static PlayerPose StanceFor(Role r)
        {
            switch (r)
            {
                case Role.C: return PlayerPose.StanceCenter;
                case Role.LG: case Role.RG: case Role.LT: case Role.RT: case Role.TE:
                case Role.DTL: case Role.DTR: case Role.DEL: case Role.DER: return PlayerPose.StanceThree;
                case Role.QB: return PlayerPose.StanceQB;
                default: return PlayerPose.StanceTwo;
            }
        }

        static bool IsLineman(Role r) => r <= Role.TE || (r >= Role.DTL && r <= Role.DER);

        /// <summary>Re-skin both sides (offense = the team with the ball, still attacking up the screen).</summary>
        public void SetTeams(TeamColors offense, TeamColors defense)
        {
            offColors = offense; defColors = defense;
            for (int i = 0; i < off.Count; i++) off[i].actor.SetUniform(WithSkin(offense, off[i].actor.Colors.Skin), off[i].actor.Number);
            for (int i = 0; i < def.Count; i++) def[i].actor.SetUniform(WithSkin(defense, def[i].actor.Colors.Skin), def[i].actor.Number);
        }

        /// <summary>Re-skin from real teams: uniforms, roster numbers, skin tones and speed.</summary>
        public void SetTeams(Team offense, bool offenseHome, Team defense, bool defenseHome)
        {
            if (MatchSetup.Active)
            {
                userOnOffense = offense == MatchSetup.UserTeam;
                if (off.Count > (int)Role.RB && def.Count > (int)Role.MLB - 11)
                    userAgent = userOnOffense ? off[(int)Role.RB] : def[(int)Role.MLB - 11];
            }
            offColors = Uniforms.For(offense, offenseHome);
            defColors = Uniforms.For(defense, defenseHome);
            Staff(off, offense, offColors, new[] { "OL", "OL", "OL", "OL", "OL", "TE", "WR", "WR", "QB", "RB", "WR" }, DefaultOffNumbers);
            Staff(def, defense, defColors, new[] { "DL", "DL", "DL", "DL", "LB", "LB", "LB", "CB", "CB", "S", "S" }, DefaultDefNumbers);
        }

        void ApplyTeams()
        {
            if (MatchSetup.Active && MatchSetup.Home != null && MatchSetup.Away != null)
            {
                bool homeBall = MatchSetup.HomeReceivesOpeningKick;
                if (string.IsNullOrEmpty(MatchSetup.CoinTossWinnerId)) homeBall = MatchSetup.UserIsHome; // before the toss: user's team on offense
                Team o = homeBall ? MatchSetup.Home : MatchSetup.Away, d = homeBall ? MatchSetup.Away : MatchSetup.Home;
                SetTeams(o, homeBall, d, !homeBall);
                userOnOffense = (o == MatchSetup.UserTeam);
            }
            else
            {
                offColors = TeamColors.Home(); defColors = TeamColors.Away();
                Staff(off, null, offColors, null, DefaultOffNumbers);
                Staff(def, null, defColors, null, DefaultDefNumbers);
                userOnOffense = true;
            }
        }

        bool userOnOffense = true;

        void Staff(List<Agent> side, Team team, TeamColors colors, string[] positions, int[] fallback)
        {
            var used = new HashSet<Player>();
            var r = new System.Random(team != null ? team.Id.GetHashCode() : (side == off ? 11 : 22));
            for (int i = 0; i < side.Count; i++)
            {
                Agent a = side[i];
                Player p = null;
                if (team != null && team.Roster != null && positions != null)
                {
                    foreach (var cand in team.Roster)
                    {
                        if (cand == null || used.Contains(cand) || cand.Position != positions[i]) continue;
                        if (p == null || cand.Overall > p.Overall) p = cand;
                    }
                    if (p != null) used.Add(p);
                }
                int number = p != null ? p.Number : fallback[i];
                Color32 skin = p != null ? Uniforms.Skin(p.SkinTone) : Uniforms.Skin(r.Next(6));
                var tc = WithSkin(colors, skin);
                bool bigMan = a.role <= Role.RT || (a.role >= Role.DTL && a.role <= Role.DTR);
                int weight = p != null ? p.WeightLbs : (bigMan ? 305 : 215);
                tc.Build = weight >= 280 || bigMan ? 1 : weight < 200 ? -1 : 0;
                tc.Appearance = p != null ? p.AppearanceSeed : r.Next(1000);
                a.actor.SetUniform(tc, number);
                int speedRating = p != null ? p.Speed : 72;
                int strengthRating = p != null ? (a.offense ? p.Blocking : p.Tackling) : 70;
                a.maxSpeed = BaseSpeed(a.role) + (speedRating - 72) * 0.03f;
                a.strength = Mathf.Clamp01(strengthRating / 100f);
                a.accel = IsLineman(a.role) ? 10f : 14f;
            }
        }

        static float BaseSpeed(Role r)
        {
            switch (r)
            {
                case Role.C: case Role.LG: case Role.RG: case Role.LT: case Role.RT: return 5.2f;
                case Role.DTL: case Role.DTR: return 5.6f;
                case Role.DEL: case Role.DER: case Role.TE: return 6.3f;
                case Role.QB: return 6.4f;
                case Role.LBL: case Role.MLB: case Role.LBR: return 6.9f;
                case Role.RB: return 7.7f;
                case Role.SL: case Role.SR: return 7.3f;
                default: return 7.6f;   // WR, CB
            }
        }

        static TeamColors WithSkin(TeamColors c, Color32 skin) => new TeamColors
        {
            Helmet = c.Helmet, HelmetStripe = c.HelmetStripe, Jersey = c.Jersey, JerseyTrim = c.JerseyTrim,
            Pants = c.Pants, Socks = c.Socks, Skin = skin, Build = c.Build, Appearance = c.Appearance,
        };

        /// <summary>Start a fresh series: 1st and 10 at losYards, everyone lined up and set.</summary>
        public void SetupDrive(float losYards, bool offenseUp)
        {
            // the offense always attacks up the screen in this build; offenseUp is accepted for the future
            if (off.Count == 0) { StartLine = losYards; return; }
            ApplyTeams();
            los = Mathf.Clamp(losYards, 1f, 99f + 10f);
            firstDown = Mathf.Min(los + 10f, 110f);
            Down = 1;
            ballAcross = FieldSpace.FieldWidth * 0.5f;
            LineUp(true);
        }

        public void SetPaused(bool on) { Paused = on; }
        public void TogglePause() { Paused = !Paused; }

        /// <summary>Snap the ball when everyone is set; after the whistle it hurries everyone to the next line.</summary>
        public void Snap()
        {
            if (Paused || !InputEnabled) return;
            if (Current == State.PreSnap) StartPlay();
            else if (Current == State.Whistle && whistleTime > 0.6f) FinishReturn();
        }

        /// <summary>Where the broadcast camera should look (world units).</summary>
        public Vector3 CameraFocus()
        {
            if (Current == State.Live)
            {
                Vector2 lead = carrier != null ? carrier.vel * 0.25f : Vector2.zero;
                return FieldSpace.ToWorld(Mathf.Min(ballPos.y + 3.5f + lead.y, 118f), ballPos.x * 0.7f + FieldSpace.FieldWidth * 0.15f + lead.x);
            }
            if (Current == State.Whistle && whistleTime < 1.6f && !resetToStart)
                return FieldSpace.ToWorld(ballPos.y + 2f, ballPos.x * 0.7f + FieldSpace.FieldWidth * 0.15f);
            return FieldSpace.ToWorld(los + 3f, FieldSpace.FieldWidth * 0.5f);
        }

        // ------------------------------------------------------------------ line up

        Vector2 SpotFor(Agent a, float line)
        {
            Vector2 o = a.offense ? OffenseSpots[a.index] : DefenseSpots[a.index];
            float x = Mathf.Clamp(ballAcross + o.x, 1.5f, FieldSpace.FieldWidth - 1.5f);
            return new Vector2(x, line + o.y);
        }

        void LineUp(bool teleport)
        {
            foreach (var a in all)
            {
                a.spot = SpotFor(a, los);
                a.engaged = null; a.target = null; a.triedTackle = false; a.cooldown = 0f;
                a.actor.HasBall = false;
                if (teleport) { a.pos = a.spot; a.vel = Vector2.zero; a.actor.Teleport(a.pos); }
                SetStance(a);
            }
            carrier = null; tackler = null; holder = null;
            ball = BallState.Center;
            ballPos = new Vector2(ballAcross, los);
            Current = State.PreSnap;
            userAgent = userOnOffense ? off[(int)Role.RB] : def[(int)Role.MLB - 11];
            Status = DownText();
            PlaceLines();
        }

        void SetStance(Agent a)
        {
            a.mode = Mode.Set;
            a.actor.Facing = a.homeFacing;
            a.actor.Play(a.stance);
        }

        // ------------------------------------------------------------------ the play

        void StartPlay()
        {
            Current = State.Live;
            playTime = 0f;
            handedOff = false; userTookOver = false; spotPlaced = false; resetToStart = false;
            float[] holes = { 1.0f, -2.6f, 4.3f, -4.6f };
            holeX = holes[rng.Next(holes.Length)];
            foreach (var a in all)
            {
                a.mode = Mode.Free; a.modeTime = 0f; a.engageTime = 0f; a.triedTackle = false;
                a.target = a.offense && BlockAssign[a.index] >= 0 ? def[BlockAssign[a.index]] : null;
                a.actor.Locomote(a.offense ? (PlayerFacing?)null : PlayerFacing.Down);
            }
            ball = BallState.Snap;
            Status = "";
            PlayStarted?.Invoke();
        }

        void Update()
        {
            if (off.Count == 0) return;
            if (Paused) { Status = "PAUSED"; return; }
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);

            if (Current == State.Live) { playTime += dt; UpdateLive(dt); }
            else if (Current == State.Whistle) { whistleTime += dt; UpdateWhistle(dt); }
            else { UpdatePreSnap(dt); Status = DownText(); }

            foreach (var a in all) { a.actor.MoveTo(a.pos, dt); a.actor.Tick(dt); }
            UpdateBall();
            UpdateRing(dt);
        }

        void UpdatePreSnap(float dt)
        {
            foreach (var a in all)
            {
                a.vel = Vector2.zero;
                if (a.mode != Mode.Set) SetStance(a);
            }
        }

        Agent QB => off[(int)Role.QB];
        Agent RB => off[(int)Role.RB];

        void UpdateLive(float dt)
        {
            // ---- the ball: snap, catch, handoff
            if (ball == BallState.Snap && playTime >= 0.32f) { ball = BallState.Held; holder = QB; QB.actor.HasBall = true; }

            foreach (var a in off) UpdateOffense(a, dt);
            foreach (var a in def) UpdateDefense(a, dt);
            UpdateBlocks(dt);
            foreach (var a in all) a.modeTime += dt;

            // ---- end of the play
            if (carrier != null && carrier.mode == Mode.Carrier)
            {
                if (carrier.pos.x < 0.2f || carrier.pos.x > FieldSpace.FieldWidth - 0.2f) { Whistle(false, true); return; }
                if (carrier.pos.y >= 110f) { Whistle(true, false); return; }
            }
            if (carrier != null && carrier.mode == Mode.Falling && carrier.modeTime > 0.42f) { Whistle(false, false); return; }
            if (playTime > 14f) Whistle(false, false);
        }

        // ---------------- offense

        void UpdateOffense(Agent a, float dt)
        {
            switch (a.mode)
            {
                case Mode.Engaged: return;   // moved by UpdateBlocks
                case Mode.Carrier: RunCarrier(a, dt); return;
                case Mode.Falling: Slide(a, dt, 3.2f); if (a.actor.AnimationDone) a.actor.Play(PlayerPose.Ground); return;
                case Mode.Ground: a.vel = Vector2.zero; return;
                case Mode.Diving: Slide(a, dt, 4f); if (a.actor.AnimationDone) { a.mode = Mode.Ground; a.actor.Play(PlayerPose.Ground); } return;
            }

            if (a.role == Role.QB)
            {
                if (playTime < 0.32f) { a.vel = Vector2.zero; a.actor.Play(PlayerPose.StanceQB); return; }
                if (!handedOff)
                {
                    // catch, ride the mesh, give it to the back
                    a.actor.Facing = holeX > 0 ? PlayerFacing.Right : PlayerFacing.Left;
                    a.actor.Play(PlayerPose.Handoff);
                    a.vel = Vector2.zero;
                    if (playTime > 0.72f && Vector2.Distance(RB.pos, a.pos) < 1.6f || playTime > 1.0f) HandOff();
                    return;
                }
                // carry out the fake the other way, then watch
                Vector2 dir = new Vector2(holeX > 0 ? -1f : 1f, -0.3f).normalized;
                Steer(a, playTime < 2.2f ? dir * 3.4f : Vector2.zero, dt);
                a.actor.Locomote();
                return;
            }

            if (a.role == Role.RB)
            {
                // run to the mesh point beside the QB
                Vector2 mesh = QB.pos + new Vector2(Mathf.Sign(holeX) * 0.9f, 0.5f);
                Vector2 to = mesh - a.pos;
                if (playTime < 0.12f) { a.actor.Play(PlayerPose.StanceTwo); return; }
                Steer(a, to.magnitude > 0.2f ? to.normalized * Mathf.Min(5.5f, to.magnitude * 6f) : Vector2.zero, dt);
                a.actor.Locomote();
                return;
            }

            // blockers
            if (a.role == Role.C && playTime < 0.15f) { a.actor.Play(PlayerPose.StanceCenter); return; }
            bool wr = a.role == Role.WRL || a.role == Role.WRR || a.role == Role.Slot;
            if (wr && playTime < 0.35f) { Steer(a, new Vector2(0, 4f), dt); a.actor.Locomote(); return; }
            a.cooldown -= dt;
            if (a.target == null || a.target.mode == Mode.Ground || a.target.mode == Mode.Diving || (a.target.engaged != null && a.target.engaged != a))
                a.target = a.cooldown > 0f ? null : FindBlockTarget(a);
            if (a.target != null)
            {
                Agent t = a.target;
                // get between the defender and the ball
                Vector2 ballP = ballPos;
                Vector2 aim = t.pos + (ballP - t.pos).normalized * 0.9f;
                Vector2 to = aim - a.pos;
                float sp = wr ? a.maxSpeed * 0.85f : a.maxSpeed * 0.8f;
                Steer(a, to.magnitude > 0.05f ? to.normalized * Mathf.Min(sp, to.magnitude * 5f + 1f) : Vector2.zero, dt);
                a.actor.Locomote();
                if (Vector2.Distance(a.pos, t.pos) < 1.15f && t.engaged == null && t.mode == Mode.Free) Engage(a, t);
                return;
            }
            // nobody to block: drift with the play a few yards behind the ball
            Vector2 follow = new Vector2(ballPos.x + (a.pos.x - ballPos.x) * 0.8f, Mathf.Min(ballPos.y - 1.5f, a.pos.y + 3f)) - a.pos;
            Steer(a, follow.magnitude > 1f ? follow.normalized * 2.4f : Vector2.zero, dt);
            a.actor.Locomote();
        }

        Agent FindBlockTarget(Agent a)
        {
            Agent best = null; float bestD = 4.5f;
            foreach (var d in def)
            {
                if (d.mode != Mode.Free || d.engaged != null) continue;
                if (d.pos.y < a.pos.y - 1.5f) continue;   // do not chase a man who is already past
                float dd = Vector2.Distance(d.pos, a.pos);
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best;
        }

        void HandOff()
        {
            handedOff = true;
            QB.actor.HasBall = false;
            RB.actor.HasBall = true;
            holder = RB; carrier = RB;
            RB.mode = Mode.Carrier; RB.modeTime = 0f;
            QB.actor.Locomote();
        }

        void RunCarrier(Agent a, float dt)
        {
            Vector2 stick = ReadStick();
            bool user = UserControlsCarrier && userOnOffense && InputEnabled && a == userAgent;
            if (user && stick.sqrMagnitude > 0.06f) userTookOver = true;
            Vector2 desired;
            if (user && userTookOver)
            {
                float sp = a.maxSpeed * (SprintHeld() ? 1.0f : 0.9f);
                desired = stick.sqrMagnitude > 0.06f ? stick.normalized * sp * Mathf.Clamp01(stick.magnitude * 1.2f) : Vector2.zero;
            }
            else desired = AiRunDirection(a) * a.maxSpeed * (a.modeTime < 0.4f ? 0.8f : 1f);
            Steer(a, desired, dt, a.accel);
            a.actor.Locomote();
        }

        Vector2 AiRunDirection(Agent a)
        {
            // before the line: hit the called hole; past it: get upfield, slip away from free defenders
            Vector2 dir;
            if (a.pos.y < los + 0.5f)
            {
                Vector2 hole = new Vector2(ballAcross + holeX, los + 1.5f);
                dir = (hole - a.pos).normalized;
            }
            else dir = new Vector2(0f, 1f);
            Vector2 push = Vector2.zero;
            foreach (var d in def)
            {
                if (d.mode != Mode.Free) continue;
                Vector2 rel = a.pos - d.pos;
                float dist = rel.magnitude;
                if (dist > 6f || dist < 0.01f) continue;
                if (d.pos.y < a.pos.y - 1f) continue;   // already behind him
                float w = (6f - dist) / 6f;
                push += new Vector2(rel.x, 0f).normalized * w * 1.3f + rel.normalized * w * 0.3f;
            }
            foreach (var d in def)
            {
                if (d.mode != Mode.Engaged) continue;
                Vector2 rel = a.pos - d.pos; float dist = rel.magnitude;
                if (dist < 1.6f && dist > 0.01f) push += rel.normalized * (1.6f - dist) * 1.2f;   // do not run into the pile at the line
            }
            // stay inside the field
            if (a.pos.x < 4f) push.x += (4f - a.pos.x) * 0.4f;
            if (a.pos.x > FieldSpace.FieldWidth - 4f) push.x -= (a.pos.x - (FieldSpace.FieldWidth - 4f)) * 0.4f;
            Vector2 v = dir + push;
            if (v.y < 0.25f && a.pos.y >= los + 0.5f) v.y = 0.25f;   // keep moving forward
            return v.sqrMagnitude < 1e-4f ? Vector2.up : v.normalized;
        }

        // ---------------- defense

        void UpdateDefense(Agent a, float dt)
        {
            switch (a.mode)
            {
                case Mode.Engaged: return;
                case Mode.Diving:
                    Slide(a, dt, 3.6f);
                    if (carrier != null && carrier.mode == Mode.Carrier && a.modeTime < 0.32f && Vector2.Distance(a.pos, carrier.pos) < 1.0f)
                    {
                        if (Roll(0.68f + a.strength * 0.15f)) Tackle(a); else a.modeTime = 0.4f;   // missed: he goes down
                    }
                    if (a.actor.AnimationDone) { a.mode = Mode.Ground; a.groundUntil = playTime + 0.5f + (float)rng.NextDouble() * 0.5f; a.actor.Play(PlayerPose.Ground); }
                    return;
                case Mode.Falling:
                    if (carrier != null) a.pos = Vector2.Lerp(a.pos, carrier.pos + new Vector2(0.3f, -0.6f), dt * 8f);
                    if (a.actor.AnimationDone) a.actor.Play(PlayerPose.Ground);
                    return;
                case Mode.Ground:
                    a.vel = Vector2.zero;
                    if (playTime > a.groundUntil) { a.mode = Mode.GettingUp; a.modeTime = 0f; a.actor.Play(PlayerPose.GetUp, true); }
                    return;
                case Mode.GettingUp:
                    a.vel = Vector2.zero;
                    if (a.actor.AnimationDone) { a.mode = Mode.Free; a.triedTackle = false; a.actor.Locomote(); }
                    return;
            }

            Role r = a.role;
            Vector2 target = carrier != null ? carrier.pos : (holder != null ? holder.pos : ballPos);
            bool user = a == userAgent && !userOnOffense && InputEnabled;
            Vector2 stick = user ? ReadStick() : Vector2.zero;

            if (user && stick.sqrMagnitude > 0.06f)
            {
                Steer(a, stick.normalized * a.maxSpeed * (SprintHeld() ? 1f : 0.9f), dt);
                a.actor.Locomote();
            }
            else if (IsLineman(r) && playTime < 0.12f) { a.actor.Play(PlayerPose.StanceThree); return; }
            else if ((r == Role.CBL || r == Role.CBR) && playTime < 0.75f)
            {
                Steer(a, new Vector2(0f, 3.2f), dt);           // backpedal, eyes on the quarterback
                a.actor.Locomote(PlayerFacing.Down);
            }
            else if ((r == Role.SL || r == Role.SR) && playTime < 0.55f)
            {
                Steer(a, new Vector2(0f, 1.6f), dt);
                a.actor.Locomote(PlayerFacing.Down);
            }
            else if ((r == Role.LBL || r == Role.MLB || r == Role.LBR) && playTime < 0.45f)
            {
                Steer(a, new Vector2(Mathf.Clamp(target.x - a.pos.x, -1f, 1f) * 2.2f, -0.6f), dt);   // read step and shuffle
                a.actor.Locomote(PlayerFacing.Down);
            }
            else
            {
                // pursuit: take an angle on the ball carrier
                Vector2 tv = carrier != null ? carrier.vel : Vector2.zero;
                float dist = Vector2.Distance(a.pos, target);
                float lead = Mathf.Clamp(dist / Mathf.Max(1f, a.maxSpeed), 0f, 0.9f);
                Vector2 aim = target + tv * lead;
                Vector2 to = aim - a.pos;
                Steer(a, to.magnitude > 0.05f ? to.normalized * a.maxSpeed : Vector2.zero, dt);
                a.actor.Locomote();
            }

            // tackle attempts
            if (carrier != null && carrier.mode == Mode.Carrier && !a.triedTackle && a.mode == Mode.Free)
            {
                float d = Vector2.Distance(a.pos, carrier.pos);
                if (d < 0.85f)
                {
                    a.triedTackle = true;
                    if (Roll(0.74f + a.strength * 0.12f)) Tackle(a);
                    else { a.mode = Mode.Diving; a.modeTime = 0.4f; a.actor.Play(PlayerPose.Dive, true); }   // whiffs and falls
                }
                else if (d < 2.0f && Vector2.Dot((carrier.pos - a.pos).normalized, carrier.vel.normalized) > -0.2f && Roll(dt * 5f))
                {
                    // he is getting away: lay out
                    a.triedTackle = true;
                    a.mode = Mode.Diving; a.modeTime = 0f;
                    Vector2 dir = (carrier.pos + carrier.vel * 0.2f - a.pos).normalized;
                    a.vel = dir * Mathf.Max(a.vel.magnitude, 7.5f);
                    a.actor.Facing = FacingOf(dir, a.actor.Facing);
                    a.actor.Play(PlayerPose.Dive, true);
                }
            }
        }

        void Tackle(Agent t)
        {
            if (carrier == null || carrier.mode != Mode.Carrier) return;
            tackler = t;
            carrier.mode = Mode.Falling; carrier.modeTime = 0f;
            carrier.actor.Facing = FacingOf(carrier.vel, carrier.actor.Facing);
            carrier.actor.Play(PlayerPose.Fall, true);
            t.mode = Mode.Falling; t.modeTime = 0f;
            t.actor.Facing = FacingOf(carrier.pos - t.pos, t.actor.Facing);
            t.actor.Play(PlayerPose.Dive, true);
            // the hit takes some speed off the runner; he falls forward with what is left
            carrier.vel *= 0.6f;
        }

        // ---------------- blocks

        void Engage(Agent blocker, Agent d)
        {
            blocker.mode = Mode.Engaged; d.mode = Mode.Engaged;
            blocker.engaged = d; d.engaged = blocker;
            blocker.engageTime = 0f;
            bool wr = blocker.role == Role.WRL || blocker.role == Role.WRR || blocker.role == Role.Slot;
            float edge = blocker.strength - d.strength;
            blocker.shedTime = Mathf.Max(0.5f, (wr ? 1.4f : 2.2f) + edge * 3f + (float)(rng.NextDouble() * 2.4 - 0.8));
            blocker.actor.Play(PlayerPose.Block, true);
            d.actor.Play(PlayerPose.Block, true);
        }

        void UpdateBlocks(float dt)
        {
            foreach (var b in off)
            {
                if (b.mode != Mode.Engaged || b.engaged == null) continue;
                Agent d = b.engaged;
                b.engageTime += dt;
                Vector2 mid = (b.pos + d.pos) * 0.5f;
                Vector2 axis = (d.pos - b.pos);
                axis = axis.sqrMagnitude < 1e-4f ? Vector2.up : axis.normalized;
                // the stronger man moves the pile; the defender fights toward the ball
                bool winning = b.engageTime < b.shedTime * 0.6f;
                Vector2 drift = axis * (winning ? 0.9f : -0.6f);
                drift.x += Mathf.Clamp(ballPos.x - mid.x, -1f, 1f) * 0.35f;
                float wobble = Mathf.Sin((b.engageTime + b.index) * 7f) * 0.15f;
                mid += (drift + new Vector2(wobble, 0f)) * dt;
                b.pos = mid - axis * 0.5f; d.pos = mid + axis * 0.5f;
                b.vel = d.vel = drift;
                b.actor.Facing = FacingOf(axis, b.actor.Facing);
                d.actor.Facing = FacingOf(-axis, d.actor.Facing);
                bool runnerClose = carrier != null && carrier.mode == Mode.Carrier && Vector2.Distance(carrier.pos, d.pos) < 1.3f;
                if (b.engageTime > b.shedTime || (runnerClose && Roll(dt * 2.5f)))
                {
                    // shed: the defender gets off the block, the blocker stumbles a moment
                    d.engaged = null; b.engaged = null;
                    d.mode = Mode.Free; b.mode = Mode.Free;
                    b.target = null; b.cooldown = 0.6f;
                    d.vel = (ballPos - d.pos).normalized * 2f;
                    b.actor.Locomote(); d.actor.Locomote();
                }
            }
        }

        // ------------------------------------------------------------------ whistle and the walk back

        void Whistle(bool touchdown, bool outOfBounds)
        {
            Current = State.Whistle;
            whistleTime = 0f;
            float start = los;
            float end = carrier != null ? carrier.pos.y : ballPos.y;
            var r = new PlayResult { StartSpot = start, OutOfBounds = outOfBounds, Touchdown = touchdown };
            if (touchdown) end = 110f;
            end = Mathf.Clamp(end, 0f, 110f);
            r.EndSpot = end;
            r.Yards = Mathf.RoundToInt(end - start);
            if (carrier != null) ballAcross = Mathf.Clamp(carrier.pos.x, FieldSpace.ProHashFromSideline, FieldSpace.FieldWidth - FieldSpace.ProHashFromSideline);

            resetToStart = false;
            if (touchdown)
            {
                r.Text = "TOUCHDOWN";
                resetToStart = true;
            }
            else if (end <= 10f)
            {
                r.Safety = true; r.Text = "SAFETY"; resetToStart = true;
            }
            else
            {
                float newLos = Mathf.Clamp(Mathf.Round(end), 11f, 109f);
                if (newLos >= firstDown)
                {
                    r.FirstDown = true;
                    los = newLos; Down = 1; firstDown = Mathf.Min(los + 10f, 110f);
                }
                else
                {
                    los = newLos; Down++;
                    if (Down > 4) { r.TurnoverOnDowns = true; resetToStart = true; }
                }
                r.Text = r.TurnoverOnDowns ? "TURNOVER ON DOWNS" : outOfBounds ? "Out of bounds, " + GainText(r.Yards) : GainText(r.Yards);
                if (r.FirstDown) r.Text = "FIRST DOWN";
            }
            if (resetToStart)
            {
                los = StartLine; Down = 1; firstDown = los + 10f; ballAcross = FieldSpace.FieldWidth * 0.5f;
            }
            pending = r;
            LastResult = r;
            Status = r.Text;

            // the pile: defenders right on top of it jump in
            foreach (var a in def)
            {
                if (a.mode != Mode.Free || carrier == null) continue;
                float d = Vector2.Distance(a.pos, carrier.pos);
                if (d < 2.4f && !touchdown && !outOfBounds && Roll(0.55f))
                {
                    a.mode = Mode.Diving; a.modeTime = 0f;
                    Vector2 dir = (carrier.pos - a.pos).normalized;
                    a.vel = dir * 5f;
                    a.actor.Facing = FacingOf(dir, a.actor.Facing);
                    a.actor.Play(PlayerPose.Dive, true);
                }
            }
            foreach (var a in all)
            {
                if (a.mode == Mode.Engaged) { a.mode = Mode.Free; a.engaged = null; a.actor.Locomote(); }
                a.groundUntil = 1.3f + (float)rng.NextDouble() * 0.6f;
                a.arrived = false;
            }
            if (carrier != null) carrier.groundUntil = 1.5f;
            PlayEnded?.Invoke(r);
        }

        static string GainText(int y)
        {
            if (y == 0) return "No gain";
            if (y < 0) return "Loss of " + (-y) + (y == -1 ? " yard" : " yards");
            return "Gain of " + y + (y == 1 ? " yard" : " yards");
        }

        void UpdateWhistle(float dt)
        {
            bool td = pending.Touchdown;
            if (!spotPlaced && whistleTime > 1.4f)
            {
                spotPlaced = true;
                if (!resetToStart)
                {
                    ball = BallState.Ground; holder = null;
                    ballPos = new Vector2(ballAcross, los);
                    foreach (var a in all) a.actor.HasBall = false;
                }
                PlaceLines();
                foreach (var a in all) a.spot = SpotFor(a, los);
            }
            if (resetToStart && whistleTime > (td ? 3.6f : 2.2f)) { FinishReturn(); return; }
            if (whistleTime > 12f) { FinishReturn(); return; }   // never leave anyone stuck

            bool everyoneSet = true;
            foreach (var a in all)
            {
                switch (a.mode)
                {
                    case Mode.Falling:
                        Slide(a, dt, 3.2f);
                        if (a.actor.AnimationDone || a.actor.Pose == PlayerPose.Ground) { a.mode = Mode.Ground; a.actor.Play(PlayerPose.Ground); }
                        everyoneSet = false; continue;
                    case Mode.Diving:
                        Slide(a, dt, 4f);
                        if (a.actor.AnimationDone || a.actor.Pose == PlayerPose.Ground) { a.mode = Mode.Ground; a.actor.Play(PlayerPose.Ground); }
                        everyoneSet = false; continue;
                    case Mode.Ground:
                        a.vel = Vector2.zero;
                        if (whistleTime > a.groundUntil) { a.mode = Mode.GettingUp; a.actor.Play(PlayerPose.GetUp, true); }
                        everyoneSet = false; continue;
                    case Mode.GettingUp:
                        if (a.actor.AnimationDone) { a.mode = Mode.Returning; a.modeTime = 0f; a.actor.Locomote(); }
                        everyoneSet = false; continue;
                    case Mode.Celebrate:
                        Steer(a, Vector2.zero, dt, 6f);
                        everyoneSet = false; continue;
                    case Mode.Set:
                        continue;
                }

                if (td && a == carrier)
                {
                    Steer(a, Vector2.zero, dt, 6f);
                    if (a.vel.magnitude < 0.6f) { a.mode = Mode.Celebrate; a.actor.Play(PlayerPose.Celebrate, true); }
                    else a.actor.Locomote();
                    everyoneSet = false; continue;
                }
                if (whistleTime < 1.1f || !spotPlaced)
                {
                    // momentum carries everyone a few steps, then they pull up and look at the ball
                    Steer(a, Vector2.zero, dt, 7f);
                    a.actor.Locomote();
                    if (a.vel.magnitude < 0.3f) a.actor.Facing = FacingOf(ballPos - a.pos, a.actor.Facing);
                    everyoneSet = false; continue;
                }
                // walk back to the new line (jog if it is a long way)
                a.mode = Mode.Returning;
                Vector2 to = a.spot - a.pos;
                float dist = to.magnitude;
                if (dist < 0.12f)
                {
                    a.pos = a.spot; a.vel = Vector2.zero;
                    if (!a.arrived) { a.arrived = true; a.setDelay = (float)rng.NextDouble() * 0.3f; }
                    a.actor.Facing = a.homeFacing;
                    a.actor.Locomote();
                    continue;
                }
                everyoneSet = false;
                float hurry = whistleTime > 8f ? 1.8f : 1f;
                float speed = (dist > 9f ? 4.2f : dist > 3f ? 2.3f : Mathf.Max(0.8f, dist * 0.9f)) * hurry;
                Steer(a, to / dist * speed, dt, 6f);
                a.actor.Locomote();
            }
            if (everyoneSet) FinishReturn();
        }

        void FinishReturn()
        {
            if (!spotPlaced) { spotPlaced = true; PlaceLines(); }
            foreach (var a in all) { a.spot = SpotFor(a, los); a.pos = a.spot; a.vel = Vector2.zero; a.actor.Teleport(a.pos); }
            LineUp(false);
        }

        // ------------------------------------------------------------------ helpers

        void Steer(Agent a, Vector2 desired, float dt, float accel = -1f)
        {
            float acc = accel > 0f ? accel : a.accel;
            a.vel = Vector2.MoveTowards(a.vel, desired, acc * dt);
            a.pos += a.vel * dt;
        }

        void Slide(Agent a, float dt, float friction)
        {
            a.vel *= Mathf.Exp(-friction * dt);
            a.pos += a.vel * dt;
        }

        bool Roll(float p) => rng.NextDouble() < p;

        static PlayerFacing FacingOf(Vector2 v, PlayerFacing fallback)
        {
            if (v.sqrMagnitude < 1e-4f) return fallback;
            float a = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            if (a < 0f) a += 360f;
            return (PlayerFacing)(Mathf.FloorToInt((a + 22.5f) / 45f) % 8);
        }

        string DownText()
        {
            string d = Down == 1 ? "1st" : Down == 2 ? "2nd" : Down == 3 ? "3rd" : "4th";
            return d + " & " + (GoalToGo ? "Goal" : ToGo.ToString());
        }

        static Vector2 ReadStick()
        {
            Vector2 v = Vector2.zero;
            var gp = Gamepad.current;
            if (gp != null)
            {
                v = gp.leftStick.ReadValue();
                if (v.sqrMagnitude < 0.04f) v = gp.dpad.ReadValue();
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                Vector2 k = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1f;
                if (k.sqrMagnitude > 0f) v = k.normalized;
            }
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        static bool SprintHeld()
        {
            var gp = Gamepad.current;
            if (gp != null && (gp.rightTrigger.ReadValue() > 0.4f)) return true;
            var kb = Keyboard.current;
            return kb != null && kb.leftShiftKey.isPressed;
        }

        void UpdateBall()
        {
            Vector2 p = ballPos;
            float lift = 0f;
            bool show = true;
            Agent c = off[(int)Role.C];
            switch (ball)
            {
                case BallState.Center:
                    p = new Vector2(ballAcross, los);
                    show = true;             // the indexed center stance has no baked football
                    break;
                case BallState.Snap:
                {
                    float t = Mathf.Clamp01(playTime / 0.32f);
                    Vector2 from = c.pos + new Vector2(0f, 0.6f), to = QB.pos + new Vector2(0f, 0.3f);
                    p = Vector2.Lerp(from, to, t);
                    lift = 0.4f + Mathf.Sin(t * Mathf.PI) * 0.7f;
                    break;
                }
                case BallState.Held:
                    if (holder != null) p = holder.pos;
                    show = false;            // drawn in the holder's arms
                    break;
                case BallState.Ground:
                    break;
            }
            ballPos = p;
            ballSr.enabled = show;
            ballSr.sprite = PlayerSprites.Football(ball != BallState.Snap);
            Vector3 w = FieldSpace.ToWorld(p.y, p.x);
            w.y += lift;
            ballSr.transform.position = FieldSpace.SnapToPixel(w);
        }

        void UpdateRing(float dt)
        {
            ringTime += dt;
            Agent u = userAgent;
            bool show = u != null && InputEnabled && u.mode != Mode.Ground && (Current != State.Whistle || whistleTime < 1.2f);
            if (Current == State.Live && userOnOffense && u == RB && !handedOff) show = true;
            ringSr.enabled = show;
            if (!show) return;
            ringSr.sprite = ringFrames[(int)(ringTime * 3f) % 2];
            ringSr.transform.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(u.pos.y, u.pos.x));
        }

        static Sprite RingSprite(bool pulse)
        {
            const int w = 25, h = 11;
            var c = new PixelCanvas(w, h, new Color32(0, 0, 0, 0));
            var lit = pulse ? new Color32(255, 236, 120, 255) : new Color32(250, 214, 60, 255);
            var dark = new Color32(120, 86, 10, 200);
            float rx = 11.0f, ry = 4.4f, cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float dxi = (x + 0.5f - cx) / (rx - 1.6f), dyi = (y + 0.5f - cy) / (ry - 1.4f);
                    float ri = Mathf.Sqrt(dxi * dxi + dyi * dyi);
                    if (r <= 1f && ri > 1f) c.Set(x, y, lit);
                    else if (r > 1f && r <= 1.14f) c.Set(x, y, dark);
                }
            return c.ToSprite(new Vector2(0.5f, 0.5f), "Selection Ring");
        }

        IEnumerator Prewarm()
        {
            // only the strips the first snap needs (forward runs), a few per frame
            foreach (var a in all)
            {
                var fwd = a.offense ? new[] { PlayerFacing.Up, PlayerFacing.UpLeft, PlayerFacing.UpRight }
                                    : new[] { PlayerFacing.Down, PlayerFacing.DownLeft, PlayerFacing.DownRight };
                foreach (var f in fwd) PlayerSprites.Strip(a.actor.Colors, PlayerPose.Run, f, a.actor.Number, a.role == Role.RB);
                yield return null;
            }
        }

        void PlaceLines()
        {
            losLine.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(los, FieldSpace.FieldWidth * 0.5f));
            firstDownLine.gameObject.SetActive(firstDown < 110f);
            firstDownLine.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(firstDown, FieldSpace.FieldWidth * 0.5f));
        }

        Transform MakeLine(string name, Color32 color)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), FieldSpace.PixelsPerUnit);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(FieldSpace.FieldPixelsAcross, 2f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 1;   // on the grass, under everyone standing on it
            return go.transform;
        }
    }
}
