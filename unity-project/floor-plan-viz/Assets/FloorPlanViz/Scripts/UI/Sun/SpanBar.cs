using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The day from sunrise to sunset as a bar, filled while the sun is in a room, with a mark at the time on show.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SpanBar : MaskableGraphic
    {
        const float Thickness = 7f;
        const float MarkWidth = 2f;

        RoomSun room;
        SunReport report;
        float minute;

        public void Show(RoomSun shown, SunReport day)
        {
            (room, report) = (shown, day);
            SetVerticesDirty();
        }

        public void MoveTo(float time)
        {
            minute = time;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (report == null)
                return;
            var rect = rectTransform.rect;
            var middle = rect.center.y;
            float At(float time) => Mathf.Lerp(rect.xMin + Thickness / 2f, rect.xMax - Thickness / 2f, Mathf.InverseLerp(report.Sunrise, report.Sunset, time));
            Bar(vh, At(report.Sunrise), At(report.Sunset), middle, Theme.Fill);
            foreach (var span in room.Spans)
                Bar(vh, At(span.Start), At(span.End), middle, SunStyle.Bright);
            var x = At(minute);
            ArcShapes.AddLine(vh, new Vector2(x, rect.yMin), new Vector2(x, rect.yMax), MarkWidth, Theme.Brand);
        }

        static void Bar(VertexHelper vh, float from, float to, float y, Color colour)
        {
            const float hole = 0.6f;
            ArcShapes.AddBand(vh, new Vector2(from, y), hole, Thickness / 2f, 180f, 360f, colour);
            ArcShapes.AddBand(vh, new Vector2(to, y), hole, Thickness / 2f, 0f, 180f, colour);
            ArcShapes.AddLine(vh, new Vector2(from - 2f * hole, y), new Vector2(to + 2f * hole, y), Thickness - 1f, colour);
        }
    }
}
