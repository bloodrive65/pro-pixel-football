using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>Turns a team's three colors into home and away uniforms.</summary>
    public static class Uniforms
    {
        static readonly Color32 White = new Color32(238, 240, 234, 255);
        static readonly Color32[] SkinTones =
        {
            new Color32(244, 208, 170, 255), new Color32(226, 178, 138, 255), new Color32(198, 146, 104, 255),
            new Color32(164, 112, 76, 255), new Color32(124, 82, 56, 255), new Color32(88, 58, 42, 255),
        };

        /// <summary>home = team-color jersey, away = white jersey with team-color trim.</summary>
        public static TeamColors For(Team team, bool home)
        {
            if (team == null) return home ? TeamColors.Home() : TeamColors.Away();
            Color32 primary = Hex(team.PrimaryColor), secondary = Hex(team.SecondaryColor), trim = Hex(team.TrimColor);
            // the lightest of the secondary/trim colors makes the pants readable against the jersey
            Color32 light = Luma(trim) >= Luma(secondary) ? trim : secondary;
            if (Luma(light) < 150) light = White;
            var c = new TeamColors
            {
                Helmet = primary,
                HelmetStripe = secondary,
                Skin = SkinTones[2],
            };
            if (home)
            {
                c.Jersey = primary; c.JerseyTrim = secondary; c.Pants = light; c.Socks = primary;
            }
            else
            {
                c.Jersey = White; c.JerseyTrim = primary;
                c.Pants = Luma(primary) < 170 ? primary : secondary; c.Socks = Luma(primary) < 170 ? secondary : primary;
            }
            return c;
        }

        /// <summary>Skin tone 0 (lightest) to 5 (darkest); other numbers wrap around.</summary>
        public static Color32 Skin(int tone) => SkinTones[((tone % SkinTones.Length) + SkinTones.Length) % SkinTones.Length];

        /// <summary>"#RRGGBB" to a color. Bad text gives mid grey.</summary>
        public static Color32 Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return new Color32(128, 128, 128, 255);
            string h = hex.TrimStart('#');
            if (h.Length < 6) return new Color32(128, 128, 128, 255);
            try
            {
                return new Color32(
                    System.Convert.ToByte(h.Substring(0, 2), 16), System.Convert.ToByte(h.Substring(2, 2), 16),
                    System.Convert.ToByte(h.Substring(4, 2), 16), 255);
            }
            catch (System.Exception) { return new Color32(128, 128, 128, 255); }
        }

        /// <summary>Perceived brightness 0..255.</summary>
        public static int Luma(Color32 c) => (c.r * 299 + c.g * 587 + c.b * 114) / 1000;

        public static Color32 Darken(Color32 c, float amount) => PixelUI.Mix(c, new Color32(0, 0, 0, c.a), amount);
        public static Color32 Lighten(Color32 c, float amount) => PixelUI.Mix(c, new Color32(255, 255, 255, c.a), amount);

        /// <summary>White or near-black, whichever reads best on top of the given color.</summary>
        public static Color32 TextOn(Color32 background) => Luma(background) > 150 ? new Color32(18, 20, 24, 255) : new Color32(240, 241, 236, 255);
    }
}
