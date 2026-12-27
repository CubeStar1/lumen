using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One place in the list of what Vastu says about a home. Tapping it tells why.</summary>
    public sealed class FindingRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image badge;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text zoneText;
        [SerializeField] TMP_Text markText;
        [SerializeField] GameObject separator;

        public void Bind(VastuFinding finding, PlaceLook look, bool last, Action onTap)
        {
            badge.color = look.Colour;
            iconText.text = look.Icon;
            nameText.text = look.Name;
            zoneText.text = VastuStyle.Capital(finding.ZoneName);
            markText.text = VastuStyle.Icon(finding.Rating);
            markText.color = VastuStyle.Colour(finding.Rating);
            separator.SetActive(!last);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onTap());
        }
    }
}
