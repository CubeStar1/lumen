using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Hours of sun a day through the year, a bar for each month. A tap goes to that month.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class YearBars : MaskableGraphic, IPointerClickHandler
    {
        const float Gap = 7f;
        const float Stub = 3f;
        const float FullDay = 12f;

        IReadOnlyList<float> months = Array.Empty<float>();
        int current;

        /// <summary>A month has been tapped, from 1 to 12.</summary>
        public event Action<int> Picked;

        /// <param name="month">The month to pick out, from 1 to 12.</param>
        public void Show(IReadOnlyList<float> hours, int month)
        {
            (months, current) = (hours, month);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var step = (rect.width + Gap) / Mathf.Max(1, months.Count);
            for (var i = 0; i < months.Count; i++)
            {
                var height = Mathf.Max(Stub, rect.height * Mathf.Min(1f, months[i] / FullDay));
                var x = rect.xMin + step * i + (step - Gap) / 2f;
                var colour = i + 1 == current ? SunStyle.Bright : months[i] > 0f ? SunStyle.Pale : Theme.Track;
                ArcShapes.AddLine(vh, new Vector2(x, rect.yMin), new Vector2(x, rect.yMin + height), step - Gap, colour);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var rect = rectTransform.rect;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out var at))
                Picked?.Invoke(Mathf.Clamp((int)(Mathf.InverseLerp(rect.xMin, rect.xMax, at.x) * months.Count), 0, months.Count - 1) + 1);
        }
    }
}
