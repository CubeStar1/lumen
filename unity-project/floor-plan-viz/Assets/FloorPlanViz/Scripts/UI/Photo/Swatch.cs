using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A disc in two colours, side by side.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Swatch : MaskableGraphic
    {
        /// <summary>A little past the middle, so its soft edge leaves no gap there.</summary>
        const float Hole = -0.6f;

        [SerializeField] Color left = Color.white;
        [SerializeField] Color right = Color.black;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var radius = Mathf.Min(rect.width, rect.height) / 2f;
            ArcShapes.AddBand(vh, rect.center, Hole, radius, 0f, 180f, right);
            ArcShapes.AddBand(vh, rect.center, Hole, radius, 180f, 360f, left);
        }
    }
}
