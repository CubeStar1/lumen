using System.Collections.Generic;
using FloorPlanViz.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Turns everything on a large sheet of glass to its colours for the dark as the sheet goes smoky: ink white, and cards and tracks a faint
    /// light. A page without such a sheet turns with the look of the whole app. It goes by the theme's own colours, so lists can be filled and marked as ever, and other colours stay as they are.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DuskInk : MonoBehaviour
    {
        /// <summary>A coloured ink darker than this is too dim on dark glass, and is lightened by this much.</summary>
        const float DimBelow = 0.42f;
        const float Lift = 0.65f;
        const float LeastColour = 0.3f;
        const float NightStrength = 0.42f;

        /// <summary>A card on slate glass: bluer than white would make it.</summary>
        static readonly Color NightCard = new(0.7f, 0.8f, 1f, 0.028f);

        static readonly Color PaleRed = Theme.Hex(0xFF5A50);

        [Tooltip("The glass to go by, or none for a page.")]
        [SerializeField] GlassPanel sheet;

        readonly List<Graphic> graphics = new();
        readonly Dictionary<Graphic, (Color own, Color shown)> inked = new();

        void LateUpdate()
        {
            var dusk = sheet != null ? sheet.Dusk : Appearance.IsDark ? 1f : 0f;
            if (dusk > 0f)
                Apply(dusk);
            else if (inked.Count > 0)
                Restore();
        }

        void Apply(float dusk)
        {
            GetComponentsInChildren(false, graphics);
            foreach (var graphic in graphics)
            {
                if (graphic is TMP_SubMeshUI or GlassPanel)
                    continue;
                // A colour other than the one given here is new from whoever the graphic belongs to.
                var own = inked.TryGetValue(graphic, out var last) && graphic.color == last.shown ? last.own : graphic.color;
                var goal = own == TilePaint.Ink ? OnTile(graphic) : ForDark(own, graphic is TMP_Text);
                if (goal == own)
                {
                    inked.Remove(graphic);
                    continue;
                }
                var shown = Color.Lerp(own, goal, dusk);
                if (graphic.color != shown)
                    graphic.color = shown;
                inked[graphic] = (own, graphic.color);
            }
        }

        /// <summary>The ink of an icon by the tile it is on, which comes before it.</summary>
        Color OnTile(Graphic icon) =>
            icon.transform.parent.TryGetComponent<Graphic>(out var tile) && inked.TryGetValue(tile, out var paint) && TilePaint.IsTile(paint.own)
                ? TilePaint.Bright(paint.own)
                : icon.color;

        void Restore()
        {
            foreach (var (graphic, (own, shown)) in inked)
                if (graphic != null && graphic.color == shown)
                    graphic.color = own;
            inked.Clear();
        }

        /// <summary>What stands in for one of the theme's colours on dark glass. Any other colour is its own, but for dark inks.</summary>
        public static Color ForDark(Color colour, bool isInk)
        {
            // On slate the same light shows up more than over a dark room.
            var strength = isInk || !Appearance.IsDark ? 1f : NightStrength;
            if (Is(colour, Theme.Brand) || Is(colour, Theme.Label))
                return Color.white.WithAlpha(strength * colour.a);
            if (Is(colour, Theme.SecondaryLabel))
                return Color.white.WithAlpha(0.74f * colour.a);
            if (Is(colour, Theme.TertiaryLabel))
                return Color.white.WithAlpha(0.45f * colour.a);
            if (isInk && Is(colour, Theme.Accent))
                return Theme.PaleAccent.WithAlpha(colour.a);
            if (isInk && Is(colour, Theme.Red))
                return PaleRed.WithAlpha(colour.a);
            if (colour == Theme.Card)
                return Appearance.IsDark ? NightCard : Color.white.WithAlpha(0.1f);
            if (colour == Theme.Raised)
                return Color.white.WithAlpha(Appearance.IsDark ? 0.18f : 0.26f);
            if (colour == Theme.Notice)
                return Color.white.WithAlpha(0.1f);
            if (colour == Theme.Background)
                return Theme.DarkBackground;
            if (colour == PlanStage.LightPaper)
                return PlanStage.DarkPaper;
            if (colour == PlanStage.LightSky)
                return PlanStage.DarkSky;
            if (!isInk && TilePaint.IsTile(colour))
                return TilePaint.Deep(colour);
            return isInk && IsDim(colour) ? Color.Lerp(colour, Color.white, Lift).WithAlpha(colour.a) : colour;
        }

        static bool IsDim(Color ink)
        {
            Color.RGBToHSV(ink, out _, out var saturation, out _);
            return saturation > LeastColour && 0.2126f * ink.r + 0.7152f * ink.g + 0.0722f * ink.b < DimBelow;
        }

        static bool Is(Color colour, Color named) => colour.WithAlpha(1f) == named.WithAlpha(1f);
    }
}
