using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One room in the list of when each gets the sun. A dot on its icon says it has it now.</summary>
    public sealed class SunRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image badge;
        [SerializeField] TMP_Text iconText;
        [SerializeField] GameObject sunDot;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text shadeText;
        [SerializeField] SpanBar bar;
        [SerializeField] GameObject separator;

        RoomSun room;

        public void Bind(RoomSun shown, SunReport report, PlaceLook look, bool last, Action onTap)
        {
            room = shown;
            badge.color = look.Colour;
            iconText.text = look.Icon;
            nameText.text = look.Name;
            var isSunny = shown.Spans.Count > 0;
            bar.gameObject.SetActive(isSunny);
            shadeText.gameObject.SetActive(!isSunny);
            shadeText.text = SunStyle.When(shown, report);
            bar.Show(shown, report);
            separator.SetActive(!last);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTap());
        }

        public void MoveTo(float minute)
        {
            sunDot.SetActive(room.IsSunlit(minute));
            bar.MoveTo(minute);
        }
    }
}
