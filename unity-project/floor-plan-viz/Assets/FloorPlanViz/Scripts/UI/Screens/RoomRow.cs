using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One room in a plan's list. Tapping it picks the room out.</summary>
    public sealed class RoomRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image iconBackground;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text areaText;
        [SerializeField] GameObject separator;

        Action tapped;

        void Awake() => button.onClick.AddListener(() => tapped?.Invoke());

        public void Bind(PlaceLook look, float area, bool last, Action onTap)
        {
            iconBackground.color = look.Colour;
            iconText.text = look.Icon;
            nameText.text = look.Name;
            areaText.text = Format.Area(area);
            separator.SetActive(!last);
            tapped = onTap;
        }
    }
}
