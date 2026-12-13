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
            int frame, int number, bool ball, Hidden hide = Hidden.None, Grip grip = Grip.Auto)
        {
            int count = PlayerArt.FrameCount(pose);
            var c = new PixelCanvas(96, 96, default);
            DrawPixels(colors, pose, facing, number, ball, Mathf.Clamp(frame,0,count-1),
                count, c.Pixels, 0, c.Width, hide, grip);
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

        public enum Grip { Auto, LeftTuck, RightTuck, LeftHand, RightHand, BothHands }

        public static Grip ResolveGrip(Grip grip,int seed,int number) =>
            grip != Grip.Auto ? grip : ((seed==0 ? number : seed)&1)==0 ? Grip.LeftTuck : Grip.RightTuck;

        // Compose in the player's 87 x 90 source plane, before lean, bob and rotation.
        // Index 16 in the baked masks is shared between ivory details and helmet paint.
        const byte Ivory=37, Leather=38, Seam=39, Shine=40, Glove=41, Stitch=42, GripLight=43;
        static byte[] Holding(int offset,int view,int build,Grip grip)
        {
            var body=new byte[87*90];
            System.Array.Copy(masks,offset,body,0,body.Length);
            bool both=grip==Grip.BothHands, left=grip==Grip.LeftTuck || grip==Grip.LeftHand;
            bool loose=grip==Grip.LeftHand || grip==Grip.RightHand;
            bool side=view>=2, rear=view==0;
            int sign=side ? (view==2 ? 1 : -1) : ((left!=rear) ? 1 : -1);
            bool far=side && !both && (left == (view==2));
            int At(int x,int y) => y*87+43+x*sign;
            void Box(int a,int top,int b,int bottom,byte ink)
            {
                for(int y=top;y<=bottom;y++) for(int x=a;x<=b;x++) body[At(x,y)]=ink;
            }
            void Segment(int x,int y,int u,int v,int radius,byte ink)
            {
                int steps=Mathf.Max(1,Mathf.Max(Mathf.Abs(u-x),Mathf.Abs(v-y)));
                for(int i=0;i<=steps;i++)
                {
                    int cx=x+(u-x)*i/steps, cy=y+(v-y)*i/steps;
                    Box(cx-radius,cy-radius,cx+radius,cy+radius,ink);
                }
            }
            int shoulder=19+build*2;
            if(side && !both && !loose && !far)
            {
                // Near-side tuck: same upper arm, elbow back, forearm level along the ribs.
                for(int y=50;y<=66;y++)
                for(int x=-18;x<=-6;x++)
                {
                    int k=At(x,y);
                    byte p=body[k];
                    if(p==0 || (p>=4 && p<=7) || (p>=12 && p<=15) || (p==16 && y>=65)) continue;
                    body[k]=0;
                }
                int cx=9, cy=45;
                for(int y=-7;y<=7;y++) for(int x=-5;x<=5;x++)
                {
                    int dx=x-y/5;
                    int r=dx*dx*49+y*y*25;
                    if(r>1225) continue;
                    int k=At(cx+x,cy+y);
                    body[k]=r>800 ? Seam : Mathf.Abs(y)==4 ? Ivory : dx>1 ? Shine : Leather;
                    if(Mathf.Abs(y)<=2 && (dx==0 || (y%2==0 && Mathf.Abs(dx)==1))) body[k]=Stitch;
                }
                for(int x=-14;x<=cx;x++)
                {
                    int top=50-(x>0 ? x/5 : 0);
                    for(int y=top;y<=top+3;y++)
                        body[At(x,y)]=(byte)(y==top ? 3 : y==top+3 || x==-14 ? 2 : 1);
                }
                body[At(-14,50)]=0; body[At(-14,53)]=0;
                int gy=50-cx/5;
                Box(cx-1,gy-3,cx+3,gy+3,Glove);
                Box(cx,gy-2,cx+2,gy-2,GripLight);
                return body;
            }
            if(!side && !both && !loose)
            {
                // Tuck: keep the baked upper arm so both arms match, rebuild only below the elbow.
                int aL=99, aR=-99;
                for(int x=12;x<=35;x++)
                {
                    byte q=body[At(x,50)];
                    if(q>=1 && q<=3) { aL=Mathf.Min(aL,x); aR=Mathf.Max(aR,x); }
                }
                if(aL>aR) { aL=17; aR=24; }
                for(int y=51;y<=69;y++)
                for(int x=aL-3;x<=35;x++)
                {
                    int k=At(x,y);
                    byte p=body[k];
                    if(p==0 || (p>=4 && p<=6) || (p>=12 && p<=15) || (x<aL && (p==7 || p==16))) continue;
                    body[k]=0;
                }
                bool Upper(int x,int y) { byte q=body[At(x,y)]; return y<51 && x>=aL && q>=1 && q<=3; }
                if(rear)
                {
                    // Forearm points away from the camera: only the elbow shows behind him.
                    for(int y=51;y<=55;y++)
                    {
                        int a=aL+(y-51)/2, b=aR-(y-51);
                        for(int x=a;x<=b;x++) body[At(x,y)]=(byte)(x==b || y==55 ? 2 : 1);
                    }
                    // Tip of the ball peeking out between arm and back.
                    for(int y=45;y<=50;y++)
                    for(int x=aL-3;x<aL;x++)
                        if(body[At(x,y)]==0 && (x-aL+3)*(x-aL+3)*9+(y-47)*(y-47)*4<=40)
                            body[At(x,y)]=(byte)(y==45 ? Shine : Leather);
                    return body;
                }
                // Ball pinned in the crook between forearm, biceps and ribs, nose up and in.
                int cx=aL-3, cy=46;
                for(int y=-7;y<=7;y++) for(int x=-5;x<=5;x++)
                {
                    int dx=x+y/5;
                    int r=dx*dx*49+y*y*25;
                    if(r>1225 || Upper(cx+x,cy+y)) continue;
                    int k=At(cx+x,cy+y);
                    body[k]=r>800 ? Seam : Mathf.Abs(y)==4 ? Ivory : dx< -1 ? Shine : Leather;
                    if(Mathf.Abs(y)<=2 && (dx==0 || (y%2==0 && Mathf.Abs(dx)==1))) body[k]=Stitch;
                }
                // Elbow and forearm: four rows, same shading as the hanging arm, rising slightly inward.
                int inner=cx-3;
                for(int x=inner;x<=aR;x++)
                {
                    int lift=(aR-x)/6;
                    int top=51-lift;
                    for(int y=top;y<=top+3;y++)
                        body[At(x,y)]=(byte)(y==top ? 3 : y==top+3 || x==aR ? 2 : 1);
                }
                body[At(aR,51)]=0; body[At(aR,54)]=0;
                // Glove wrapped over the lower point of the ball.
                int gy=51-(aR-inner)/6;
                Box(inner-4,gy-2,inner,gy+3,Glove);
                Box(inner-3,gy-1,inner-1,gy-1,GripLight);
                return body;
            }
            int bx=side ? (far ? 15 : loose ? 8 : both ? 13 : 7) :
                both ? 0 : loose ? shoulder : shoulder-3;
            int by=loose ? (side ? 56 : 57) : both ? 46 : 48;
            int elbow=side ? (loose ? -4 : -9) : loose ? shoulder+4 : shoulder+3;
            int ey=both ? 54 : loose ? (side ? 52 : 49) : 55;
            int count=both && !side ? 2 : 1;
            for(int i=0;i<count;i++)
            {
                int s=i==0 ? 1 : -1;
                if(far) break;
                // Remove the swinging limb, reconstruct the hip underneath it.
                if(side)
                {
                    Box(-16,43,-12,65,0);
                    Box(-11,43,1,55,5); Box(-11,56,2,62,12);
                    // Restore the trouser leg behind the old hanging glove.
                    Box(-11,63,-6,64,12);
                    Box(-11,65,-9,65,13);
                }
                else
                {
                    for(int y=43;y<=69;y++)
                    for(int x=14+build;x<=35;x++)
                    {
                        int k=At(s*x,y);
                        byte p=body[k];
                        if(p==0 || (p>=12 && p<=15) || (y>=61 && p==7)) continue;
                        body[k]=0;
                    }
                }
                int sx=side ? -7 : s*shoulder;
                Segment(sx,42,s*elbow,ey,3,2);
                Segment(sx,42,s*elbow,ey-1,2,1);
                Segment(sx-1,43,s*elbow-1,46,1,3);
            }
            // The torso occludes the ball in rear and far-side views.
            for(int y=-8;y<=8;y++) for(int x=-6;x<=6;x++)
            {
                int dx=x+y/4;
                if(dx*dx*64+y*y*36>2304) continue;
                int k=At(bx+x,by+y);
                if((far || rear) && body[k]!=0) continue;
                body[k]=Mathf.Abs(y)==5 ? Ivory : dx< -2 ? Shine : dx>2 || y>5 ? Seam : Leather;
                if(Mathf.Abs(y)<=3 && (dx==0 || (y%2==0 && Mathf.Abs(dx)==1))) body[k]=Stitch;
            }
            if(far)
            {
                Box(bx+2,by+3,bx+5,by+6,Glove);
                Segment(8,by+2,bx-1,by+5,2,2);
                Segment(10,by+1,bx-1,by+4,1,1);
                Segment(bx-2,by+4,bx+3,by+5,2,Glove);
                Box(bx,by+3,bx+2,by+3,GripLight);
                return body;
            }
            for(int i=0;i<count;i++)
            {
                int s=i==0 ? 1 : -1;
                int hx=side ? bx+4 : both ? s*5 : loose ? bx+4 : bx-5;
                int hy=by+(both ? 2 : loose ? 1 : 3);
                int wrist=side ? hx-5 : hx+(loose ? 2 : s*4);
                if(rear && !loose)
                {
                    Segment(s*elbow,ey,s*(shoulder-2),ey+1,3,2);
                    Segment(s*elbow,ey-1,s*(shoulder-2),ey,2,1);
                    continue;
                }
                if(loose && !side)
                {
                    // Forearm comes down the outside; the glove cups the outer edge of the ball.
                    int gx=bx+5;
                    Segment(s*elbow,ey,gx+1,hy-4,3,2);
                    Segment(s*elbow,ey-1,gx+1,hy-5,2,1);
                    Segment(s*elbow-1,ey,gx-1,hy-5,1,3);
                    Box(gx-1,hy-5,gx+2,hy-4,Ivory);
                    Box(gx-1,hy-3,gx+2,hy+3,Glove);
                    Box(gx-3,hy-2,gx-2,hy+2,Glove);
                    Box(gx,hy-2,gx+1,hy-2,GripLight);
                    continue;
                }
                int up=side && loose ? 3 : 0;   // keep the forearm behind the glove
                Segment(s*elbow,ey,wrist,hy+2-up,3-up/3,2);
                Segment(s*elbow,ey-1,wrist,hy+1-up,2,1);
                Segment(s*elbow,ey-2,wrist,hy-up,1,3);
                Segment(wrist,hy+1-up,hx,hy,2,Glove);
                int tape=wrist+(side ? -2 : loose ? 1 : 2*s);
                Box(tape-1,hy-up,tape,hy+3-up*2,Ivory);
                Box(hx-2,hy-3,hx+2,hy+1,Glove);
                Box(hx-1,hy-3,hx+1,hy-3,GripLight);
                Box(hx-1,hy-1,hx+1,hy-1,GripLight);
            }
            return body;
        }

        static void DrawPixels(TeamColors c, PlayerPose pose, PlayerFacing facing, int number, bool ball,
            int f, int n, Color32[] pixels, int origin, int stride, Hidden hide, Grip grip=Grip.Auto)
        {
            if (masks == null) LoadMasks(Resources.Load<TextAsset>("GameDayPlayers").bytes);
            var pal = new Color32[44];
            System.Array.Copy(basePalette,pal,basePalette.Length);
            pal[Ivory]=TeamArt.EyeWhite;
            pal[22]=TeamArt.EyeInk;
            pal[23]=pal[31]=pal[33]=pal[35]=TeamArt.HairColor(c.Appearance);
            pal[32]=pal[34]=Uniforms.Lighten(pal[23],.14f);
            pal[Leather]=new Color32(153,73,37,255); pal[Seam]=new Color32(106,45,27,255);
            pal[Shine]=new Color32(197,110,61,255); pal[Stitch]=new Color32(245,214,174,255);
            pal[Glove]=Uniforms.Darken(c.Jersey,.32f); pal[GripLight]=Uniforms.Lighten(c.Jersey,.2f);
            pal[19]=pal[Glove]; // baked red glove on the first variant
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
            // The carrying hand wears the same glove as the free hand (sampled from the front view).
            int gloveAt=((((Mathf.Clamp(c.Build,-1,1)+1)*6+variant)*4+1)*2)*87*90+63*87+43+24;
            int gloveIndex=masks[gloveAt];
            if(gloveIndex!=0)
            {
                pal[Glove]=gloveIndex==16 ? new Color32(248,237,206,255) : pal[gloveIndex];
                pal[GripLight]=Uniforms.Luma(pal[Glove])>170 ? Uniforms.Darken(pal[Glove],.12f) : Uniforms.Lighten(pal[Glove],.18f);
            }
            grip=ResolveGrip(grip,c.Appearance,number);
            var source=ball ? Holding(offset,view,Mathf.Clamp(c.Build,-1,1),grip) : masks;
            if(ball) offset=0;
            bool leftArm=grip==Grip.LeftTuck || grip==Grip.LeftHand;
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
                if(ball && (view>=2 || grip==Grip.BothHands || ((x>0)==(leftArm!=(view==0))))) arm=0;
                if (h>16) lift += arm*(pose==PlayerPose.Celebrate ? 14 : pose==PlayerPose.Handoff ? 8 : -4*swing);
                int y = 83-Mathf.RoundToInt((h-bob*Mathf.Clamp01(h/24)-lift)/(1-crouch));
                if (y<5 || y>83) continue;
                int index = source[offset+y*87+x+43];
                if(index==16 && (y>=27 || (view==1 && y>=21) || (view>=2 && y>=20))) index=Ivory;
                if (index == 0 || (hide != Hidden.None && Suppressed(hide,index,y))) continue;
                int size = view < 2 ? 2 : 1;
                int u = x + (text.Length*4-1)*size/2 + (view==2 ? 5 : view==3 ? -5 : 0);
                int v = y - (view < 2 ? 42 : 34);
                if ((!ball || (index>=4 && index<=8)) && (hide & (Hidden.Digits | Hidden.Jersey)) == 0 &&
                    u>=0 && u<size*4*text.Length && v>=0 && v<5*size && u/size%4<3 &&
                    digits[text[u/size/4]-'0'][v/size*3+u/size%4]=='1') index=8;
                if (index==16 && y>=27) { Put(px,py,new Color32(248,237,206,255)); continue; }
                Put(px,py,pal[index]);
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
