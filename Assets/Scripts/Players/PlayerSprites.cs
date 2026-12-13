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
            int w = 96, h = 96, stride = w * n;
            var px = new Color32[stride * h];
            for (int f = 0; f < n; f++)
                Draw(colors, pose, facing, number, hasBall, f, n, px, f * w, stride);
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
                s[f] = Sprite.Create(tex, new Rect(f * w, 0, w, h), new Vector2(.5f, .1f), 37, 0, SpriteMeshType.FullRect);
                s[f].name = tex.name + " " + f;
            }
            strips[key] = s;
            return s;
        }

        static byte[] masks;
        static Color32[] basePalette;

        // Readable copy of one field frame, without populating the gameplay texture cache.
        // Filters expose existing material pixels for inspection, not anatomical underlayers.
        [System.Flags]
        public enum Hidden { None=0, Skin=1, Jersey=2, Helmet=4, Pants=8, Socks=16, Digits=32, Shadow=64 }

        public static PixelCanvas RenderFrame(TeamColors colors, PlayerPose pose, PlayerFacing facing,
            int frame, int number, bool ball, Hidden hide = Hidden.None)
        {
            int count = PlayerArt.FrameCount(pose);
            var c = new PixelCanvas(96, 96, default);
            DrawPixels(colors, pose, facing, number, ball, Mathf.Clamp(frame,0,count-1),
                count, c.Pixels, 0, c.Width, hide);
            if ((hide & Hidden.Shadow) != 0)
                for (int k=0; k<c.Pixels.Length; ++k)
                    if (c.Pixels[k].a == 96) c.Pixels[k] = default;
            return c;
        }

        static bool Suppressed(Hidden hide, int index, int y)
        {
            if (index <= 3) return (hide & Hidden.Skin) != 0;
            if (index <= 8) return (hide & Hidden.Jersey) != 0;
            if (index <= 11 || (index == 16 && y < 27)) return (hide & Hidden.Helmet) != 0;
            if (index <= 14) return (hide & Hidden.Pants) != 0;
            return index == 15 && (hide & Hidden.Socks) != 0;
        }
        static readonly string[] digits = "111101101101111 010110010010111 111001111100111 111001111001111 101101111001001 111100111001111 111100111101111 111001010010010 111101111101111 111101111001111".Split(' ');

        static void LoadMasks(byte[] bytes)
        {
            using var stream = new System.IO.MemoryStream(bytes);
            using var gzip = new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
            using var reader = new System.IO.BinaryReader(gzip);
            basePalette = new Color32[reader.ReadByte()];
            for (int i = 0; i < basePalette.Length; i++)
                basePalette[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            masks = reader.ReadBytes(144 * 87 * 90);
        }

        // One connected projection for the entire sprite, including the neck and facemask.
        static void Draw(TeamColors c, PlayerPose pose, PlayerFacing facing, int number, bool ball,
            int f, int n, Color32[] pixels, int origin, int stride)
            => DrawPixels(c, pose, facing, number, ball, f, n, pixels, origin, stride, Hidden.None);

        static void DrawPixels(TeamColors c, PlayerPose pose, PlayerFacing facing, int number, bool ball,
            int f, int n, Color32[] pixels, int origin, int stride, Hidden hide)
        {
            if (masks == null) LoadMasks(Resources.Load<TextAsset>("GameDayPlayers").bytes);
            var pal = (Color32[])basePalette.Clone();
            void Shades(int i, Color32 color)
            {
                pal[i] = color; pal[i+1] = Uniforms.Darken(color,.22f); pal[i+2] = Uniforms.Lighten(color,.13f);
            }
            Shades(1,c.Skin); Shades(4,c.Jersey); Shades(9,c.Helmet); Shades(12,c.Pants);
            pal[7] = c.JerseyTrim; pal[8] = Uniforms.TextOn(c.Jersey); pal[15] = c.Socks;
            pal[16] = c.HelmetStripe;
            if (Uniforms.Luma(c.Helmet)<55)
            {
                pal[9]=Uniforms.Lighten(c.Helmet,.10f);
                pal[11]=Uniforms.Lighten(c.Helmet,.23f);
            }
            int dir = (int)facing;
            int view = dir == 2 ? 2 : dir == 6 ? 3 : dir >= 3 && dir <= 5 ? 1 : 0;
            int variant = ((c.Appearance == 0 ? number : c.Appearance) & 0x7fffffff) % 6;
            bool gait = pose >= PlayerPose.Walk && pose <= PlayerPose.Backpedal;
            float wave = Mathf.Sin(2*Mathf.PI*f/n);
            float progress = f/(float)Mathf.Max(1,n-1);
            float fall = pose == PlayerPose.Ground ? 1 : pose == PlayerPose.GetUp ? 1-progress :
                pose == PlayerPose.Dive || pose == PlayerPose.Fall ? progress : 0;
            float crouch = pose == PlayerPose.StanceThree || pose == PlayerPose.StanceCenter ? .26f :
                pose == PlayerPose.Block ? .17f : pose == PlayerPose.StanceTwo ? .11f : pose == PlayerPose.StanceQB ? .05f : 0;
            int mask = (((Mathf.Clamp(c.Build,-1,1)+1)*6+variant)*4+view)*2 + (gait && Mathf.Abs(wave)>.55f ? 1 : 0);
            int offset = mask*87*90;
            int lean = dir == 1 || dir == 3 ? 5 : dir == 5 || dir == 7 ? -5 : 0;
            int bob = Mathf.RoundToInt(pose == PlayerPose.Celebrate ? 8*Mathf.Abs(wave) : gait ? 3*Mathf.Abs(wave) : wave);
            void Put(int x, int y, Color32 color)
            {
                if ((uint)x < 96 && (uint)y < 96) pixels[origin+x+y*stride] = color;
            }
            for (int y=-6;y<=6;y++)
                for (int x=-26;x<=26;x++)
                    if (x*x*36 + y*y*676 <= 24336) Put(x+48,y+10,new Color32(11,29,23,96));
            string text = Mathf.Clamp(number,0,99).ToString();
            // Inverse sample so rotating or lifting a limb cannot punch holes in it.
            float angle = fall*1.5707963f*(dir>=5 ? -1 : 1);
            float sn = Mathf.Sin(angle), cs = Mathf.Cos(angle);
            float flatten = 1-.4f*fall;
            for (int py=0;py<96;py++)
            for (int px=0;px<96;px++)
            {
                float localY = (py-50+25*fall)/flatten;
                float h = (px-48)*sn+localY*cs+40;
                int x = Mathf.RoundToInt((px-48)*cs-localY*sn-lean*h/80);
                if (Mathf.Abs(x)>42) continue;
                float swing = gait ? wave*(x<0 ? -1 : 1) : 0;
                float lift = Mathf.Max(0,swing)*Mathf.Clamp01((22-h)/19f)*7;
                float arm = Mathf.Clamp01((Mathf.Abs(x)-16)/6f)*Mathf.Clamp01((42-h)/14f);
                if (h>16) lift += arm*(pose==PlayerPose.Celebrate ? 14 : pose==PlayerPose.Handoff ? 8 : -4*swing);
                int y = 83-Mathf.RoundToInt((h-bob*Mathf.Clamp01(h/24)-lift)/(1-crouch));
                if (y<5 || y>83) continue;
                int index = masks[offset+y*87+x+43];
                if (index == 0 || (hide != Hidden.None && Suppressed(hide,index,y))) continue;
                int size = view < 2 ? 2 : 1;
                int u = x + (text.Length*4-1)*size/2 + (view==2 ? 5 : view==3 ? -5 : 0);
                int v = y - (view < 2 ? 42 : 34);
                if ((hide & (Hidden.Digits | Hidden.Jersey)) == 0 &&
                    u>=0 && u<size*4*text.Length && v>=0 && v<5*size && u/size%4<3 &&
                    digits[text[u/size/4]-'0'][v/size*3+u/size%4]=='1') index=8;
                if (index==16 && y>=27) { Put(px,py,new Color32(248,237,206,255)); continue; }
                Put(px,py,pal[index]);
            }
            if (ball)
            {
                int bx = view==3 ? 32 : 64, by=10+Mathf.RoundToInt(32*(1-crouch)+bob-18*fall);
                for(int y=-8;y<=8;y++) for(int x=-5;x<=5;x++)
                    if(x*x*64+y*y*25<=1600) Put(bx+x,by+y,Mathf.Abs(y)==5 ? new Color32(242,219,182,255) :
                        x<0 ? new Color32(161,83,44,255) : new Color32(108,49,32,255));
            }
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
