using FloorPlanViz.UI;
using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>The colours a conversation is set in, on a page's panel.</summary>
    sealed class ChatInk
    {
        public Color Text { get; private set; }
        public Color Faint { get; private set; }
        public Color Line { get; private set; }
        public Color Tile { get; private set; }
        public Color Bubble { get; private set; }
        public Color Link { get; private set; }
        public Color StopDisc { get; private set; }

        public static readonly ChatInk OnPaper = new()
        {
            Text = Theme.Label,
            Faint = Theme.SecondaryLabel,
            Line = Theme.Separator,
            Tile = Theme.Card,
            Bubble = Theme.Accent,
            Link = Theme.Accent,
            StopDisc = Theme.Label,
        };
    }
}
