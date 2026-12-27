using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A colour that comes up from nothing at the top to solid at the bottom, to run one part of a page into the next.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VerticalFade : MaskableGraphic
    {
        const int Steps = 8;

        [Tooltip("How far down the colour is solid already, as a share of the height.")]
        [SerializeField] float solidFrom = 1f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            for (var i = 0; i <= Steps + 1; i++)
            {
                var share = i > Steps ? 1f : i * solidFrom / Steps;
                var shade = color.WithAlpha(color.a * Mathf.SmoothStep(0f, 1f, share / Mathf.Max(solidFrom, 0.001f)));
                var y = Mathf.Lerp(rect.yMax, rect.yMin, share);
                vh.AddVert(new Vector3(rect.xMin, y), shade, Vector4.zero);
                vh.AddVert(new Vector3(rect.xMax, y), shade, Vector4.zero);
                if (i == 0)
                    continue;
                vh.AddTriangle(2 * i - 2, 2 * i - 1, 2 * i + 1);
                vh.AddTriangle(2 * i - 2, 2 * i + 1, 2 * i);
            }
        }
    }
}
