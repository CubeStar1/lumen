using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A ring divided between what is favourable, acceptable and to be looked at.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VerdictRing : MaskableGraphic
    {
        const float Thickness = 7f;
        const float Gap = 5f;

        static readonly VastuRating[] Order = { VastuRating.Good, VastuRating.Fair, VastuRating.Poor };

        VastuReport report;

        public void Show(VastuReport shown)
        {
            report = shown;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var outer = Mathf.Min(rect.width, rect.height) / 2f;
            if (report == null || report.Findings.Count == 0)
            {
                ArcShapes.AddBand(vh, rect.center, outer - Thickness, outer, 0f, 360f, Theme.Track);
                return;
            }
            var from = 0f;
            foreach (var rating in Order)
            {
                var span = 360f * report.Count(rating) / report.Findings.Count;
                var gap = span < 360f ? Gap / 2f : 0f;
                if (span > 0f)
                    ArcShapes.AddBand(vh, rect.center, outer - Thickness, outer, from + gap, from + span - gap, VastuStyle.Colour(rating));
                from += span;
            }
        }
    }
}
