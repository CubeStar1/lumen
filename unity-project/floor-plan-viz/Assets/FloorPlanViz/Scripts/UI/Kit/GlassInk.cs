using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Turns the words and icons on a sheet of glass white, or pale blue, as it goes smoky over a dark picture.</summary>
    public sealed class GlassInk : MonoBehaviour
    {
        [SerializeField] GlassPanel sheet;
        [SerializeField] TMP_Text[] words;
        [SerializeField] SegmentedControl[] switches;

        Color[] own;
        float shown;

        void Awake()
        {
            own = new Color[words.Length];
            for (var i = 0; i < words.Length; i++)
                own[i] = words[i].color;
        }

        void LateUpdate()
        {
            if (shown == sheet.Dusk)
                return;
            shown = sheet.Dusk;
            for (var i = 0; i < words.Length; i++)
                words[i].color = Over(own[i], shown);
            foreach (var control in switches)
                control.Dusk = shown;
        }

        /// <summary>An ink as it is on glass that has gone this smoky.</summary>
        public static Color Over(Color ink, float dusk) => Color.Lerp(ink, (ink == Theme.Accent ? Theme.PaleAccent : Color.white).WithAlpha(ink.a), dusk);
    }
}
