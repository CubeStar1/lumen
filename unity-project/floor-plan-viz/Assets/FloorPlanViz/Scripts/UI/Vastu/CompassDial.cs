using FloorPlanViz.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The marks around a compass. The bearing that is at the top is changed by turning the whole of it.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CompassDial : MaskableGraphic
    {
        const int DegreesPerMark = 3;
        const float Edge = 0.96f;
        const float ShortMark = 0.05f;
        const float LongMark = 0.09f;

        static readonly Color Face = Color.Lerp(Theme.Brand, Color.white, 0.06f);
        static readonly Color Rim = Color.Lerp(Theme.Brand, Color.white, 0.2f);

        /// <summary>The bearing at the top of the dial.</summary>
        public float Heading
        {
            set => rectTransform.localEulerAngles = Vector3.forward * value;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var radius = rect.width / 2f;
            ArcShapes.AddBand(vh, rect.center, 1f, radius, 0f, 360f, Face);
            ArcShapes.AddBand(vh, rect.center, radius - 1f, radius, 0f, 360f, Rim);
            for (var bearing = 0; bearing < 360; bearing += DegreesPerMark)
            {
                var isMajor = bearing % Bearing.Sector == 0;
                var way = Bearing.Towards(bearing);
                var from = radius * (Edge - (isMajor ? LongMark : ShortMark));
                ArcShapes.AddLine(vh, rect.center + way * from, rect.center + way * (radius * Edge), 2f, Color.white.WithAlpha(isMajor ? 0.95f : 0.35f));
            }
        }
    }
}
