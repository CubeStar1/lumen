using System.Linq;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>The colours of a compass's letters: their own, or pale ones on the dark sky, with north, the first, in red either way.</summary>
    sealed class CompassInk
    {
        static readonly Color Pale = new(1f, 1f, 1f, 0.92f);
        static readonly Color PaleNorth = new(1f, 0.48f, 0.44f);

        readonly TextMeshPro[] letters;
        readonly Color[] own;

        public CompassInk(TextMeshPro[] letters) => (this.letters, own) = (letters, letters.Select(l => l.color).ToArray());

        public void Paint()
        {
            for (var i = 0; i < letters.Length; i++)
                letters[i].color = !Appearance.IsDark ? own[i] : i == 0 ? PaleNorth : Pale;
        }
    }
}
