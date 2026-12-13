using System.Collections.Generic;
using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Unity sprites for PlayerArt frames (Unity only). One texture per animation strip
    /// (uniform + number + pose + facing + ball), built lazily on first use and kept for the session.
    /// The art itself comes from uniform-independent templates, so new uniforms/numbers are cheap.
    /// </summary>
    public static class PlayerSprites
    {
        static readonly Dictionary<string, Sprite[]> strips = new Dictionary<string, Sprite[]>();
        static Sprite ballUp, ballAcross;

        public static Sprite[] Strip(TeamColors colors, PlayerPose pose, PlayerFacing facing, int number, bool hasBall)
        {
            string key = PlayerArt.UniformKey(colors) + "|" + number + "|" + (int)pose + "|" + (int)facing + (hasBall ? "|b" : "");
            if (strips.TryGetValue(key, out var s) && s != null && s.Length > 0 && s[0] != null) return s;

            int n = PlayerArt.FrameCount(pose);
            int w = PlayerArt.W, h = PlayerArt.H, stride = w * n;
            var px = new Color32[stride * h];
            for (int f = 0; f < n; f++)
                PlayerArt.Colorize(PlayerArt.GetTemplate(pose, facing, f, hasBall), colors, number, px, f * w, stride);
            var tex = new Texture2D(stride, h, TextureFormat.RGBA32, false)
            {
                name = "Player " + pose + " " + facing,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);   // no longer readable: halves the memory
            s = new Sprite[n];
            for (int f = 0; f < n; f++)
            {
                s[f] = Sprite.Create(tex, new Rect(f * w, 0, w, h), PlayerArt.Pivot01, FieldSpace.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                s[f].name = tex.name + " " + f;
            }
            strips[key] = s;
            return s;
        }

        public static Sprite Get(TeamColors colors, PlayerPose pose, PlayerFacing facing, int frame, int number, bool hasBall = false)
        {
            var s = Strip(colors, pose, facing, number, hasBall);
            return s[((frame % s.Length) + s.Length) % s.Length];
        }

        /// <summary>The football lying on the field (pointsUp = spotted for the snap).</summary>
        public static Sprite Football(bool pointsUp)
        {
            ref Sprite slot = ref (pointsUp ? ref ballUp : ref ballAcross);
            if (slot != null) return slot;
            var c = PlayerArt.Football(pointsUp, out Vector2 pivot);
            slot = c.ToSprite(pivot, pointsUp ? "Football Spot" : "Football");
            return slot;
        }

        /// <summary>Build the strips a play needs before the first snap so nothing hitches mid-play.</summary>
        public static void Prewarm(TeamColors colors, int number, IList<PlayerPose> poses, IList<PlayerFacing> facings, bool alsoWithBall)
        {
            for (int p = 0; p < poses.Count; p++)
                for (int f = 0; f < facings.Count; f++)
                {
                    Strip(colors, poses[p], facings[f], number, false);
                    if (alsoWithBall) Strip(colors, poses[p], facings[f], number, true);
                }
        }
    }
}
