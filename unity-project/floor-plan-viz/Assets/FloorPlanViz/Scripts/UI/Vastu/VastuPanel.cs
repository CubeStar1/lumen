using System;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What Vastu says about the whole home: the score, then every place by its verdict.</summary>
    public sealed class VastuPanel : AppScreen
    {
        [SerializeField] VerdictRing ring;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text headlineText;
        [SerializeField] TMP_Text tallyText;
        [SerializeField] Button improveButton;
        [SerializeField] FindingGroup groupTemplate;
        [SerializeField] MomentumScroll scroll;

        RowPool<FindingGroup> groups;

        public event Action ImproveRequested;
        public event Action<VastuFinding> Picked;

        void Awake() => improveButton.onClick.AddListener(() => ImproveRequested?.Invoke());

        /// <param name="look">How to list a place.</param>
        public void Show(VastuReport report, Func<VastuFinding, PlaceLook> look)
        {
            ring.Show(report);
            scoreText.text = $"{report.Count(VastuRating.Good)}/{report.Findings.Count}";
            headlineText.text = VastuStyle.Headline(report);
            tallyText.text = VastuStyle.Tally(report);
            improveButton.gameObject.SetActive(report.Count(VastuRating.Poor) > 0);

            groups ??= new RowPool<FindingGroup>(groupTemplate);
            groups.Show(report.Findings.GroupBy(f => f.Rating).OrderBy(g => VastuStyle.Urgency(g.Key)).ToList(),
                (group, verdict, _) => group.Bind(VastuStyle.Title(verdict.Key), verdict.ToList(), look, finding => Picked?.Invoke(finding)));
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }
    }
}
