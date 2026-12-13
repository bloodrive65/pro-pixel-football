using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Turns cached PixelCanvas art into Unity sprites once and destroys them with its owner.
    /// (Runtime textures are not kept in a static cache: a scene load would unload them under us.)
    /// </summary>
    public class CanvasSpriteCache
    {
        readonly Dictionary<PixelCanvas, Sprite> map = new Dictionary<PixelCanvas, Sprite>();

        public Sprite Get(PixelCanvas c, Vector2 pivot01, string name = "Pixel Art")
        {
            if (c == null) return null;
            if (!map.TryGetValue(c, out var s) || s == null)
            {
                s = c.ToSprite(pivot01, name);
                map[c] = s;
            }
            return s;
        }

        public void Clear()
        {
            foreach (var s in map.Values)
            {
                if (s == null) continue;
                var tex = s.texture;
                UnityEngine.Object.Destroy(s);
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            map.Clear();
        }
    }

    /// <summary>
    /// Pregame coin toss at midfield. Stages the referee, three captains per team facing each other across the
    /// middle of the field (visitors on the left, home on the right, like the reference), field cameramen, and
    /// the coin with its arc and ground shadow. The rules, pacing and dialogue box live in <see cref="CoinTossScreen"/>.
    ///
    /// Usage (GameDayDirector): AddComponent, call Stage() early so the camera of the pregame intro already sees
    /// the captains at midfield, aim the camera at FocusPoint, then Begin(host, onFinished). Begin cleans up
    /// all world objects itself right before calling onFinished.
    /// </summary>
    public class CoinToss : MonoBehaviour
    {
        // captain spots: (across, along) in yards from the center of the 50, front-most last
        public static readonly Vector2[] AwaySpots = { new Vector2(-3.9f, 2.3f), new Vector2(-4.9f, 0.4f), new Vector2(-3.9f, -1.5f) };
        public static readonly Vector2[] HomeSpots = { new Vector2(3.9f, 2.3f), new Vector2(4.9f, 0.4f), new Vector2(3.9f, -1.5f) };
        public static readonly Vector2[] CameraSpots = { new Vector2(10.5f, 7.0f), new Vector2(-8.5f, -6.0f), new Vector2(8.0f, -6.2f) };
        public static readonly bool[] CameraFacesRight = { false, true, false };

        /// <summary>Where the camera should look during the toss (world units): the group sits a bit above center, the dialogue box below.</summary>
        public static Vector3 FocusPoint => Mid(0f, -1.8f);

        public bool Staged { get; private set; }
        public CoinTossScreen Screen { get; private set; }

        readonly CanvasSpriteCache sprites = new CanvasSpriteCache();
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<Captain> captains = new List<Captain>();
        SpriteRenderer refSr, coinSr, shadowSr;
        readonly List<SpriteRenderer> cameramen = new List<SpriteRenderer>();
        float clock;
        UiHost host;
        Action finished;

        class Captain
        {
            public SpriteRenderer Sr;
            public TeamColors Colors;
            public bool Home;
            public int Number;
            public int Index;
            public float Phase;
        }

        static Vector3 Mid(float across, float along) =>
            FieldSpace.ToWorld(FieldSpace.FieldLength * 0.5f + along, FieldSpace.FieldWidth * 0.5f + across);

        // =====================================================================
        // Staging
        // =====================================================================

        /// <summary>Puts the officials, captains and cameramen at midfield (safe to call more than once).</summary>
        public void Stage()
        {
            if (Staged) return;
            Staged = true;
            Team away = MatchSetup.Away, home = MatchSetup.Home;

            refSr = Spawn("Referee", RefSpotWorld(), sprites.Get(OfficialsArt.Referee(RefPose.Stand), OfficialsArt.RefPivot, "Referee"), true);

            AddCaptains(away, false, AwaySpots);
            AddCaptains(home, true, HomeSpots);

            for (int i = 0; i < CameraSpots.Length; i++)
            {
                var sr = Spawn("Cameraman " + (i + 1), Mid(CameraSpots[i].x, CameraSpots[i].y),
                    sprites.Get(OfficialsArt.Cameraman(CameraFacesRight[i], 0), OfficialsArt.CamPivot, "Cameraman"), true);
                cameramen.Add(sr);
            }

            coinSr = Spawn("Coin", Vector3.zero, null, false);
            shadowSr = Spawn("Coin Shadow", Vector3.zero, null, false);
            shadowSr.sortingOrder = 2;              // on the grass, above the painted lines
            coinSr.enabled = shadowSr.enabled = false;
            LateUpdate();
        }

        static Vector3 RefSpotWorld() => Mid(CoinTossScreen.RefSpot.x, CoinTossScreen.RefSpot.y);

        void AddCaptains(Team team, bool home, Vector2[] spots)
        {
            var numbers = CaptainNumbers(team);
            for (int i = 0; i < spots.Length; i++)
            {
                var colors = Uniforms.For(team,home);
                var player = team?.Roster?.Find(p=>p.Number==numbers[i]);
                if (player!=null)
                {
                    colors.Skin=Uniforms.Skin(player.SkinTone);
                    colors.Appearance=player.AppearanceSeed;
                    colors.Build=player.WeightLbs>=280 ? 1 : player.WeightLbs<200 ? -1 : 0;
                }
                var c = new Captain { Colors = colors, Home = home, Number = numbers[i], Index = i, Phase = i * 0.37f + (home ? 0.2f : 0f) };
                c.Sr = Spawn((home ? "Home" : "Away") + " Captain " + (i + 1), Mid(spots[i].x, spots[i].y), null, true);
                captains.Add(c);
            }
        }

        /// <summary>Team captains: the three best players (one of them the starting quarterback when possible).</summary>
        static int[] CaptainNumbers(Team team)
        {
            var result = new[] { 9, 54, 21 };
            if (team == null || team.Roster == null || team.Roster.Count == 0) return result;
            var list = new List<Player>(team.Roster);
            list.Sort((a, b) => b.Overall.CompareTo(a.Overall));
            var qb = list.Find(p => p.Position == "QB");
            var picked = new List<Player>();
            if (qb != null) picked.Add(qb);
            foreach (var p in list) { if (picked.Count >= 3) break; if (!picked.Contains(p) && p.Position != "K" && p.Position != "P" && p.Position != "LS") picked.Add(p); }
            for (int i = 0; i < picked.Count && i < 3; i++) result[i] = picked[i].Number;
            return result;
        }

        SpriteRenderer Spawn(string name, Vector3 pos, Sprite sprite, bool ysort)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = FieldSpace.SnapToPixel(pos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (ysort && sprite!=null) go.transform.localScale=new Vector3(.78f,.78f,1);
            if (ysort) go.AddComponent<YSort>();
            spawned.Add(go);
            return sr;
        }

        // =====================================================================
        // Sequence
        // =====================================================================

        /// <summary>Runs the toss on the given overlay host, then cleans up and calls onFinished.</summary>
        public void Begin(UiHost ui, Action onFinished)
        {
            Stage();
            host = ui;
            finished = onFinished;
            Team away = MatchSetup.Away, home = MatchSetup.Home;
            Screen = new CoinTossScreen(away, home, MatchSetup.UserIsHome, MatchSetup.Seed);
            Screen.Completed = OnCompleted;
            if (host != null) host.Push(Screen);
        }

        void OnCompleted()
        {
            var s = Screen;
            MatchSetup.CoinTossWinnerId = s.Winner != null ? s.Winner.Id : "";
            MatchSetup.HomeReceivesOpeningKick = s.HomeReceives;
            MatchSetup.WinnerDeferred = s.WinnerChoice == TossChoice.Defer;
            if (host != null && host.Top == s) host.Pop();
            Cleanup();
            var cb = finished;
            finished = null;
            cb?.Invoke();
        }

        /// <summary>Removes everything the toss put on the field.</summary>
        public void Cleanup()
        {
            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            captains.Clear();
            cameramen.Clear();
            refSr = coinSr = shadowSr = null;
            sprites.Clear();
            Staged = false;
        }

        void OnDestroy() => Cleanup();

        // =====================================================================
        // Per frame: pose the world from the screen state
        // =====================================================================

        void LateUpdate()
        {
            if (!Staged) return;
            clock += Time.unscaledDeltaTime;
            var s = Screen;

            if (refSr != null)
                refSr.sprite = sprites.Get(OfficialsArt.Referee(s != null ? s.RefereePose : RefPose.Stand), OfficialsArt.RefPivot, "Referee");

            foreach (var c in captains)
            {
                bool celebrate = s != null && s.WinnerCelebrates && c.Home == s.HomeWon;
                c.Sr.sprite = CaptainSprite(c, celebrate);
            }

            for (int i = 0; i < cameramen.Count; i++)
            {
                int frame = Mathf.FloorToInt((clock + i * 0.9f) / 1.1f) % 2;
                cameramen[i].sprite = sprites.Get(OfficialsArt.Cameraman(CameraFacesRight[i], frame), OfficialsArt.CamPivot, "Cameraman");
            }

            if (coinSr != null)
            {
                bool vis = s != null && s.CoinVisible && !s.Finished;
                coinSr.enabled = shadowSr.enabled = vis;
                if (vis)
                {
                    s.CoinPosition(out Vector2 ground, out float height);
                    Vector3 g = Mid(ground.x, ground.y);
                    if (s.CoinOnGround && height <= 0.01f)
                    {
                        coinSr.sprite = sprites.Get(OfficialsArt.CoinSmallFlat(s.ResultHeads), new Vector2(0.5f, 0.3f), "Coin");
                        shadowSr.enabled = false;
                    }
                    else
                    {
                        coinSr.sprite = sprites.Get(OfficialsArt.CoinSmall(s.CoinSpinFrame), new Vector2(0.5f, 0.5f), "Coin");
                    }
                    coinSr.transform.position = FieldSpace.SnapToPixel(g + new Vector3(0f, height + 0.4f, 0f));
                    int size = height > 4f ? 0 : height > 2.5f ? 1 : height > 1f ? 2 : 3;
                    shadowSr.sprite = sprites.Get(OfficialsArt.CoinShadow(size), new Vector2(0.5f, 0.5f), "Coin Shadow");
                    shadowSr.transform.position = FieldSpace.SnapToPixel(g);
                    // In front of the referee and the captains behind the coin.
                    coinSr.sortingOrder = 10000 - Mathf.RoundToInt(g.y * FieldSpace.PixelsPerUnit) + 4;
                }
            }
        }

        Sprite CaptainSprite(Captain c, bool celebrate)
        {
            // Visitors stand on the left facing right, home on the right facing left, across the logo.
            PlayerPose pose = celebrate ? PlayerPose.Celebrate : PlayerPose.Idle;
            // three-quarter view toward each other so faces and numbers read; the captain nearest the camera turns most
            PlayerFacing facing = c.Home ? (c.Index == 1 ? PlayerFacing.Left : PlayerFacing.DownLeft) : (c.Index == 1 ? PlayerFacing.Right : PlayerFacing.DownRight);
            int count = Mathf.Max(1, PlayerArt.FrameCount(pose));
            float secs = Mathf.Max(0.05f, PlayerArt.FrameSeconds(pose));
            int frame = Mathf.FloorToInt((clock + c.Phase) / secs) % count;
            return PlayerSprites.Get(c.Colors, pose, facing, frame, c.Number);
        }
    }
}
