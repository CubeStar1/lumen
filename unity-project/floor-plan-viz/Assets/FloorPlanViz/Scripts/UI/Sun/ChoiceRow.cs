using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public sealed class ChoiceRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text labelText;
        [SerializeField] GameObject check;
        [SerializeField] GameObject separator;

        public void Bind(string label, bool isCurrent, bool isLast, Action onPicked)
        {
            labelText.text = label;
            labelText.fontWeight = isCurrent ? FontWeight.SemiBold : FontWeight.Regular;
            check.SetActive(isCurrent);
            separator.SetActive(!isLast);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPicked());
        }
    }
}
