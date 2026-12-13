using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Hidden = ProPixelFootball.PlayerSprites.Hidden;

namespace ProPixelFootball.EditorTools
{
    // No scene, roster, save or asset writes. Only explicit preset and image exports touch disk.
    public sealed class CharacterStudio : EditorWindow
    {
        [Serializable]
        internal class Look
        {
            public string format = "PPF-Studio-1", team = "MIA";
            public int number = 28, skin = 3, build, seed = 13;
            public bool home = true;
            public PlayerSprites.Grip grip;

            public TeamColors Kit(Team t)
            {
                var c = Uniforms.For(t,home);
                c.Skin = Uniforms.Skin(skin);
                c.Build = build;
                c.Appearance = seed;
                return c;
            }

            public PixelCanvas Portrait(Team t) =>
                TeamArt.Portrait(t,home,number,skin,true,seed);

            public bool Valid => format == "PPF-Studio-1" && number >= 0 && number <= 99 &&
                skin >= 0 && skin < 6 && build >= -1 && build <= 1 && seed >= 0 &&
                Enum.IsDefined(typeof(PlayerSprites.Grip),grip);
        }

        internal static readonly PlayerPose[] Poses = (PlayerPose[])Enum.GetValues(typeof(PlayerPose));
        static readonly string[] Compass = { "NW","N","NE","W","All","E","SW","S","SE" };
        static readonly int[] Directions = { 7,0,1,6,-1,2,5,4,3 };
        static readonly int[] Zooms = { 1,2,3,4,6,8 };
        static readonly string[] ZoomLabels = { "1x","2x","3x","4x","6x","8x" };
        static readonly string[] Backgrounds = { "Turf","Dark","Checks" };
        static readonly string[] Builds = { "Lean","Average","Heavy" };
        static readonly string[] Kits = { "Home","Away" };
        static readonly string[] Modes = { "Player","Turnaround","Compare" };
        static readonly Color Dark = new Color(.095f,.11f,.145f);
        static readonly Color Accent = new Color(.4f,.87f,.76f);
        [SerializeField] Look look = new Look();
        [SerializeField] PlayerPose pose = PlayerPose.Run;
        [SerializeField] PlayerFacing facing = PlayerFacing.Down;
        [SerializeField] int frame, zoom = 3, mode, background;
        [SerializeField] bool ball, grid, onion, loop = true;
        [SerializeField] Hidden hidden;
        [SerializeField] float speed = 1;
        League sample;
        string[] teams, roster, paths, labels;
        int teamIndex, refIndex, playerIndex;
        bool playing;
        double next;
        Vector2 leftScroll, rightScroll, imageScroll;
        readonly System.Random rng = new System.Random();
        readonly Dictionary<int,Texture2D> images = new Dictionary<int,Texture2D>();
        Texture2D reference;
        string error, status;
        Team Team => sample.Teams[teamIndex];
        int Count => PlayerArt.FrameCount(pose);
        string Root => Path.GetFullPath(Path.Combine(Application.dataPath,"..","Art","Character-Standard"));

        [MenuItem("Pro Pixel Football/Character Studio", priority = 10)]
        public static void Open()
        {
            var w = GetWindow<CharacterStudio>("Character Studio");
            w.minSize = new Vector2(740,530);
            w.Show();
        }

        void OnEnable()
        {
            minSize = new Vector2(740,530);
            sample = LeagueGenerator.CreateDefault(101);
            teams = sample.Teams.ConvertAll(t => t.FullName).ToArray();
            SelectTeam(Math.Max(0,sample.Teams.FindIndex(t => t.Id == look.team)));
            frame = Mathf.Clamp(frame,0,Count-1);
            Scan();
        }

        void SelectTeam(int index)
        {
            teamIndex = index;
            look.team = Team.Id;
            playerIndex = 0;
            roster = Team.Roster.ConvertAll(p => p.Position+"   #"+p.Number+"   "+p.FullName).ToArray();
        }

        void Scan()
        {
            paths = Directory.Exists(Root) ? Directory.GetFiles(Root,"*.png",SearchOption.AllDirectories) : Array.Empty<string>();
            Array.Sort(paths,StringComparer.OrdinalIgnoreCase);
            labels = Array.ConvertAll(paths,p => Path.GetRelativePath(Root,p).Replace('\\','/'));
            refIndex = Math.Max(0,Array.IndexOf(labels,"Roles/Running-back.png"));
            ClearReference();
        }

        void ClearReference()
        {
            if (reference != null) DestroyImmediate(reference);
            reference = null;
            error = null;
        }

        void ClearImages()
        {
            foreach (var tex in images.Values) if (tex != null) DestroyImmediate(tex);
            images.Clear();
        }

        void OnDisable() { playing = false; ClearImages(); ClearReference(); }

        void Update()
        {
            if (!playing || EditorApplication.timeSinceStartup < next) return;
            if (++frame >= Count) { frame = loop ? 0 : Count-1; playing = loop; }
            next = EditorApplication.timeSinceStartup + PlayerArt.FrameSeconds(pose)/speed;
            Repaint();
        }

        Texture2D Image(int direction, int index)
        {
            int key = direction < 0 ? -1 : direction*100+index;
            if (!images.TryGetValue(key,out var tex) || tex == null)
            {
                var c = direction < 0 ? look.Portrait(Team) :
                    PlayerSprites.RenderFrame(look.Kit(Team),pose,(PlayerFacing)direction,index,look.number,ball,hidden,look.grip);
                tex = c.ToTexture("Studio preview");
                tex.hideFlags = HideFlags.HideAndDontSave;
                images[key] = tex;
            }
            return tex;
        }

        void OnGUI()
        {
            if (sample == null) return;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("PPF    /    CHARACTER STUDIO",EditorStyles.boldLabel,GUILayout.Width(205));
                mode = GUILayout.Toolbar(mode,Modes,EditorStyles.toolbarButton,GUILayout.Width(260));
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Load preset",EditorStyles.toolbarButton)) Preset(false);
                if (GUILayout.Button("Save preset",EditorStyles.toolbarButton)) Preset(true);
            }
            if (Resources.Load<TextAsset>("GameDayPlayers") == null)
            {
                EditorGUILayout.HelpBox("Missing Assets/Resources/GameDayPlayers.bytes. Restore that file to preview field players.",MessageType.Error);
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(242)))
                {
                    leftScroll = EditorGUILayout.BeginScrollView(leftScroll,GUILayout.Width(242));
                    float old = EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth = 79;
                    try { Controls(); }
                    finally { EditorGUIUtility.labelWidth = old; }
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    rightScroll = EditorGUILayout.BeginScrollView(rightScroll);
                    Preview();
                    Timeline();
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Frame PNG")) Single(false);
                        if (GUILayout.Button("Headshot PNG")) Single(true);
                        if (GUILayout.Button("Pose sheet")) Export(false);
                        if (GUILayout.Button("Full sheet + CSV")) Export(true);
                    }
                    if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status,MessageType.None);
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        void Controls()
        {
            GUILayout.Label("   UNIFORM",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int t = EditorGUILayout.Popup(teamIndex,teams);
            if (t != teamIndex) SelectTeam(t);
            look.home = GUILayout.Toolbar(look.home ? 0 : 1,Kits) == 0;
            GUILayout.Space(6);
            GUILayout.Label("   SAMPLE ROSTER",EditorStyles.boldLabel);
            playerIndex = EditorGUILayout.Popup(playerIndex,roster);
            if (GUILayout.Button("Use sample player"))
            {
                var p = Team.Roster[playerIndex];
                look.skin = p.SkinTone; look.seed = p.AppearanceSeed; look.number = p.Number;
                look.build = p.WeightLbs >= 280 || p.Position=="OL" || p.Position=="DL" ? 1 : p.WeightLbs<200 ? -1 : 0;
                GUI.changed = true;
            }
            EditorGUILayout.HelpBox("Preview only. No saved league is read or changed.",MessageType.None);
            GUILayout.Space(5);
            GUILayout.Label("   APPEARANCE",EditorStyles.boldLabel);
            look.number = EditorGUILayout.IntSlider("Number",look.number,0,99);
            look.skin = EditorGUILayout.IntSlider("Skin tone",look.skin,0,5);
            look.build = EditorGUILayout.Popup("Build",look.build+1,Builds)-1;
            look.seed = Math.Max(0,EditorGUILayout.IntField("Look ID",look.seed));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Randomize look"))
                {
                    look.skin = rng.Next(6); look.build = rng.Next(-1,2); look.seed = rng.Next(1,int.MaxValue);
                    GUI.changed = true;
                }
                if (GUILayout.Button("Reset"))
                {
                    look = new Look { team = Team.Id, home = look.home };
                    ball = false; hidden = 0; GUI.changed = true;
                }
            }
            ball = EditorGUILayout.Toggle("Carry ball",ball);
            if (ball)
            {
                look.grip = (PlayerSprites.Grip)EditorGUILayout.EnumPopup("Grip",look.grip);
                EditorGUILayout.HelpBox("Left and right are the player's. Auto picks a stable tuck by Look ID.",MessageType.None);
            }
            hidden = (Hidden)EditorGUILayout.EnumFlagsField("Hide pixels",hidden);
            if (EditorGUI.EndChangeCheck()) ClearImages();
            if (hidden != 0) EditorGUILayout.HelpBox("Hidden materials leave gaps. Filters affect field PNGs, not portraits.",MessageType.Warning);
            GUILayout.Space(6);
            GUILayout.Label("   DIRECTION",EditorStyles.boldLabel);
            int choice = GUILayout.SelectionGrid(mode==1 ? 4 : Array.IndexOf(Directions,(int)facing),Compass,3,GUILayout.Height(66));
            if (choice == 4) mode = 1;
            else if (choice >= 0 && ((int)facing != Directions[choice] || mode==1))
            {
                facing = (PlayerFacing)Directions[choice];
                if (mode==1) mode=0;
            }
            EditorGUILayout.HelpBox("Diagonals currently share front or back art. N faces upfield.",MessageType.None);
            GUILayout.Label("   HEADSHOT",EditorStyles.boldLabel);
            var portrait = Image(-1,0);
            var area = GUILayoutUtility.GetRect(100,116,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(area,Dark);
            GUI.DrawTexture(area,portrait,ScaleMode.ScaleToFit,true);
        }

        void Preview()
        {
            GUILayout.Label(Team.FullName+"   /   #"+look.number+"    "+(look.home ? "HOME" : "AWAY")+"    /    "+pose+"    "+facing,EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                zoom = GUILayout.Toolbar(zoom,ZoomLabels,GUILayout.MaxWidth(240));
                background = GUILayout.Toolbar(background,Backgrounds,GUILayout.MaxWidth(205));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                grid = GUILayout.Toggle(grid,"Pixel grid (4x+)");
                onion = GUILayout.Toggle(onion,"Previous frame");
                if (mode==2 && GUILayout.Button("Refresh art")) Scan();
            }
            if (mode==2)
            {
                if (paths.Length==0) EditorGUILayout.HelpBox("No reference PNGs in Art/Character-Standard.",MessageType.Info);
                else
                {
                    int pick = EditorGUILayout.Popup(refIndex,labels);
                    if (pick!=refIndex) { refIndex=pick; ClearReference(); }
                    if (reference==null && error==null)
                    {
                        try
                        {
                            reference = new Texture2D(2,2,TextureFormat.RGBA32,false) { hideFlags=HideFlags.HideAndDontSave };
                            if (!reference.LoadImage(File.ReadAllBytes(paths[refIndex])))
                                throw new IOException("Not a PNG. Check Git LFS files.");
                            reference.filterMode=FilterMode.Point;
                        }
                        catch (Exception ex) { ClearReference(); error=ex.Message; }
                    }
                    if (error!=null) EditorGUILayout.HelpBox(error,MessageType.Warning);
                }
            }
            int size = 96*Zooms[zoom];
            int width = (int)Math.Max(430,position.width-304);
            int height = (int)Math.Max(268,position.height-309);
            int cols = mode==1 ? 4 : mode==2 ? 2 : 1;
            int rows = mode==1 ? 2 : 1;
            int cellW = Math.Max(size+8,(width-18)/cols);
            int cellH = Math.Max(size+25,(height-18)/rows);
            Rect viewport = GUILayoutUtility.GetRect(width,height,GUILayout.ExpandWidth(true));
            imageScroll = GUI.BeginScrollView(viewport,imageScroll,new Rect(0,0,cols*cellW,rows*cellH));
            for (int i=0;i<cols*rows;i++)
            {
                int x=i%cols*cellW, y=i/cols*cellH;
                int dir=mode==1 ? i : (int)facing;
                bool still=mode==2 && i==1;
                Rect tile=new Rect(x,y,cellW-2,cellH-2);
                EditorGUI.DrawRect(tile,Dark);
                Rect square=new Rect(x+(cellW-size)/2,y+(cellH-size-18)/2,size,size);
                if (background==0) EditorGUI.DrawRect(square,new Color(.355f,.502f,.216f));
                if (background==2)
                    for(int a=0;a<12;a++) for(int b=0;b<12;b++)
                        if ((a+b)%2==0) EditorGUI.DrawRect(new Rect(square.x+a*size/12,square.y+b*size/12,size/12,size/12),new Color(.24f,.26f,.3f));
                if (still)
                {
                    if (reference!=null) GUI.DrawTexture(square,reference,ScaleMode.ScaleToFit,true);
                }
                else
                {
                    if (onion && frame>0)
                    {
                        Color old=GUI.color;
                        GUI.color=new Color(1,1,1,.32f);
                        GUI.DrawTexture(square,Image(dir,frame-1));
                        GUI.color=old;
                    }
                    GUI.DrawTexture(square,Image(dir,frame));
                    if (grid && Zooms[zoom]>=4)
                    {
                        var ink=new Color(0,0,0,.21f);
                        for(int k=1;k<96;k++)
                        {
                            EditorGUI.DrawRect(new Rect(square.x+k*Zooms[zoom],square.y,1,size),ink);
                            EditorGUI.DrawRect(new Rect(square.x,square.y+k*Zooms[zoom],size,1),ink);
                        }
                    }
                }
                GUI.Label(new Rect(x+6,y+cellH-21,cellW-12,18),still ? "REFERENCE  /  still image" : ((PlayerFacing)dir).ToString(),EditorStyles.centeredGreyMiniLabel);
            }
            GUI.EndScrollView();
        }

        void Timeline()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var selected=(PlayerPose)EditorGUILayout.EnumPopup(pose,GUILayout.Width(123));
                if (selected!=pose) { pose=selected; frame=0; playing=false; ClearImages(); }
                if (GUILayout.Button("<",GUILayout.Width(26))) { frame=(frame+Count-1)%Count; playing=false; }
                if (GUILayout.Button(playing ? "Pause" : "Play",GUILayout.Width(55)))
                {
                    playing=!playing;
                    if (playing && frame==Count-1) frame=0;
                    next=EditorApplication.timeSinceStartup+PlayerArt.FrameSeconds(pose)/speed;
                }
                if (GUILayout.Button(">",GUILayout.Width(26))) { frame=(frame+1)%Count; playing=false; }
                loop=GUILayout.Toggle(loop,"Loop",GUILayout.Width(51));
                speed=GUILayout.HorizontalSlider(speed,.1f,2f,GUILayout.MinWidth(45));
                GUILayout.Label(speed.ToString("0.0")+"x",GUILayout.Width(34));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                for(int i=0;i<Count;i++)
                {
                    var rect=GUILayoutUtility.GetRect(44,52,GUILayout.ExpandWidth(true));
                    EditorGUI.DrawRect(rect,frame==i ? Accent : Dark);
                    EditorGUI.DrawRect(new Rect(rect.x+2,rect.y+2,rect.width-4,48),Dark);
                    GUI.DrawTexture(rect,Image((int)facing,i),ScaleMode.ScaleToFit,true);
                    if (GUI.Button(rect,GUIContent.none,GUIStyle.none)) { frame=i; playing=false; }
                }
            }
            GUILayout.Label("Frame "+(frame+1)+" / "+Count+"     96 x 96     "+Inspect(Image((int)facing,frame)),EditorStyles.miniLabel);
        }

        static string Inspect(Texture2D tex)
        {
            if (Event.current.type == EventType.Repaint)
                for (int i=0;i<96;i++)
                    if (tex.GetPixel(i,95).a>.5f || tex.GetPixel(i,0).a>.5f ||
                        tex.GetPixel(0,i).a>.5f || tex.GetPixel(95,i).a>.5f)
                        return "Touches frame edge. Check for clipping.";
            return "Click a frame to pause and inspect.";
        }

        void Preset(bool save)
        {
            string path=save ? EditorUtility.SaveFilePanel("Save appearance","",Team.Id+"-"+look.number,"json")
                : EditorUtility.OpenFilePanel("Open studio preset","","json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (save) File.WriteAllText(path,JsonUtility.ToJson(look,true));
                else
                {
                    var loaded=JsonUtility.FromJson<Look>(File.ReadAllText(path));
                    int id=sample.Teams.FindIndex(t=>t.Id==loaded?.team);
                    if (id<0 || !loaded.Valid) throw new InvalidDataException("Not a supported Character Studio preset.");
                    look=loaded; SelectTeam(id); ClearImages(); hidden=0;
                }
                status=(save ? "Saved " : "Loaded ")+path;
            }
            catch(Exception ex) { status=ex.Message; }
        }

        static void Png(PixelCanvas c,string path)
        {
            var texture=c.ToTexture("Studio export");
            try { File.WriteAllBytes(path,texture.EncodeToPNG()); }
            finally { DestroyImmediate(texture); }
        }

        string FileStem => Team.Id+"-"+look.number+(look.home ? "-Home" : "-Away");
        void Single(bool head)
        {
            string part=head ? "Headshot" : pose+"-"+facing+"-"+frame;
            var path=EditorUtility.SaveFilePanel("Export transparent PNG","",FileStem+"-"+part,"png");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                Png(head ? look.Portrait(Team) : PlayerSprites.RenderFrame(look.Kit(Team),pose,facing,frame,look.number,ball,hidden,look.grip),path);
                status="Saved "+path;
            }
            catch(Exception ex) { status=ex.Message; }
        }

        internal static PixelCanvas Sheet(Look model, Team team, PlayerPose[] list, bool carry, Hidden filter,
            out string map, out int empty, out int edge)
        {
            int rows=0;
            foreach(var p in list) rows+=PlayerArt.FrameCount(p);
            var sheet=new PixelCanvas(768,rows*96,default);
            var csv=new StringBuilder("pose,frame,facing,x,y,width,height,ball,empty,edge,grip\n");
            string grip=carry ? PlayerSprites.ResolveGrip(model.grip,model.seed,model.number).ToString() : "None";
            var colors=model.Kit(team);
            int row=0;
            empty=edge=0;
            foreach(var p in list)
            for(int f=0;f<PlayerArt.FrameCount(p);f++,row++)
            for(int dir=0;dir<8;dir++)
            {
                var c=PlayerSprites.RenderFrame(colors,p,(PlayerFacing)dir,f,model.number,carry,filter,model.grip);
                bool blank=true, touches=false;
                for(int y=0;y<96;y++)
                {
                    Array.Copy(c.Pixels,y*96,sheet.Pixels,(sheet.Height-96-row*96+y)*768+dir*96,96);
                    for(int x=0;x<96;x++)
                    {
                        if(c.Pixels[y*96+x].a<128) continue;
                        blank=false;
                        if(x==0 || y==0 || x==95 || y==95) touches=true;
                    }
                }
                if(blank) empty++;
                if(touches) edge++;
                csv.AppendLine($"{p},{f},{(PlayerFacing)dir},{dir*96},{row*96},96,96,{carry},{blank},{touches},{grip}");
            }
            map=csv.ToString();
            return sheet;
        }

        void Export(bool full)
        {
            var parent=EditorUtility.OpenFolderPanel("Choose a parent folder for a new export","","");
            if (string.IsNullOrEmpty(parent)) return;
            try
            {
                string stem=FileStem+"-"+(full ? "All" : pose.ToString());
                string path=Path.Combine(parent,stem);
                for(int i=2;Directory.Exists(path)||File.Exists(path);i++) path=Path.Combine(parent,stem+"-"+i);
                EditorUtility.DisplayProgressBar("Character Studio","Rendering eight directions...",.3f);
                var sheet=Sheet(look,Team,full ? Poses : new[]{pose},ball,hidden,out var csv,out var empty,out var edge);
                if(sheet.Height>SystemInfo.maxTextureSize) throw new InvalidOperationException("Sheet exceeds this GPU's texture limit. Export one pose instead.");
                Directory.CreateDirectory(path);
                Png(sheet,Path.Combine(path,"sheet.png"));
                Png(look.Portrait(Team),Path.Combine(path,"headshot.png"));
                File.WriteAllText(Path.Combine(path,"frames.csv"),csv);
                File.WriteAllText(Path.Combine(path,"appearance.json"),JsonUtility.ToJson(look,true));
                File.WriteAllText(Path.Combine(path,"settings.txt"),"Ball: "+ball+"\nHidden materials: "+hidden+"\n");
                status=$"Exported {sheet.Height/96*8} cells. Empty: {empty}. Touching edge: {edge}. See frames.csv in {path}";
                EditorUtility.RevealInFinder(path);
            }
            catch(Exception ex) { status="Export failed: "+ex.Message; }
            finally { EditorUtility.ClearProgressBar(); }
        }
    }
}
