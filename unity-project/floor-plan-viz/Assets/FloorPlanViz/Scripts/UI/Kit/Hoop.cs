using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A ring along the edge of its rectangle, around the one of several round things that is chosen.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Hoop : MaskableGraphic
    {
        const float Thickness = 2.5f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var outer = Mathf.Min(rect.width, rect.height) / 2f;
            ArcShapes.AddBand(vh, rect.center, outer - Thickness, outer, 0f, 360f, color);
        }
    }
}
