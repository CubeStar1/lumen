using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Lays its children out like words: side by side, going on to a new line when one is full.</summary>
    public sealed class FlowLayout : LayoutGroup
    {
        [SerializeField] float spacing = 6f;

        float height;

        public override void CalculateLayoutInputVertical() => SetLayoutInputForAxis(height, height, height, -1f, 1);

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, LayoutUtility.DefaultMaxSize, 0f, 1f, 0);
        }

        /// <summary>The width is settled first, so the lines, and the height they need, are known by the time it is asked for.</summary>
        public override void SetLayoutHorizontal() => height = Arrange(0);

        public override void SetLayoutVertical() => Arrange(1);

        float Arrange(int axis)
        {
            var available = rectTransform.rect.width - padding.horizontal;
            float x = 0f, y = 0f, line = 0f;
            foreach (var child in rectChildren)
            {
                var width = Mathf.Min(LayoutUtility.GetPreferredWidth(child), available);
                var tall = LayoutUtility.GetPreferredHeight(child);
                if (x > 0f && x + width > available)
                {
                    x = 0f;
                    y += line + spacing;
                    line = 0f;
                }
                if (axis == 0)
                    SetChildAlongAxis(child, 0, padding.left + x, width);
                else
                    SetChildAlongAxis(child, 1, padding.top + y, tall);
                x += width + spacing;
                line = Mathf.Max(line, tall);
            }
            return y + line + padding.vertical;
        }
    }
}
