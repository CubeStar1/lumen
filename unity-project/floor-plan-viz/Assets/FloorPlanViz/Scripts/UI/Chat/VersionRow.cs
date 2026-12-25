using System;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A version of a plan: what was asked for, when, and which rooms it changed.</summary>
    public sealed class VersionRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text labelText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] GameObject check;
        [SerializeField] GameObject separator;

        public void Bind(PlanVersion version, bool isCurrent, bool isLast, Action onPicked)
        {
            labelText.text = version.Label;
            labelText.fontWeight = isCurrent ? FontWeight.SemiBold : FontWeight.Regular;
            detailText.text = string.Join(" · ", version.Changes.Select(c => c.Title).Prepend(Format.Relative(version.CreatedAt)));
            check.SetActive(isCurrent);
            separator.SetActive(!isLast);
            button.interactable = !isCurrent;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPicked());
        }
    }
}
