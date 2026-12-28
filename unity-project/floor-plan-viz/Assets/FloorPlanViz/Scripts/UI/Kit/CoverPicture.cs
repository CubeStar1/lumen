using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A picture across the top of a sheet of glass, with the sheet's own corners, that fades away towards its foot.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CoverPicture : MaskableGraphic
    {
        const int CornerRows = 10;
        const int FadeRows = 14;
        const float AppearSeconds = 0.4f;

        [SerializeField] float radius = 32f;

        [Tooltip("How far above its foot the picture has faded away, and over what height, to leave room for a title.")]
        [SerializeField] float clearFoot = 26f;
        [SerializeField] float fade = 70f;

        Texture picture;
        float focus = 0.5f;
        float strength;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        /// <param name="shown">The picture, or null for none.</param>
        /// <param name="height">Which part of a picture that is too tall to keep: 0 for its foot, 1 for its top.</param>
        public void Show(Texture shown, float height)
        {
            if (picture == shown && focus == height)
                return;
            if (picture == null || shown == null)
                strength = 0f;
            (picture, focus) = (shown, height);
            SetMaterialDirty();
            SetVerticesDirty();
        }

        void Update()
        {
            if (picture == null || strength >= 1f)
                return;
            strength = Mathf.MoveTowards(strength, 1f, Time.unscaledDeltaTime / AppearSeconds);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (picture == null)
                return;
            var rect = rectTransform.rect;
            var part = Crop(rect.width / Mathf.Max(1f, rect.height), picture.width / (float)picture.height, focus);
            for (var i = 0; i <= CornerRows; i++)
            {
                var angle = i / (float)CornerRows * Mathf.PI / 2f;
                AddRow(vh, rect, part, radius * (1f - Mathf.Cos(angle)), radius * (1f - Mathf.Sin(angle)));
            }
            for (var i = 0; i <= FadeRows; i++)
                AddRow(vh, rect, part, rect.height - clearFoot - fade * (1f - i / (float)FadeRows), 0f);
            for (var row = 0; row < vh.currentVertCount - 2; row += 2)
            {
                vh.AddTriangle(row, row + 1, row + 3);
                vh.AddTriangle(row, row + 3, row + 2);
            }
        }

        void AddRow(VertexHelper vh, Rect rect, Rect part, float down, float inset)
        {
            var gone = Mathf.InverseLerp(clearFoot + fade, clearFoot, rect.height - down);
            var ink = color;
            ink.a *= (1f - Mathf.SmoothStep(0f, 1f, gone)) * strength;
            foreach (var x in new[] { rect.xMin + inset, rect.xMax - inset })
            {
                var point = new Vector2(x, rect.yMax - down);
                vh.AddVert(point, ink, Rect.NormalizedToPoint(part, Rect.PointToNormalized(rect, point)));
            }
        }

        /// <summary>The part of a picture that covers a frame, as shares of its size from the bottom left.</summary>
        /// <param name="frame">The frame's width for each unit of its height, and <paramref name="aspect"/> the picture's.</param>
        public static Rect Crop(float frame, float aspect, float focus)
        {
            var size = aspect > frame ? new Vector2(frame / aspect, 1f) : new Vector2(1f, aspect / frame);
            return new Rect((1f - size.x) / 2f, (1f - size.y) * focus, size.x, size.y);
        }
    }
}
