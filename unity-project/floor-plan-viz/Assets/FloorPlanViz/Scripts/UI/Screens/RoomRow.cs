using System;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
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
        [SerializeField] TMP_Text typeText;
        [SerializeField] TMP_Text areaText;
        [SerializeField] GameObject separator;

        Action tapped;

        void Awake() => button.onClick.AddListener(() => tapped?.Invoke());

        public void Bind(RoomData room, string detail, bool last, Action onTap)
        {
            iconBackground.color = RoomStyle.Colour(room.Type);
            iconText.text = RoomStyle.Icon(room.Type);
            nameText.text = RoomLabel.TitleCase(room.Name);
            typeText.text = detail;
            areaText.text = Format.Area(room.Area);
            separator.SetActive(!last);
            tapped = onTap;
        }
    }
}
