using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Practice demo: 11 on 11 line up, you snap the ball, the running back carries it upfield
    /// and the defense chases. The camera follows the ball like a broadcast. After the whistle
    /// everyone lines up again at the new spot. Placeholder for the real play engine (issue #3).
    ///
    /// The offense always moves UP the screen (camera behind the offense).
    /// </summary>
    public class PracticePlay : MonoBehaviour
    {
        public Sprite OffenseSprite;   // back view
        public Sprite DefenseSprite;   // front view
        public float StartLine = 35f;  // own 25 (yards from the bottom end line)

        public enum State { PreSnap, Live, Whistle }
        public State Current { get; private set; } = State.PreSnap;
        public bool Paused { get; private set; }
        public float LineOfScrimmage => los;
        public string Status { get; private set; } = "";

        // Formation spots: (yards across from the middle, yards behind/ahead of the line).
        static readonly Vector2[] OffenseSpots =
        {
            new Vector2(0f, -1f), new Vector2(-1.6f, -1.2f), new Vector2(1.6f, -1.2f),   // C, G, G
            new Vector2(-3.2f, -1.4f), new Vector2(3.2f, -1.4f),                          // T, T
            new Vector2(4.9f, -1.6f),                                                     // TE
            new Vector2(-19f, -1.2f), new Vector2(17f, -1.6f),                            // WR, WR
            new Vector2(0f, -4.5f),                                                       // QB (shotgun)
            new Vector2(-1.6f, -5f),                                                      // RB  (index 9 = ball carrier)
            new Vector2(-11f, -1.8f),                                                     // slot WR
        };
        static readonly Vector2[] DefenseSpots =
        {
            new Vector2(-2.4f, 1.5f), new Vector2(0.8f, 1.5f), new Vector2(-4.2f, 1.6f), new Vector2(4.2f, 1.6f), // DL
            new Vector2(-4f, 5f), new Vector2(0f, 5f), new Vector2(4f, 5f),                                // LB
            new Vector2(-18.5f, 6f), new Vector2(16.5f, 6f),                                               // CB
            new Vector2(-8f, 12f), new Vector2(8f, 12f),                                                   // S
        };
        const int Carrier = 9;

        readonly List<Transform> offense = new List<Transform>();
        readonly List<Transform> defense = new List<Transform>();
        Vector2[] offPos, defPos;       // positions in field yards (x = across, y = along)
        float los, playTime, whistleTime, carrierWeave;
        float ballAcross = FieldSpace.FieldWidth * 0.5f;
        Transform losLine, firstDownLine;
        float firstDown;

        void Start()
        {
            los = StartLine;
            firstDown = los + 10f;
            losLine = MakeLine("Line of Scrimmage", new Color32(40, 90, 220, 255));
            firstDownLine = MakeLine("First Down Line", new Color32(250, 212, 40, 255));
            for (int i = 0; i < 11; i++) offense.Add(MakePlayer("Offense " + (i + 1), OffenseSprite));
            for (int i = 0; i < 11; i++) defense.Add(MakePlayer("Defense " + (i + 1), DefenseSprite));
            LineUp();
        }

        public void TogglePause() => Paused = !Paused;

        /// <summary>Snap the ball (pre-snap) or skip ahead to the next play (after the whistle).</summary>
        public void Snap()
        {
            if (Paused) return;
            if (Current == State.PreSnap) { Current = State.Live; playTime = 0f; carrierWeave = Random.Range(0f, 6f); }
            else if (Current == State.Whistle) NextPlay();
        }

        /// <summary>Where the broadcast camera should look (world units).</summary>
        public Vector3 CameraFocus()
        {
            if (Current == State.Live)
            {
                // Follow the ball carrier and look a few yards ahead of him.
                Vector2 c = offPos[Carrier];
                return FieldSpace.ToWorld(c.y + 4f, c.x);
            }
            // Pre-snap / after the whistle: behind the offense, line of scrimmage in the upper part of the screen.
            return FieldSpace.ToWorld(los + 3f, FieldSpace.FieldWidth * 0.5f);
        }

        void Update()
        {
            if (Paused) { Status = "PAUSED"; return; }
            float dt = Time.deltaTime;

            if (Current == State.Live)
            {
                playTime += dt;
                // Ball carrier: takes the handoff, then runs upfield with a little weave.
                Vector2 rb = offPos[Carrier];
                float speed = playTime < 0.4f ? 4f : 8f;
                Vector2 dir = new Vector2(Mathf.Sin((playTime + carrierWeave) * 1.7f) * 0.45f, 1f).normalized;
                rb += dir * speed * dt;
                rb.x = Mathf.Clamp(rb.x, 1f, FieldSpace.FieldWidth - 1f);
                offPos[Carrier] = rb;

                // Linemen push forward a little; receivers run upfield.
                for (int i = 0; i < offPos.Length; i++)
                {
                    if (i == Carrier) continue;
                    float s = i <= 5 ? 1.2f : i == 8 ? 0.3f : 6.5f;
                    offPos[i].y += s * dt;
                }

                // Defense chases the ball carrier.
                bool tackled = false;
                for (int i = 0; i < defPos.Length; i++)
                {
                    Vector2 to = rb - defPos[i];
                    float d = to.magnitude;
                    float s = i < 4 ? (playTime < 1.0f ? 1.5f : 5.5f) : 6.8f;
                    if (d > 0.01f) defPos[i] += to / d * Mathf.Min(s * dt, d);
                    if (d < 0.9f && playTime > 0.8f) tackled = true;
                }

                bool touchdown = rb.y >= 110f;
                if (tackled || touchdown || playTime > 9f)
                {
                    Current = State.Whistle;
                    whistleTime = 0f;
                    float gain = Mathf.Round(Mathf.Min(rb.y, 110f) - los);
                    Status = touchdown ? "TOUCHDOWN" : "Gain of " + gain + (gain == 1 ? " yard" : " yards");
                }
                else Status = "Play is live";
            }
            else if (Current == State.Whistle)
            {
                whistleTime += dt;
                if (whistleTime > 2.5f) NextPlay();
            }
            else Status = "Ready";

            Place();
        }

        void NextPlay()
        {
            Vector2 rb = offPos[Carrier];
            bool touchdown = rb.y >= 110f;
            los = touchdown ? StartLine : Mathf.Clamp(Mathf.Round(rb.y), 11f, 109f);
            ballAcross = Mathf.Clamp(rb.x, FieldSpace.ProHashFromSideline, FieldSpace.FieldWidth - FieldSpace.ProHashFromSideline);
            if (touchdown) ballAcross = FieldSpace.FieldWidth * 0.5f;
            if (touchdown || los >= firstDown) firstDown = Mathf.Min(los + 10f, 110f);
            Current = State.PreSnap;
            LineUp();
        }

        void LineUp()
        {
            offPos = new Vector2[OffenseSpots.Length];
            defPos = new Vector2[DefenseSpots.Length];
            float mid = FieldSpace.FieldWidth * 0.5f;
            for (int i = 0; i < offPos.Length; i++)
            {
                // Linemen and backs line up on the ball; receivers stay near their sideline spots.
                float x = Mathf.Abs(OffenseSpots[i].x) > 8f ? mid + OffenseSpots[i].x : ballAcross + OffenseSpots[i].x;
                offPos[i] = new Vector2(x, los + OffenseSpots[i].y);
            }
            for (int i = 0; i < defPos.Length; i++)
            {
                float x = Mathf.Abs(DefenseSpots[i].x) > 8f ? mid + DefenseSpots[i].x : ballAcross + DefenseSpots[i].x;
                defPos[i] = new Vector2(x, los + DefenseSpots[i].y);
            }
            Place();
        }

        void Place()
        {
            for (int i = 0; i < offense.Count; i++) offense[i].position = Snap(offPos[i], i == Carrier && Current == State.Live);
            for (int i = 0; i < defense.Count; i++) defense[i].position = Snap(defPos[i], Current == State.Live);
            losLine.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(los, FieldSpace.FieldWidth * 0.5f));
            firstDownLine.gameObject.SetActive(firstDown < 110f);
            firstDownLine.position = FieldSpace.SnapToPixel(FieldSpace.ToWorld(firstDown, FieldSpace.FieldWidth * 0.5f));
        }

        Vector3 Snap(Vector2 yards, bool running)
        {
            Vector3 w = FieldSpace.ToWorld(yards.y, yards.x);
            if (running && Mathf.FloorToInt(Time.time * 8f) % 2 == 0) w.y += 1f / FieldSpace.PixelsPerUnit; // tiny run bob
            return FieldSpace.SnapToPixel(w);
        }

        Transform MakePlayer(string name, Sprite sprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            go.AddComponent<YSort>();
            return go.transform;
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
