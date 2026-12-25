using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A direction, coloured by how well it suits a room.</summary>
    public sealed class PlaceChip : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] TMP_Text labelText;

        public void Bind(string place, VastuRating rating)
        {
            var colour = VastuStyle.Colour(rating);
            labelText.text = VastuStyle.Capital(place);
            labelText.color = Color.Lerp(colour, Color.black, 0.4f);
            background.color = colour.WithAlpha(0.14f);
        }
    }
}
