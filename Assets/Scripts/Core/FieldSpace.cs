using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Real football measurements and the mapping from field yards to Unity world units.
    ///
    /// View (matches the Legend Bowl / College Bowl style):
    ///   - The field runs UP the screen; the offense moves toward the top.
    ///   - The camera is close: about 17-18 yards of field top to bottom at the default zoom.
    ///   - 10 pixels per yard in both directions, 10 pixels = 1 Unity unit, so 1 world unit = 1 yard.
    ///   - Players and objects are drawn standing up (3/4 view), so their sprites rise up the screen
    ///     from the spot where their feet touch the field.
    ///
    /// Field coordinates in yards:
    ///   along  = 0 at the back of the bottom end zone, 120 at the back of the top end zone.
    ///   across = 0 at the left sideline, 53.33 at the right sideline.
    /// World (0, 0) is the center of the 50-yard line.
    /// </summary>
    public static class FieldSpace
    {
        // Regulation dimensions (yards)
        public const float FieldLength = 120f;          // including both end zones
        public const float FieldWidth = 160f / 3f;      // 53 1/3 yards (160 feet)
        public const float EndZoneDepth = 10f;
        public const float ProHashFromSideline = 70.75f / 3f; // 70 ft 9 in

        // Pixel art scale
        public const int PixelsPerYard = 10;
        public const int PixelsPerUnit = 10;

        // Texture margins around the playing surface (sideline / team area)
        public const int MarginYardsAcross = 6;
        public const int MarginYardsAlong = 6;

        public static int FieldPixelsAcross => Mathf.RoundToInt(FieldWidth * PixelsPerYard);   // 533
        public static int FieldPixelsAlong => Mathf.RoundToInt(FieldLength * PixelsPerYard);   // 1200
        public static int MarginPixelsAcross => MarginYardsAcross * PixelsPerYard;             // 60
        public static int MarginPixelsAlong => MarginYardsAlong * PixelsPerYard;               // 60
        public static int TextureWidth => FieldPixelsAcross + 2 * MarginPixelsAcross;          // 653
        public static int TextureHeight => FieldPixelsAlong + 2 * MarginPixelsAlong;           // 1320

        /// <summary>Converts field yards to a world position (center of the 50 = 0,0).</summary>
        public static Vector3 ToWorld(float along, float across, float z = 0f)
        {
            return new Vector3(across - FieldWidth * 0.5f, along - FieldLength * 0.5f, z);
        }

        /// <summary>Converts a world position back to field yards (x = along, y = across).</summary>
        public static Vector2 ToYards(Vector3 world)
        {
            return new Vector2(world.y + FieldLength * 0.5f, world.x + FieldWidth * 0.5f);
        }

        /// <summary>Rounds a world position to the nearest whole pixel so sprites stay crisp.</summary>
        public static Vector3 SnapToPixel(Vector3 world)
        {
            float p = PixelsPerUnit;
            return new Vector3(Mathf.Round(world.x * p) / p, Mathf.Round(world.y * p) / p, world.z);
        }
    }
}
