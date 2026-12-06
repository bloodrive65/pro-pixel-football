using UnityEngine;

namespace ProPixelFootball
{
    /// <summary>
    /// 3/4 view draw order: things lower on the screen (closer to the camera) draw in front.
    /// Put this on anything that stands on the field: players, refs, posts, pylons.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class YSort : MonoBehaviour
    {
        public int Offset;
        SpriteRenderer sr;

        void LateUpdate()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            sr.sortingOrder = 10000 - Mathf.RoundToInt(transform.position.y * FieldSpace.PixelsPerUnit) + Offset;
        }
    }
}
