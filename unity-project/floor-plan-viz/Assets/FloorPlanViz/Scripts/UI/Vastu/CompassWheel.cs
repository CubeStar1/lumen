using FloorPlanViz.Geometry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The compass around the 2D floor plan, with faint lines that divide the plan into its eight directions.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CompassWheel : MaskableGraphic
    {
        public const float WidthShare = 0.13f;
        public const float ArrowShare = 0.08f;

        const float Gap = 0.4f;
        const float SpokeWidth = 1.2f;
        const float LetterShare = 0.44f;

        static readonly Color PaleRing = Theme.Hex(0xF6F6F8);

        static Color Major => Appearance.IsDark ? Color.white.WithAlpha(0.16f) : Theme.Surface;
        static Color Minor => Appearance.IsDark ? Color.white.WithAlpha(0.11f) : PaleRing;
        static Color Ink => Theme.Mark.WithAlpha(Appearance.IsDark ? 0.9f : 0.7f);
        static Color Spoke => Theme.Mark.WithAlpha(0.2f);
        static readonly Color North = Theme.Red;

        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] TMP_Text[] letters;

        float top;
        Vector2 centre;
        float inner;

        float Inner => inner * outline.Scale;

        float Outer => Inner * (1f + WidthShare);

        /// <param name="bearing">The bearing of the plan's top.</param>
        /// <param name="middle">The point of the plan that directions are seen from.</param>
        /// <param name="radius">The hole of the ring, in metres.</param>
        public void Show(float bearing, Vector2 middle, float radius)
        {
            (top, centre, inner) = (bearing, middle, radius);
            gameObject.SetActive(true);
            Arrange();
        }

        public void Hide() => gameObject.SetActive(false);

        protected override void OnEnable()
        {
            base.OnEnable();
            if (outline != null)
                outline.Arranged += Arrange;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (outline != null)
                outline.Arranged -= Arrange;
        }

        void Arrange()
        {
            for (var i = 0; i < letters.Length; i++)
            {
                letters[i].text = Bearing.Letter(i);
                letters[i].color = i == 0 ? North : Ink;
                letters[i].fontSize = (Outer - Inner) * LetterShare;
                letters[i].rectTransform.anchoredPosition = Place(i * Bearing.Sector, (Inner + Outer) / 2f);
            }
            SetVerticesDirty();
        }

        Vector2 Place(float bearing, float radius) => outline.Locate(centre) + Bearing.OnPlan(bearing, top) * radius;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (outline == null || outline.Level == null || inner <= 0f)
                return;
            var middle = outline.Locate(centre);
            for (var i = 0; i < Bearing.Sectors; i++)
            {
                var from = (i - 0.5f) * Bearing.Sector - top;
                ArcShapes.AddLine(vh, middle, Place((i - 0.5f) * Bearing.Sector, Inner), SpokeWidth, Spoke);
                ArcShapes.AddBand(vh, middle, Inner, Outer, from + Gap, from + Bearing.Sector - Gap, i % 2 == 0 ? Major : Minor);
            }
            var foot = Outer * 1.015f;
            ArcShapes.AddTriangle(vh, Place(-3.2f, foot), Place(0f, Outer * (1f + ArrowShare)), Place(3.2f, foot), Theme.Red);
        }
    }
}
