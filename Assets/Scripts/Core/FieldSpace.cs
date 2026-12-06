using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// Real football measurements and the mapping from field yards to Unity world units.
    ///
    /// The view is a 16-bit style 3/4 camera (like Legend Bowl / College Bowl):
    ///   - The field runs left to right on screen.
    ///   - Along the field (X): 8 pixels per yard.
    ///   - Across the field (Y): 6 pixels per yard (squashed to fake the tilted camera).
    ///   - 8 pixels = 1 Unity unit, so 1 world unit = 1 yard along X and 0.75 yard across Y.
    ///
    /// Field coordinates in yards: X = 0 at the back of the left end zone, 120 at the back of the right one.
    /// Y = 0 at the bottom sideline, 53.33 at the top sideline.
    /// </summary>
    public static class FieldSpace
    {
        // Regulation dimensions (yards)
        public const float FieldLength = 120f;          // including both end zones
        public const float FieldWidth = 160f / 3f;      // 53 1/3 yards (160 feet)
        public const float EndZoneDepth = 10f;
        public const float ProHashFromSideline = 70.75f / 3f; // 70 ft 9 in

        // Pixel art scale
        public const int PixelsPerYardX = 8;
        public const int PixelsPerYardY = 6;
        public const int PixelsPerUnit = 8;
        public const float DepthSquash = (float)PixelsPerYardY / PixelsPerYardX; // 0.75

        // Texture margins around the playing surface (sideline/team area)
        public const int MarginYardsX = 5;
        public const int MarginYardsY = 6;

        public static int FieldPixelsX => Mathf.RoundToInt(FieldLength * PixelsPerYardX);   // 960
        public static int FieldPixelsY => Mathf.RoundToInt(FieldWidth * PixelsPerYardY);    // 320
        public static int MarginPixelsX => MarginYardsX * PixelsPerYardX;                   // 40
        public static int MarginPixelsY => MarginYardsY * PixelsPerYardY;                   // 36
        public static int TexturePixelsX => FieldPixelsX + 2 * MarginPixelsX;               // 1040
        public static int TexturePixelsY => FieldPixelsY + 2 * MarginPixelsY;               // 392

        /// <summary>Converts field yards to a world position (midfield center = 0,0).</summary>
        public static Vector3 ToWorld(float yardX, float yardY, float z = 0f)
        {
            return new Vector3(yardX - FieldLength * 0.5f, (yardY - FieldWidth * 0.5f) * DepthSquash, z);
        }

        /// <summary>Converts a world position back to field yards.</summary>
        public static Vector2 ToYards(Vector3 world)
        {
            return new Vector2(world.x + FieldLength * 0.5f, world.y / DepthSquash + FieldWidth * 0.5f);
        }

        /// <summary>Rounds a world position to the nearest whole screen pixel so sprites stay crisp.</summary>
        public static Vector3 SnapToPixel(Vector3 world)
        {
            float p = PixelsPerUnit;
            return new Vector3(Mathf.Round(world.x * p) / p, Mathf.Round(world.y * p) / p, world.z);
        }
    }
}
