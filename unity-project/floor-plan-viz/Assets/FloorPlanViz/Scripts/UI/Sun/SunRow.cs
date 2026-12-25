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
        static readonly Color IdleInk = new(0f, 0f, 0f, 0.6f);

        [SerializeField] Button button;
        [SerializeField] Image iconBackground;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] GameObject nowText;
        [SerializeField] SpanBar bar;

        RoomSun room;

        public void Bind(RoomSun shown, SunReport report, string icon, string name, Action onTap)
        {
            room = shown;
            iconText.text = icon;
            nameText.text = name;
            detailText.text = SunStyle.When(shown, report);
            bar.Show(shown, report);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTap());
        }

        public void MoveTo(float minute)
        {
            var isLit = room.IsSunlit(minute);
            nowText.SetActive(isLit);
            iconBackground.color = isLit ? SunStyle.Tint : Theme.Fill;
            iconText.color = isLit ? SunStyle.Ink : IdleInk;
            bar.MoveTo(minute);
        }
    }
}
