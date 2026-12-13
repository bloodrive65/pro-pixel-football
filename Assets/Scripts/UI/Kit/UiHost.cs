using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProPixelFootball
{
    // Original synthesized samples. One looping bed and one effects bus per scene.
    public sealed class StadiumSound
    {
        const int Rate=22050;
        readonly AudioSource bed, fx;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        public static int Level=70;
        public static void SetLevel(int level)
        {
            Level=Mathf.Clamp(level,0,100);
            PlayerPrefs.SetInt("PPF.Audio",Level);
            PlayerPrefs.Save();
            AudioListener.volume=Level*.01f;
        }
        public StadiumSound(GameObject owner,bool field)
        {
            Level=PlayerPrefs.GetInt("PPF.Audio",70);
            AudioListener.volume=Level*.01f;
            bed=owner.AddComponent<AudioSource>();
            fx=owner.AddComponent<AudioSource>();
            bed.loop=true;
            bed.clip=Clip(field?"stands":"theme");
            bed.Play();
        }
        AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name,out var clip)) return clip;
            var pcm=Render(name);
            clip=AudioClip.Create(name,pcm.Length,1,Rate,false);
            clip.SetData(pcm,0);
            clips.Add(name,clip);
            return clip;
        }
        public void Release() { foreach(var clip in clips.Values) Object.Destroy(clip); }
        public void Input(MenuInput i,bool live)
        {
            if(i.Back) fx.PlayOneShot(Clip("back"));
            else if(i.Start || (!live && (i.Confirm || i.Action || i.Action2))) fx.PlayOneShot(Clip("select"));
            else if(!live && (i.Up || i.Down || i.Left || i.Right || i.PageNext || i.PagePrev)) fx.PlayOneShot(Clip("move"));
        }
        public void Snap() => fx.PlayOneShot(Clip("snap"));
        public void End(bool score,bool outOfBounds) => fx.PlayOneShot(Clip(score?"score":outOfBounds?"sideline":"tackle"));

        public static float[] Render(string name)
        {
            const double tau=2*System.Math.PI;
            double Sin(double a)=>System.Math.Sin(a*tau);
            double Exp(double a)=>System.Math.Exp(-a);
            double note(int semitones)=>110*System.Math.Pow(2,semitones/12.0);
            int[] bass={0,0,3,3,5,5,7,10,0,0,3,3,5,7,10,7};
            int[] lead={12,-1,15,19,-1,17,-1,15,12,-1,10,-1,12,-1,-1,-1,
                        12,-1,15,19,22,-1,19,-1,17,15,-1,12,10,-1,-1,-1};
            double duration=name=="stands"?12:name=="theme"?16:name=="score"?2.4:
                name=="tackle" || name=="sideline"?1.15:name=="snap"?.55:name=="move"?.055:.16;
            var samples=new float[(int)(Rate*duration)];
            var rng=new System.Random(718);
            double low=0,mid=0;
            for(int i=0;i<samples.Length;i++)
            {
                double t=i/(double)Rate, noise=2*rng.NextDouble()-1;
                low+=.04*(noise-low); mid+=.33*(noise-mid);
                double crowd=(mid-low)*(.12+.025*Sin(t/3)+.023*Sin(t*5/12))+.16*low;
                double v=0;
                if(name=="stands") v=crowd;
                else if(name=="theme")
                {
                    int beat=(int)(t*4);
                    double q=t%.25,b=t%.5;
                    int key=lead[beat%32];
                    v=.11*Sin(note(bass[beat/2%16])*b)*Exp(5*b)
                       +.11*Sin(65*b+1.5*(1-Exp(40*b)))*Exp(20*b)
                       +.035*noise*Exp(48*q)+.009*noise*Exp(70*(t%.125));
                    if(beat%4==2) v+=.105*mid*Exp(22*q);
                    if(key>=0) v+=.084*System.Math.Asin(Sin(note(key+12)*q))*Exp(9*q)*System.Math.Min(1,q*180);
                }
                else if(name=="snap")
                {
                    v=(.38*noise+.32*Sin(104*t))*Exp(38*t);
                    if(t>.23) v+=(.19*mid+.21*Sin(72*(t-.23)))*Exp(18*(t-.23));
                }
                else if(name=="score")
                {
                    int n=(int)(t*6);
                    v=2.25*crowd;
                    if(n<5) v+=.21*Sin(note((n==0?12:n==1?16:n==2?19:n==3?24:28)+12)*(t%(1.0/6)))*Exp(12*(t%(1.0/6)));
                }
                else if(name=="tackle" || name=="sideline")
                {
                    v=1.5*crowd;
                    if(name=="tackle") v+=(.43*Sin(61*t+1-Exp(36*t))+.39*mid)*Exp(13*t);
                    double w=t-.19;
                    if(w>0 && w<.36) v+=.14*Sin(1840*w+.46*Sin(36*w))*Sin(w/.72);
                }
                else
                {
                    double hz=name=="move"?610:name=="back"?480:660;
                    v=.19*Sin(hz*t+(t>.062?(t-.062)*(name=="back"?-160:330):0))*Exp(name=="move"?50*t:13*t);
                }
                double fade=System.Math.Min(1,System.Math.Min(t*500,(duration-t)*90));
                samples[i]=(float)(fade*System.Math.Max(-.95,System.Math.Min(.95,v)));
            }
            return samples;
        }
    }

    /// <summary>
    /// Shows the pixel UI on screen: owns the 480x270 canvas, the stack of screens and the input.
    /// Point-filtered UI shares the field camera's centered viewport.
    /// </summary>
    public class UiHost : MonoBehaviour
    {
        readonly List<UiScreen> stack = new List<UiScreen>();
        readonly MenuInput input = new MenuInput();
        PixelUI ui;
        Texture2D texture;
        RawImage image;
        bool transparent;
        bool blank;            // the texture currently shows nothing
        int lastW, lastH;

        public MenuInput Input => input;
        public StadiumSound Sound { get; private set; }
        public UiScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;
        public int Count => stack.Count;

        /// <summary>transparent = an overlay on top of the game field (HUD); otherwise a full black-backed menu.</summary>
        public static UiHost Create(string name, int sortingOrder, bool transparent)
        {
            var go = new GameObject(name);
            var host = go.AddComponent<UiHost>();
            host.Build(sortingOrder, transparent);
            return host;
        }

        void Build(int sortingOrder, bool isTransparent)
        {
            transparent = isTransparent;
            Sound = new StadiumSound(gameObject,isTransparent);
            ui = new PixelUI();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            if (!transparent)
            {
                var backGo = new GameObject("Black Bars", typeof(RectTransform));
                backGo.transform.SetParent(transform, false);
                var back = backGo.AddComponent<Image>();
                back.color = Color.black;
                back.raycastTarget = false;
                var brt = back.rectTransform;
                brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            }

            texture = new Texture2D(PixelUI.W, PixelUI.H, TextureFormat.RGBA32, false)
            {
                name = "Pixel UI",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            ui.Clear(new Color32(0, 0, 0, 0));
            texture.SetPixels32(ui.Canvas.Pixels);
            texture.Apply(false, false);
            blank = true;

            var imageGo = new GameObject("Screen", typeof(RectTransform));
            imageGo.transform.SetParent(transform, false);
            image = imageGo.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            Resize();
        }

        void Resize()
        {
            lastW = Screen.width; lastH = Screen.height;
            float scale = Mathf.Min(Screen.width / (float)PixelUI.W, Screen.height / (float)PixelUI.H);
            var rt = image.rectTransform;
            rt.sizeDelta = new Vector2(PixelUI.W * scale, PixelUI.H * scale);
            // keep the picture on whole screen pixels
            rt.anchoredPosition = Vector2.zero;
        }

        // ---------- screen stack ----------

        public void Push(UiScreen s)
        {
            if (s == null) return;
            s.Host = this;
            stack.Add(s);
            s.OnEnter();
        }

        public void Pop()
        {
            if (stack.Count == 0) return;
            var s = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            s.OnExit();
        }

        public void Replace(UiScreen s) { Pop(); Push(s); }

        public void PopToRoot() { while (stack.Count > 1) Pop(); }

        public void Clear() { while (stack.Count > 0) Pop(); }

        public static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- per frame ----------

        void Update()
        {
            if (ui == null) return;
            if (Screen.width != lastW || Screen.height != lastH) Resize();

            input.Poll();
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                var p = mouse.position.ReadValue() - new Vector2(Screen.width,Screen.height)*.5f;
                var size = image.rectTransform.sizeDelta;
                var point = new Vector2((.5f+p.x/size.x)*PixelUI.W,(.5f-p.y/size.y)*PixelUI.H);
                foreach (var pair in ui.FooterActions)
                {
                    if (!pair.Value.Contains(point)) continue;
                    switch(pair.Key)
                    {
                        case "Action": input.Action=true; break;
                        case "Action2": input.Action2=true; break;
                        case "Back": input.Back=true; break;
                        case "Confirm": input.Confirm=true; break;
                        case "PagePrev": input.PagePrev=true; break;
                        case "PageNext": input.PageNext=true; break;
                    }
                    break;
                }
                if (Top is ConfirmDialog dialog) dialog.Click(point,input);
            }
            ui.FooterActions.Clear();
            var top = Top;
            Sound.Input(input,top is GameHud);
            if (top != null) top.Tick(input, Mathf.Min(Time.unscaledDeltaTime, 0.1f));

            if (stack.Count == 0)
            {
                if (blank) return;
                ui.Clear(new Color32(0, 0, 0, 0));
                blank = true;
            }
            else
            {
                // draw from the lowest screen that is still visible
                int first = stack.Count - 1;
                while (first > 0 && !stack[first].Opaque) first--;
                ui.Clear(transparent ? new Color32(0, 0, 0, 0) : UiTheme.Black);
                for (int i = first; i < stack.Count; i++) { ui.FooterActions.Clear(); stack[i].Draw(ui); }
                blank = false;
            }
            texture.SetPixels32(ui.Canvas.Pixels);
            texture.Apply(false, false);
        }

        void OnDestroy()
        {
            Sound?.Release();
            if (texture != null) Destroy(texture);
        }
    }
}
