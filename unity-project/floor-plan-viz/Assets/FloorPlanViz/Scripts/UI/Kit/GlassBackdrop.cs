using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The picture that sheets of glass lie over. It keeps one softened copy, whose smaller and smaller levels are its blur, for all of them.
    /// </summary>
    public sealed class GlassBackdrop : MonoBehaviour
    {
        const int Shrink = 2;

        [Tooltip("The picture to follow, if it is one of ours. Otherwise the picture is given, and fills this rectangle.")]
        [SerializeField] RoundedPicture picture;

        [Tooltip("A larger area that the edges of the picture run on into. Without one, glass shows the picture only where it is over it.")]
        [SerializeField] RectTransform extent;

        Texture source;
        RenderTexture softened;
        bool isStale;

        /// <summary>The picture, or null while there is nothing to see through glass.</summary>
        public Texture Source
        {
            get => source;
            set
            {
                if (source == value)
                    return;
                source = value;
                isStale = true;
            }
        }

        /// <summary>Whether the picture changes all the time, and has to be softened anew for every frame.</summary>
        public bool IsLive { private get; set; }

        /// <summary>The picture with its blurred levels, or null.</summary>
        public Texture Softened => isActiveAndEnabled && source != null && !isStale ? softened : null;

        /// <summary>
        /// The spot of the picture behind the middle of a sheet, and how far it moves for every point across the sheet, both as shares of its
        /// width and height. False if the sheet isn't over the picture.
        /// </summary>
        public bool Locate(RectTransform sheet, out Vector4 spot)
        {
            var area = (RectTransform)transform;
            Vector2 middle = area.InverseTransformPoint(sheet.TransformPoint(sheet.rect.center));
            Vector2 step = area.InverseTransformVector(sheet.TransformVector(new Vector3(1f, 1f, 0f)));
            var from = SpotAt(area.rect, middle);
            var along = SpotAt(area.rect, middle + step) - from;
            spot = new Vector4(from.x, from.y, along.x, along.y);
            return extent == null ? area.rect.Contains(middle) : extent.rect.Contains(extent.InverseTransformPoint(sheet.TransformPoint(sheet.rect.center)));
        }

        Vector2 SpotAt(Rect area, Vector2 point) => picture != null ? picture.SpotAt(point) : (point - area.min) / Vector2.Max(area.size, Vector2.one);

        void LateUpdate()
        {
            if (picture != null)
                Source = picture.color.a > 0.5f ? picture.Picture : null;
            if (source != null && (isStale || IsLive))
                Soften();
        }

        void Soften()
        {
            var (width, height) = (Mathf.Max(1, source.width / Shrink), Mathf.Max(1, source.height / Shrink));
            if (softened == null || softened.width != width || softened.height != height)
            {
                Release();
                softened = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    name = "Behind glass", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                };
            }
            Graphics.Blit(source, softened);
            softened.GenerateMips();
            isStale = false;
        }

        void Release()
        {
            if (softened == null)
                return;
            softened.Release();
            Destroy(softened);
            softened = null;
        }

        void OnDestroy() => Release();
    }
}
