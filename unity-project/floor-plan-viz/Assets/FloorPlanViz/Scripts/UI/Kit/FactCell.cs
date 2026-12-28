using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One of the facts in a <see cref="FactStrip"/>. One that can be changed is blue, with arrows.</summary>
    public sealed class FactCell : MonoBehaviour
    {
        const string Unknown = "–";
        const int Inset = 13;

        [SerializeField] Button button;
        [SerializeField] HorizontalOrVerticalLayoutGroup layout;
        [SerializeField] GameObject divider;
        [SerializeField] TMP_Text captionText;
        [SerializeField] GameObject dotSpace;
        [SerializeField] Graphic dot;
        [SerializeField] TMP_Text valueText;
        [SerializeField] GameObject arrows;

        Action tapped;

        void Awake() => button.onClick.AddListener(() => tapped?.Invoke());

        public void Bind(Fact fact, bool isFirst)
        {
            tapped = fact.Tapped;
            var canChange = tapped != null;
            button.interactable = canChange;
            divider.SetActive(!isFirst);
            layout.padding.left = isFirst ? 0 : Inset;
            captionText.text = fact.Caption;
            valueText.text = fact.Value ?? Unknown;
            valueText.color = canChange ? Theme.Accent : fact.Value == null ? Theme.SecondaryLabel : Theme.Label;
            arrows.SetActive(canChange);
            dotSpace.SetActive(fact.Dot != null);
            dot.color = fact.Dot ?? Color.clear;
        }
    }
}
