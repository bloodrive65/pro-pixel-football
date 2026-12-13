using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>The neutral dark look shared by every screen. Team art supplies the color.</summary>
    public static class UiTheme
    {
        public static readonly Color32 Black = new Color32(0, 0, 0, 255);
        public static readonly Color32 Bg0 = new Color32(12, 13, 16, 255);       // darkest background
        public static readonly Color32 Bg1 = new Color32(30, 32, 37, 255);       // lighter background
        public static readonly Color32 Panel = new Color32(36, 39, 45, 255);     // boxes
        public static readonly Color32 PanelHi = new Color32(62, 66, 75, 255);   // highlighted row / box
        public static readonly Color32 Line = new Color32(88, 93, 104, 255);     // borders and rules
        public static readonly Color32 Text = new Color32(238, 239, 234, 255);
        public static readonly Color32 TextDim = new Color32(148, 153, 162, 255);
        public static readonly Color32 Accent = new Color32(230, 184, 76, 255);  // the one highlight color (goal-post gold): use sparingly
        public static readonly Color32 Good = new Color32(88, 204, 96, 255);
        public static readonly Color32 Warn = new Color32(238, 204, 72, 255);
        public static readonly Color32 Bad = new Color32(222, 78, 66, 255);
        public static readonly Color32 Orange = new Color32(236, 144, 56, 255);
        public static readonly Color32 Shadow = new Color32(0, 0, 0, 150);

        /// <summary>Color for a 0-99 rating: green, yellow-green, yellow, orange, red.</summary>
        public static Color32 RatingColor(int rating)
        {
            if (rating >= 85) return Good;
            if (rating >= 75) return new Color32(172, 212, 84, 255);
            if (rating >= 65) return Warn;
            if (rating >= 55) return Orange;
            return Bad;
        }

        /// <summary>Standard dark background: soft top-to-bottom gradient with a faint lit band.</summary>
        public static void Backdrop(PixelUI ui)
        {
            ui.Fill(0, 0, PixelUI.W, PixelUI.H, Bg0);
            ui.GradientV(0, 0, PixelUI.W, 150, Bg1, Bg0);
            // faint spotlight band low on the screen, like studio lighting
            ui.GradientV(0, 168, PixelUI.W, 34, new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 12));
            ui.GradientV(0, 202, PixelUI.W, 34, new Color32(255, 255, 255, 12), new Color32(255, 255, 255, 0));
        }

        public const int TitleBarHeight = 24;

        /// <summary>Standard top bar with the screen title.</summary>
        public static void TitleBar(PixelUI ui, string title)
        {
            ui.GradientV(0, 0, PixelUI.W, TitleBarHeight, new Color32(0, 0, 0, 235), new Color32(0, 0, 0, 170));
            ui.Blend(0, TitleBarHeight, PixelUI.W, 1, Line);
            ui.Text(title, PixelUI.W / 2, 7, Text, PixFont.Big, Align.Center);
        }
    }
}
