using System;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Everything about the one room that is picked out: its sun, its place by Vastu, its photos and its furniture.</summary>
    public sealed class RoomPanel : AppScreen
    {
        [Tooltip("The way into the room, in AR.")]
        [SerializeField] Button walkButton;
        [SerializeField] FactRow sunRow;
        [SerializeField] FactRow vastuRow;
        [SerializeField] GameObject furnitureCard;
        [SerializeField] FurnitureRow furnitureTemplate;
        [SerializeField] TMP_Text suggestedText;
        [SerializeField] TMP_Text emptyText;
        [SerializeField] MomentumScroll scroll;

        RowPool<FurnitureRow> rows;

        /// <summary>One of the page's other tabs is wanted, for the same room.</summary>
        public event Action<PlanTab> TabRequested;

        /// <summary>Whether the room can be walked into from here.</summary>
        public bool IsInAr
        {
            set => walkButton.gameObject.SetActive(value);
        }

        void Awake()
        {
            walkButton.onClick.AddListener(() => TabRequested?.Invoke(PlanTab.Renders));
            sunRow.Tapped += () => TabRequested?.Invoke(PlanTab.Sunlight);
            vastuRow.Tapped += () => TabRequested?.Invoke(PlanTab.Vastu);
        }

        public void Show(RoomFacts facts)
        {
            var pieces = facts.Furniture.GroupBy(f => (f.Type, f.Source)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Type).ToList();
            rows ??= new RowPool<FurnitureRow>(furnitureTemplate);
            rows.Show(pieces, (row, piece, i) =>
                row.Bind(FixtureStyle.Name(piece.Key.Type), piece.Count(), piece.Key.Source == FixtureSource.Suggested, i == pieces.Count - 1));
            suggestedText.text = pieces.Any(p => p.Key.Source == FixtureSource.Suggested) ? "Suggested by Lumen" : "";
            furnitureCard.SetActive(pieces.Count > 0);
            emptyText.gameObject.SetActive(pieces.Count == 0);

            if (!IsVisible)
                SetVisible(true);
            scroll.JumpToTop();
        }

        /// <summary>Says in short what is known of the room's sun and its place by Vastu; either may not be known yet.</summary>
        public void ShowFacts(SunReport sun, RoomSun sunny, VastuFinding finding)
        {
            sunRow.Bind(sunny == null ? null : SunStyle.Short(sunny, sun));
            if (finding == null)
                vastuRow.Bind(null);
            else
                vastuRow.Bind(VastuStyle.Capital(finding.ZoneName), VastuStyle.Icon(finding.Rating), VastuStyle.Colour(finding.Rating));
        }
    }
}
