using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Turns everything on a large sheet of glass to its colours for the dark as the sheet goes smoky: ink white, and cards and tracks a faint
    /// light. It goes by the theme's own colours, so lists can be filled and marked as ever, and other colours stay as they are.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DuskInk : MonoBehaviour
    {
        static readonly Color PaleAccent = Theme.Hex(0x8CC4FF);

        /// <summary>A coloured ink darker than this is too dim on dark glass, and is lightened by this much.</summary>
        const float DimBelow = 0.42f;
        const float Lift = 0.55f;
        const float LeastColour = 0.3f;

        [SerializeField] GlassPanel sheet;

        readonly List<Graphic> graphics = new();
        readonly Dictionary<Graphic, (Color own, Color shown)> inked = new();

        void LateUpdate()
        {
            var dusk = sheet.Dusk;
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
                var goal = ForDark(own, graphic is TMP_Text);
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
            if (Is(colour, Theme.Brand) || Is(colour, Theme.Label))
                return Color.white.WithAlpha(colour.a);
            if (Is(colour, Theme.SecondaryLabel))
                return Color.white.WithAlpha(0.74f * colour.a);
            if (Is(colour, Theme.TertiaryLabel))
                return Color.white.WithAlpha(0.45f * colour.a);
            if (isInk && Is(colour, Theme.Accent))
                return PaleAccent.WithAlpha(colour.a);
            if (colour == Theme.Card)
                return Color.white.WithAlpha(0.1f);
            if (colour == Theme.Raised)
                return Color.white.WithAlpha(0.26f);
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
