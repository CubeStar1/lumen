using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The small tinted squares with an icon that stand for rooms and the like: pastel with dark icons, or deep with bright ones in the dark.</summary>
    public static class TilePaint
    {
        public static readonly Color Sun = Theme.Hex(0xFFE3A8);
        public static readonly Color Vastu = Theme.Hex(0xD9CCF0);

        /// <summary>The icon on any of them.</summary>
        public static readonly Color Ink = new(0f, 0f, 0f, 0.55f);

        const float DeepSaturation = 0.68f;
        const float DeepValue = 0.42f;
        const float BrightSaturation = 0.46f;

        static readonly HashSet<Color> Tinted = RoomStyle.Types.Select(RoomStyle.Colour).Append(Sun).Append(Vastu).Append(Theme.Fill).ToHashSet();

        public static bool IsTile(Color colour) => Tinted.Contains(colour);

        public static Color Deep(Color tile) => Same(tile, DeepSaturation, DeepValue);

        public static Color Bright(Color tile) => Same(tile, BrightSaturation, 1f);

        /// <summary>The hue of a tile at another strength. One that is nearly grey stays so.</summary>
        static Color Same(Color tile, float strength, float value)
        {
            Color.RGBToHSV(tile, out var hue, out var saturation, out _);
            return Color.HSVToRGB(hue, strength * Mathf.InverseLerp(0.02f, 0.18f, saturation), value);
        }
    }
}
