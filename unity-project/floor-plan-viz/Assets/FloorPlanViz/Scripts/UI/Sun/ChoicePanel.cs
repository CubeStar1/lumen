using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A list to pick one thing from, over the panel it belongs to.</summary>
    public sealed class ChoicePanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] ChoiceRow rowTemplate;
        [SerializeField] MomentumScroll scroll;

        RowPool<ChoiceRow> rows;

        void Awake() => backButton.onClick.AddListener(() => SetVisible(false));

        /// <param name="current">The place of the present choice, or -1.</param>
        public void Show(string title, string hint, IReadOnlyList<string> choices, int current, Action<int> onPicked)
        {
            (titleText.text, hintText.text) = (title, hint);
            rows ??= new RowPool<ChoiceRow>(rowTemplate);
            rows.Show(choices, (row, choice, i) => row.Bind(choice, i == current, i == choices.Count - 1, () =>
            {
                SetVisible(false);
                onPicked(i);
            }));
            SetVisible(true);
            scroll.JumpToTop();
        }
    }
}
