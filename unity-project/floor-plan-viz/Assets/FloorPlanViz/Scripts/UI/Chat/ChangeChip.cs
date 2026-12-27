using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One thing that was added, taken away or changed, told apart by colour, with an icon of what it is.</summary>
    public sealed class ChangeChip : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text labelText;
        [SerializeField] bool onGlass;

        public void Bind(PlanChange change)
        {
            var colour = ChangeStyle.Colour(change.Kind);
            iconText.text = ChangeStyle.Icon(change);
            labelText.text = change.Label;
            labelText.color = iconText.color = onGlass ? Color.Lerp(colour, Color.white, 0.6f) : Color.Lerp(colour, Color.black, 0.35f);
            background.color = colour.WithAlpha(onGlass ? 0.28f : 0.13f);
        }
    }
}
