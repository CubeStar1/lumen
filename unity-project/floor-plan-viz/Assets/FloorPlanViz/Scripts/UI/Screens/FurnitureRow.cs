using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>One kind of furniture in a room, how many there are, and whether they were suggested rather than drawn.</summary>
    public sealed class FurnitureRow : MonoBehaviour
    {
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text countText;
        [SerializeField] GameObject suggestedMark;
        [SerializeField] GameObject separator;

        public void Bind(string name, int count, bool suggested, bool last)
        {
            nameText.text = name;
            countText.text = count > 1 ? $"× {count}" : "";
            suggestedMark.SetActive(suggested);
            separator.SetActive(!last);
        }
    }
}
