using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Keeps the ends of a shape half circles, whatever size it is laid out at.</summary>
    [RequireComponent(typeof(ShapeImage))]
    public sealed class RoundEnds : MonoBehaviour
    {
        ShapeImage shape;

        void OnEnable() => Fit();

        void OnRectTransformDimensionsChange() => Fit();

        void Fit()
        {
            shape = shape != null ? shape : GetComponent<ShapeImage>();
            if (shape.sprite == null)
                return;
            var size = shape.rectTransform.rect.size;
            var radius = Mathf.Min(size.x, size.y) / 2f;
            if (radius > 0f)
                shape.pixelsPerUnitMultiplier = shape.sprite.border.x / radius;
        }
    }
}
