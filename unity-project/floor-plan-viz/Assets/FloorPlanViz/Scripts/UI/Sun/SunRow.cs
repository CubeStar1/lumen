using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One room in the list of when each gets the sun.</summary>
    public sealed class SunRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image badge;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] SpanBar bar;
        [SerializeField] GameObject separator;

        public void Bind(RoomSun room, SunReport report, PlaceLook look, string detail, bool last, Action onTap)
        {
            badge.color = look.Colour;
            iconText.text = look.Icon;
            nameText.text = look.Name;
            detailText.text = detail;
            bar.gameObject.SetActive(room.Spans.Count > 0);
            bar.Show(room, report);
            separator.SetActive(!last);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTap());
        }

        public void MoveTo(float minute) => bar.MoveTo(minute);
    }
}
