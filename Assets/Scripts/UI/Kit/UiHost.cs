using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProPixelFootball
{
    /// <summary>
    /// Shows the pixel UI on screen: owns the 480x270 canvas, the stack of screens and the input.
    /// The picture is scaled by whole numbers (crisp pixels) and centered.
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
            int scale = Mathf.Max(1, Mathf.Min(Screen.width / PixelUI.W, Screen.height / PixelUI.H));
            var rt = image.rectTransform;
            rt.sizeDelta = new Vector2(PixelUI.W * scale, PixelUI.H * scale);
            // keep the picture on whole screen pixels
            rt.anchoredPosition = new Vector2(((Screen.width - PixelUI.W * scale) % 2) * 0.5f, ((Screen.height - PixelUI.H * scale) % 2) * 0.5f);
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
            var top = Top;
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
                for (int i = first; i < stack.Count; i++) stack[i].Draw(ui);
                blank = false;
            }
            texture.SetPixels32(ui.Canvas.Pixels);
            texture.Apply(false, false);
        }

        void OnDestroy()
        {
            if (texture != null) Destroy(texture);
        }
    }
}
