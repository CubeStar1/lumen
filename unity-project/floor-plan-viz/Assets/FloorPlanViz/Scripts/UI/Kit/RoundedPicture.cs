using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public enum PictureFit
    {
        /// <summary>Covers the frame, cropping whatever doesn't fit.</summary>
        Fill,

        /// <summary>Shows the whole picture, leaving the rest of the frame empty.</summary>
        Contain,

        /// <summary>As tall as the frame. A wider frame is filled by the picture's own edges, which suits a subject on a plain background.</summary>
        Height,
    }

    /// <summary>A picture in a frame with rounded corners drawn as geometry. Unlike a mask, it batches with its neighbours.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundedPicture : MaskableGraphic
    {
        const int CornerSteps = 6;

        [SerializeField] float radius = 10f;
        [SerializeField] bool squareBottom;
        [SerializeField] PictureFit fit;

        Texture picture;
        Rect part = new(0f, 0f, 1f, 1f);

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        public Texture Picture
        {
            get => picture;
            set
            {
                if (picture == value)
                    return;
                picture = value;
                SetMaterialDirty();
                SetVerticesDirty();
            }
        }

        /// <summary>The part of the picture to show as if it were all of it, as shares of its size from the bottom left.</summary>
        public Rect Part
        {
            set
            {
                part = value;
                SetVerticesDirty();
            }
        }

        float Aspect => picture == null ? 1f : picture.width * part.width / (picture.height * part.height);

        /// <summary>Where a spot of the picture is in the frame, given as shares of the picture's width and height from the bottom left.</summary>
        public Vector2 Locate(Vector2 spot)
        {
            var rect = rectTransform.rect;
            var offset = (spot - Vector2.one * 0.5f) / Crop(rect.width / Mathf.Max(rect.height, 1f), Aspect);
            return rect.center + Vector2.Scale(offset, rect.size);
        }

        /// <summary>The spot of the picture that shows at a point of the frame, the other way round from <see cref="Locate"/>.</summary>
        public Vector2 SpotAt(Vector2 point)
        {
            var rect = rectTransform.rect;
            var offset = (point - rect.center) / Vector2.Max(rect.size, Vector2.one);
            return Vector2.one * 0.5f + Vector2.Scale(offset, Crop(rect.width / Mathf.Max(rect.height, 1f), Aspect));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (picture == null)
                return;
            var rect = rectTransform.rect;
            var aspect = Aspect;
            if (fit == PictureFit.Contain)
                rect = Within(rect, aspect);
            var crop = Crop(rect.width / Mathf.Max(rect.height, 1f), aspect);

            void Add(Vector2 point)
            {
                var offset = Vector2.one * 0.5f + Vector2.Scale((point - rect.center) / rect.size, crop);
                vh.AddVert(point, color, part.min + Vector2.Scale(offset, part.size));
            }

            Add(rect.center);
            for (var corner = 0; corner < 4; corner++)
            {
                var inset = squareBottom && corner >= 2 ? 0f : Mathf.Min(radius, rect.width / 2f, rect.height / 2f);
                var pivot = new Vector2(corner is 0 or 3 ? rect.xMax - inset : rect.xMin + inset, corner < 2 ? rect.yMax - inset : rect.yMin + inset);
                for (var i = 0; i <= CornerSteps; i++)
                {
                    var angle = (corner + i / (float)CornerSteps) * Mathf.PI / 2f;
                    Add(pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * inset);
                }
            }
            var rim = vh.currentVertCount - 1;
            for (var i = 0; i < rim; i++)
                vh.AddTriangle(0, 1 + (i + 1) % rim, 1 + i);
        }

        /// <summary>The share of the picture's width and height that the frame shows.</summary>
        Vector2 Crop(float frame, float aspect) => fit switch
        {
            PictureFit.Contain => Vector2.one,
            PictureFit.Height => new Vector2(frame / aspect, 1f),
            _ => aspect > frame ? new Vector2(frame / aspect, 1f) : new Vector2(1f, aspect / frame),
        };

        static Rect Within(Rect frame, float aspect)
        {
            var size = new Vector2(Mathf.Min(frame.width, frame.height * aspect), Mathf.Min(frame.height, frame.width / aspect));
            return new Rect(frame.center - size / 2f, size);
        }
    }
}
