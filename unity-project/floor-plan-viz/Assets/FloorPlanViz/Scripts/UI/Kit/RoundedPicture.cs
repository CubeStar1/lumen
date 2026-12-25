using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A picture that fills its frame, cropped to it, with rounded corners drawn as geometry. Unlike a mask, it batches with its neighbours.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundedPicture : MaskableGraphic
    {
        const int CornerSteps = 6;

        [SerializeField] float radius = 10f;

        Texture picture;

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

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (picture == null)
                return;
            var rect = rectTransform.rect;
            var frame = rect.width / Mathf.Max(rect.height, 1f);
            var aspect = (float)picture.width / picture.height;
            var crop = aspect > frame ? new Vector2(frame / aspect, 1f) : new Vector2(1f, aspect / frame);

            void Add(Vector2 point)
            {
                var part = (point - rect.center) / rect.size;
                vh.AddVert(point, color, new Vector2(0.5f, 0.5f) + Vector2.Scale(part, crop));
            }

            Add(rect.center);
            var inset = Mathf.Min(radius, rect.width / 2f, rect.height / 2f);
            for (var corner = 0; corner < 4; corner++)
            {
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
    }
}
