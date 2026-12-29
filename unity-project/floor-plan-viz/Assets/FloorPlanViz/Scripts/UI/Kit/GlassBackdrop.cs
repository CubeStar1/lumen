using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The picture that sheets of glass lie over. It keeps one softened copy, whose smaller and smaller levels are its blur, for all of them.
    /// </summary>
    public sealed class GlassBackdrop : MonoBehaviour
    {
        const int Shrink = 2;

        /// <summary>The picture's size, across, when it is looked at for how bright it is.</summary>
        const int GlanceWidth = 24;
        const float GlanceSeconds = 0.2f;

        static readonly Vector3 Luma = new(0.2126f, 0.7152f, 0.0722f);

        [Tooltip("The picture to follow, if it is one of ours. Otherwise the picture is given, and fills this rectangle.")]
        [SerializeField] RoundedPicture picture;

        [Tooltip("A larger area that the edges of the picture run on into. Without one, glass shows the picture only where it is over it.")]
        [SerializeField] RectTransform extent;

        Texture source;
        RenderTexture softened;
        bool isStale;
        bool isRedrawn;
        float[] brightness;
        int glanceWidth;
        float glanceAt;
        bool isGlancing;
        bool isWeighed;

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
                brightness = null;
            }
        }

        /// <summary>Has the same picture looked at again, as it has been drawn anew.</summary>
        public void Refresh() => isRedrawn = true;

        /// <summary>Whether the picture changes all the time, and has to be softened anew for every frame.</summary>
        public bool IsLive { private get; set; }

        /// <summary>Whether there is a lot to see in the picture, as in a real room, so that panels with much to read on them are to be milkier.</summary>
        public bool IsBusy { get; set; }

        /// <summary>
        /// Whether all glass over the picture is smoky, so a page keeps to one tone, or null for each sheet to go by what is behind it.
        /// </summary>
        public bool? IsDark { get; set; }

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

        /// <summary>How bright the picture looks behind a sheet, from 0 to 1, or null while that isn't known.</summary>
        /// <param name="spot">Where the sheet is, by <see cref="Locate"/>.</param>
        public float? Brightness(Vector4 spot, Vector2 size)
        {
            isWeighed = true;
            if (brightness == null)
                return null;
            var rows = brightness.Length / glanceWidth;
            var reach = new Vector2(Mathf.Abs(spot.z) * size.x, Mathf.Abs(spot.w) * size.y) / 2f;
            var (left, right) = Cells(spot.x, reach.x, glanceWidth);
            var (bottom, top) = Cells(spot.y, reach.y, rows);
            var sum = 0f;
            for (var y = bottom; y <= top; y++)
                for (var x = left; x <= right; x++)
                    sum += brightness[y * glanceWidth + x];
            return sum / ((right - left + 1) * (top - bottom + 1));
        }

        static (int first, int last) Cells(float middle, float reach, int count) =>
            (Mathf.Clamp(Mathf.FloorToInt((middle - reach) * count), 0, count - 1), Mathf.Clamp(Mathf.FloorToInt((middle + reach) * count), 0, count - 1));

        /// <summary>Has a look at how bright the picture is, every so often, without waiting for the answer.</summary>
        void Glance()
        {
            if (isGlancing || Time.unscaledTime < glanceAt)
                return;
            glanceAt = Time.unscaledTime + GlanceSeconds;
            var level = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(softened.width / (float)GlanceWidth, 2f)), 0, softened.mipmapCount - 1);
            var (width, asked) = (Mathf.Max(1, softened.width >> level), source);
            isGlancing = true;
            AsyncGPUReadback.Request(softened, level, TextureFormat.RGBA32, answer =>
            {
                isGlancing = false;
                if (this == null || answer.hasError || source != asked)
                    return;
                Weigh(answer.GetData<Color32>(), width);
            });
        }

        void Weigh(NativeArray<Color32> pixels, int width)
        {
            glanceWidth = width;
            if (brightness == null || brightness.Length != pixels.Length)
                brightness = new float[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
                brightness[i] = (pixels[i].r * Luma.x + pixels[i].g * Luma.y + pixels[i].b * Luma.z) / 255f;
        }

        Vector2 SpotAt(Rect area, Vector2 point) => picture != null ? picture.SpotAt(point) : (point - area.min) / Vector2.Max(area.size, Vector2.one);

        void LateUpdate()
        {
            if (picture != null)
                Source = picture.color.a > 0.5f ? picture.Picture : null;
            if (source == null)
                return;
            if (isStale || isRedrawn || IsLive)
                Soften();
            if (isWeighed && (IsLive || brightness == null))
                Glance();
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
            isStale = isRedrawn = false;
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
