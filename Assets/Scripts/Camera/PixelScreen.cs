using UnityEngine;
using UnityEngine.UI;

namespace ProPixelFootball
{
    /// <summary>
    /// Renders the game at a low "16-bit" resolution and scales it up to the screen
    /// in whole-number steps, so every pixel stays sharp and square.
    /// Attach to the main game camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PixelScreen : MonoBehaviour
    {
        [System.Serializable]
        public struct Preset
        {
            public string Name;
            public int Width;
            public int Height;
            public Preset(string name, int w, int h) { Name = name; Width = w; Height = h; }
        }

        public Preset[] Presets =
        {
            new Preset("Close", 320, 180),
            new Preset("Game", 480, 270),
            new Preset("Wide", 640, 360),
            new Preset("Full field", 2400, 1350),
        };

        [Tooltip("Which preset to start with (0 = Close, 1 = Game, 2 = Wide, 3 = Full field).")]
        public int StartPreset = 1;

        public Color LetterboxColor = Color.black;

        [Tooltip("Render-texture pixels per logical pixel. The visible field area is set by the preset; the RT is this many times denser.")]
        public int Density = 4;
        [Tooltip("Largest render-texture width; density drops (whole steps) to stay under it.")]
        public int MaxTextureWidth = 2400;

        /// <summary>Density actually used for the current preset (1..Density, RT width capped at MaxTextureWidth).</summary>
        public int RtDensity { get; private set; } = 1;
        public int TextureWidth => Current.Width * RtDensity;
        public int TextureHeight => Current.Height * RtDensity;
        /// <summary>World units per render-texture pixel (snap step for the camera).</summary>
        public float WorldPerPixel => 1f / (FieldSpace.PixelsPerUnit * RtDensity);

        public static int DensityFor(int presetWidth, int density, int maxWidth)
        {
            int d = Mathf.Max(1, density);
            while (d > 1 && presetWidth * d > maxWidth) d--;
            return d;
        }

        public int CurrentPreset { get; private set; }
        public Preset Current => Presets[CurrentPreset];

        /// <summary>Visible area in world units (half width, half height).</summary>
        public Vector2 HalfExtents => new Vector2(
            Current.Width * 0.5f / FieldSpace.PixelsPerUnit,
            Current.Height * 0.5f / FieldSpace.PixelsPerUnit);

        Camera cam;
        RenderTexture rt;
        RawImage image;
        int lastScreenW, lastScreenH;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;

            // A blank camera draws the black letterbox behind the scaled-up picture.
            var bg = new GameObject("PixelScreen Background Camera");
            bg.transform.SetParent(transform, false);
            var bgCam = bg.AddComponent<Camera>();
            bgCam.clearFlags = CameraClearFlags.SolidColor;
            bgCam.backgroundColor = LetterboxColor;
            bgCam.cullingMask = 0;
            bgCam.depth = cam.depth - 10;
            bgCam.orthographic = true;

            var canvasGo = new GameObject("PixelScreen Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            canvas.pixelPerfect = true;

            var imgGo = new GameObject("Picture");
            imgGo.transform.SetParent(canvasGo.transform, false);
            image = imgGo.AddComponent<RawImage>();
            image.raycastTarget = false;
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;

            SetPreset(Mathf.Clamp(StartPreset, 0, Presets.Length - 1));
        }

        public void SetPreset(int index)
        {
            index = Mathf.Clamp(index, 0, Presets.Length - 1);
            CurrentPreset = index;
            var p = Presets[index];

            if (rt != null)
            {
                cam.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
            RtDensity = DensityFor(p.Width, Density, MaxTextureWidth);
            rt = new RenderTexture(p.Width * RtDensity, p.Height * RtDensity, 24, RenderTextureFormat.ARGB32)
            {
                name = "PixelScreen " + p.Name,
                filterMode = FilterMode.Point,
                antiAliasing = 1,
                useMipMap = false
            };
            rt.Create();
            cam.targetTexture = rt;
            cam.orthographicSize = p.Height * 0.5f / FieldSpace.PixelsPerUnit;
            image.texture = rt;
            Resize();
        }

        public void ZoomIn() => SetPreset(CurrentPreset - 1);
        public void ZoomOut() => SetPreset(CurrentPreset + 1);

        void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH) Resize();
        }

        void Resize()
        {
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            var p = Presets[CurrentPreset];
            float fit = Mathf.Min(Screen.width / (float)p.Width, Screen.height / (float)p.Height);
            // Whole-number scale of the logical preset (crisp, square pixels) unless that would leave big black
            // borders, e.g. in a small editor Game tab. At 1080p the Game preset is 4x, i.e. its 1920 px RT shows 1:1.
            float scale = fit >= 1f && Mathf.Floor(fit) / fit >= 0.85f ? Mathf.Floor(fit) : fit;
            image.rectTransform.sizeDelta = new Vector2(p.Width * scale, p.Height * scale);
        }

        void OnValidate()
        {
            var c = GetComponent<Camera>();
            if (c != null && Presets != null && Presets.Length > 0)
            {
                c.orthographic = true;
                c.orthographicSize = Presets[Mathf.Clamp(StartPreset, 0, Presets.Length - 1)].Height * 0.5f / FieldSpace.PixelsPerUnit;
            }
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
