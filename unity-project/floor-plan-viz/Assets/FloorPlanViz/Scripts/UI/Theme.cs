using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The app's name, and the iOS system colours (light appearance) used across it.</summary>
    public static class Theme
    {
        public const string AppName = "Lumen";

        /// <summary>The ink of the app's name.</summary>
        public static readonly Color Brand = Hex(0x101B2D);

        public static readonly Color Background = Hex(0xF2F2F7);
        public static readonly Color Surface = Color.white;
        public static readonly Color Label = Hex(0x1C1C1E);
        public static readonly Color SecondaryLabel = Hex(0x666A74);
        public static readonly Color TertiaryLabel = Hex(0xC4C4C6);

        /// <summary>A hairline, a quiet button or the track of a switch, on any light surface.</summary>
        public static readonly Color Separator = Brand.WithAlpha(0.2f);
        public static readonly Color Shade = Brand.WithAlpha(0.17f);

        /// <summary>A card on a sheet of glass.</summary>
        public static readonly Color Card = new(1f, 1f, 1f, 0.42f);

        /// <summary>The part of a switch that slides, on a card or a sheet of glass.</summary>
        public static readonly Color Raised = new(1f, 1f, 1f, 0.95f);

        public static readonly Color Fill = Hex(0xE9E9EE);
        public static readonly Color Accent = Hex(0x007AFF);
        public static readonly Color AccentTint = new(0f, 0.48f, 1f, 0.12f);
        public static readonly Color Green = Hex(0x34C759);
        public static readonly Color Orange = Hex(0xFF9500);
        public static readonly Color Red = Hex(0xFF3B30);
        public static readonly Color Scrim = new(0f, 0f, 0f, 0.3f);
        public static readonly Color OnGlass = Color.white;

        /// <summary>The blue light of the generation scene.</summary>
        public static readonly Color Hologram = Hex(0x5EC8FF);

        public static Color Hex(uint rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);

        public static Color WithAlpha(this Color colour, float alpha) => new(colour.r, colour.g, colour.b, alpha);
    }
}
