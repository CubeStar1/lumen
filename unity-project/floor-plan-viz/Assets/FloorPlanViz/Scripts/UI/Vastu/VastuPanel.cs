using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What Vastu says about the whole home, in place of the plan's details.</summary>
    public sealed class VastuPanel : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button directionButton;
        [SerializeField] TMP_Text directionText;
        [SerializeField] VerdictRing ring;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text headlineText;
        [SerializeField] TMP_Text tallyText;
        [SerializeField] FindingRow rowTemplate;
        [SerializeField] MomentumScroll scroll;

        RowPool<FindingRow> rows;

        public event Action CloseRequested;
        public event Action DirectionRequested;
        public event Action<VastuFinding> Picked;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());
        }

        /// <param name="look">The icon and name to list a place under.</param>
        public void Show(VastuReport report, Func<VastuFinding, (string icon, string name)> look)
        {
            directionText.text = VastuStyle.Direction(report);
            ring.Show(report);
            scoreText.text = $"{report.Count(VastuRating.Good)}/{report.Findings.Count}";
            headlineText.text = VastuStyle.Headline(report);
            tallyText.text = VastuStyle.Tally(report);
            rows ??= new RowPool<FindingRow>(rowTemplate);
            rows.Show(report.Findings, (row, finding, i) =>
            {
                var (icon, name) = look(finding);
                row.Bind(finding, icon, name, i == report.Findings.Count - 1, () => Picked?.Invoke(finding));
            });
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }
    }
}
