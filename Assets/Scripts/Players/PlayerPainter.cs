using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Uniform colors for one team. Later this comes from the team editor.</summary>
    [System.Serializable]
    public class TeamColors
    {
        public int Build, Appearance;
        public Color32 Helmet = new Color32(30, 62, 140, 255);
        public Color32 HelmetStripe = new Color32(236, 238, 226, 255);
        public Color32 Jersey = new Color32(30, 62, 140, 255);
        public Color32 JerseyTrim = new Color32(236, 238, 226, 255);
        public Color32 Pants = new Color32(220, 220, 210, 255);
        public Color32 Socks = new Color32(30, 62, 140, 255);
        public Color32 Skin = new Color32(176, 118, 82, 255);

        public static TeamColors Home() => new TeamColors();

        public static TeamColors Away() => new TeamColors
        {
            Helmet = new Color32(150, 32, 44, 255),
            HelmetStripe = new Color32(30, 30, 36, 255),
            Jersey = new Color32(150, 32, 44, 255),
            JerseyTrim = new Color32(250, 212, 40, 255),
            Pants = new Color32(40, 40, 48, 255),
            Socks = new Color32(150, 32, 44, 255),
            Skin = new Color32(222, 170, 130, 255),
        };
    }

    /// <summary>
    /// Placeholder 3/4-view player: drawn standing upright, seen slightly from above, with a
    /// ground shadow. This is what gives the Legend Bowl / College Bowl "tilted" look on a flat field.
    /// Two views: back (offense, moving up the screen) and front (defense, facing the camera).
    /// Pivot = the ground point between the feet.
    /// </summary>
    public static class PlayerPainter
    {
        public const int W = 16, H = 24;
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Outline = new Color32(20, 20, 26, 255);
        static readonly Color32 Shadow = new Color32(0, 0, 0, 90);
        static readonly Color32 Mask = new Color32(150, 150, 160, 255);
        static readonly Color32 Shoe = new Color32(24, 24, 28, 255);

        public static PixelCanvas Paint(TeamColors t, bool front, out Vector2 pivot01)
        {
            var body = new PixelCanvas(W, H, Clear);
            int cx = 8;

            // Legs (y 2..8): shoes, socks, pants.
            body.FillRect(cx - 4, 2, 3, 1, Shoe);  body.FillRect(cx + 1, 2, 3, 1, Shoe);
            body.FillRect(cx - 4, 3, 3, 2, t.Socks); body.FillRect(cx + 1, 3, 3, 2, t.Socks);
            body.FillRect(cx - 4, 5, 3, 4, t.Pants); body.FillRect(cx + 1, 5, 3, 4, t.Pants);
            body.FillRect(cx - 1, 7, 2, 2, t.Pants);

            // Torso (y 9..15) with shoulder pads (y 14..16) and arms.
            body.FillRect(cx - 4, 9, 8, 6, t.Jersey);
            body.FillRect(cx - 5, 14, 10, 3, t.Jersey);
            body.FillRect(cx - 5, 14, 10, 1, t.JerseyTrim);             // sleeve stripes
            body.FillRect(cx - 6, 10, 2, 4, t.Jersey);                    // arms
            body.FillRect(cx + 4, 10, 2, 4, t.Jersey);
            body.FillRect(cx - 6, 9, 2, 1, t.Skin);                       // hands
            body.FillRect(cx + 4, 9, 2, 1, t.Skin);
            // Number block (front and back), a simple 2-digit look.
            body.FillRect(cx - 3, 10, 2, 3, t.JerseyTrim);
            body.FillRect(cx + 1, 10, 2, 3, t.JerseyTrim);

            // Helmet (y 16..22), seen slightly from above.
            body.FillRect(cx - 3, 16, 6, 6, t.Helmet);
            body.FillRect(cx - 2, 22, 4, 1, t.Helmet);
            body.FillRect(cx - 4, 17, 8, 4, t.Helmet);
            body.FillRect(cx - 1, 18, 2, 5, t.HelmetStripe);              // center stripe on top
            if (front)
            {
                body.FillRect(cx - 2, 16, 4, 2, t.Skin);                  // face
                body.FillRect(cx - 3, 16, 6, 1, Mask);                    // face mask bars
                body.FillRect(cx - 3, 17, 1, 1, Mask);
                body.FillRect(cx + 2, 17, 1, 1, Mask);
                body.FillRect(cx - 1, 18, 2, 1, Mask);
            }
            else
            {
                body.FillRect(cx - 2, 16, 4, 1, t.Skin);                  // neck
            }

            // Shading on the right edge of each part for a little depth.
            for (int y = 2; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = body.Get(x, y);
                    if (p.a != 0 && body.Get(x + 1, y).a == 0) body.Set(x, y, Darken(p, 0.78f));
                }

            // Final: shadow, then outline around the body, then the body.
            var c = new PixelCanvas(W, H, Clear);
            for (int y = 0; y <= 2; y++)
                for (int x = -6; x <= 6; x++)
                    if (x * x / 36f + (y - 1) * (y - 1) / 2.2f <= 1f) c.Set(cx + x, y, Shadow);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (body.Get(x, y).a != 0) continue;
                    if (body.Get(x + 1, y).a != 0 || body.Get(x - 1, y).a != 0 ||
                        body.Get(x, y + 1).a != 0 || body.Get(x, y - 1).a != 0)
                        c.Set(x, y, Outline);
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (body.Get(x, y).a != 0) c.Set(x, y, body.Get(x, y));

            pivot01 = new Vector2(cx / (float)W, 1.5f / H);
            return c;
        }

        static Color32 Darken(Color32 c, float f) =>
            new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), c.a);
    }
}
