using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A day from before sunrise until after sunset, in the colours of its sky.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DaySky : MaskableGraphic
    {
        const int Steps = 60;
        const int CapSteps = 10;
        const float Feather = 0.5f;

        SunReport report;

        public void Show(SunReport shown)
        {
            report = shown;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (report == null)
                return;
            var rect = rectTransform.rect;
            var radius = rect.height / 2f;
            for (var i = 0; i <= CapSteps; i++)
                AddColumn(vh, rect, radius * (1f - Mathf.Cos(i * Mathf.PI / 2f / CapSteps)));
            for (var i = 1; i < Steps; i++)
                AddColumn(vh, rect, Mathf.Lerp(radius, rect.width - radius, i / (float)Steps));
            for (var i = CapSteps; i >= 0; i--)
                AddColumn(vh, rect, rect.width - radius * (1f - Mathf.Cos(i * Mathf.PI / 2f / CapSteps)));
        }

        /// <summary>Adds the sky at one time, softly cut off to follow the round ends of the bar, and joins it to the one before.</summary>
        void AddColumn(VertexHelper vh, Rect rect, float along)
        {
            var sky = SunStyle.SkyAt(report.At(Mathf.Lerp(report.First, report.Last, along / rect.width)).Altitude);
            var radius = rect.height / 2f;
            var inset = radius - Mathf.Min(radius, Mathf.Min(along, rect.width - along));
            var half = Mathf.Sqrt(Mathf.Max(0f, radius * radius - inset * inset));
            var x = rect.xMin + along;
            var (outer, inner) = (half + Feather, Mathf.Max(0f, half - Feather));
            var first = vh.currentVertCount;
            foreach (var (y, colour) in new[] { (-outer, sky.WithAlpha(0f)), (-inner, sky), (inner, sky), (outer, sky.WithAlpha(0f)) })
                vh.AddVert(new Vector3(x, rect.center.y + y), colour, Vector4.zero);
            if (first == 0)
                return;
            for (var row = first - 4; row < first - 1; row++)
            {
                vh.AddTriangle(row, row + 1, row + 5);
                vh.AddTriangle(row, row + 5, row + 4);
            }
        }
    }
}
