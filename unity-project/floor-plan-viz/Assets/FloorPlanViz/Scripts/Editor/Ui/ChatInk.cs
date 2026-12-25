using FloorPlanViz.UI;
using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>The colours a conversation is set in: on a page's white panel, or on dark glass over the camera view.</summary>
    sealed class ChatInk
    {
        public Color Text { get; private set; }
        public Color Faint { get; private set; }
        public Color Line { get; private set; }
        public Color Tile { get; private set; }
        public Color Bubble { get; private set; }
        public Color Link { get; private set; }
        public Color Box { get; private set; }
        public Color StopDisc { get; private set; }
        public bool IsGlass { get; private set; }

        public static readonly ChatInk OnPaper = new()
        {
            Text = Theme.Label,
            Faint = Theme.SecondaryLabel,
            Line = Theme.Separator,
            Tile = Theme.Background,
            Bubble = Theme.Brand,
            Link = Theme.Accent,
            Box = Theme.Surface,
            StopDisc = Theme.Label,
        };

        public static readonly ChatInk OnGlass = new()
        {
            Text = Theme.OnGlass,
            Faint = Theme.OnGlass.WithAlpha(0.65f),
            Line = Theme.OnGlass.WithAlpha(0.1f),
            Tile = Theme.OnGlass.WithAlpha(0.05f),
            Bubble = Theme.Accent,
            Link = Theme.Hologram,
            Box = DarkGlass,
            StopDisc = Theme.OnGlass.WithAlpha(0.3f),
            IsGlass = true,
        };

        /// <summary>Darker than the HUD's glass, as there is more to read on it.</summary>
        static Color DarkGlass => new(0.08f, 0.08f, 0.1f, 0.82f);
    }
}
