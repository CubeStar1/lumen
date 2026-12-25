using System;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Everything about the one room that is picked out. It slides over the plan's own details.</summary>
    public sealed class RoomPanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] Button previousButton;
        [SerializeField] Button nextButton;
        [SerializeField] Image iconBackground;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text typeText;
        [SerializeField] TMP_Text areaValue;
        [SerializeField] TMP_Text sizeValue;
        [SerializeField] TMP_Text windowsValue;
        [SerializeField] TMP_Text doorsValue;
        [SerializeField] TMP_Text shareText;
        [SerializeField] GameObject furnitureCard;
        [SerializeField] FurnitureRow furnitureTemplate;
        [SerializeField] TMP_Text suggestedText;
        [SerializeField] TMP_Text emptyText;
        [SerializeField] MomentumScroll scroll;

        RowPool<FurnitureRow> rows;

        public event Action BackRequested;

        /// <summary>Asks for the next room in the list, or the one before.</summary>
        public event Action<int> StepRequested;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            previousButton.onClick.AddListener(() => StepRequested?.Invoke(-1));
            nextButton.onClick.AddListener(() => StepRequested?.Invoke(1));
        }

        public void Show(RoomData room, LevelGeometry level, bool isBuilding)
        {
            var facts = RoomFacts.Of(room, level);
            iconBackground.color = RoomStyle.Colour(room.Type);
            iconText.text = RoomStyle.Icon(room.Type);
            nameText.text = RoomLabel.TitleCase(room.Name);
            var type = RoomStyle.Name(room.Type);
            var details = new[] { type.Equals(room.Name.Trim(), StringComparison.OrdinalIgnoreCase) ? null : type, isBuilding ? level.Name : null };
            typeText.text = string.Join(" · ", details.Where(d => d != null));
            typeText.gameObject.SetActive(typeText.text.Length > 0);
            areaValue.text = Format.Area(room.Area);
            sizeValue.text = Format.Size(facts.Size.x, facts.Size.y);
            windowsValue.text = facts.Windows.ToString();
            doorsValue.text = facts.Doors.ToString();
            shareText.text = $"{room.Area / Mathf.Max(level.Rooms.Sum(r => r.Area), 0.01f):P0} of {(isBuilding ? "this floor" : "the plan")}";

            var pieces = facts.Furniture.GroupBy(f => (f.Type, f.Source)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Type).ToList();
            rows ??= new RowPool<FurnitureRow>(furnitureTemplate);
            rows.Show(pieces, (row, piece, i) =>
                row.Bind(FixtureStyle.Name(piece.Key.Type), piece.Count(), piece.Key.Source == FixtureSource.Suggested, i == pieces.Count - 1));
            suggestedText.text = pieces.Any(p => p.Key.Source == FixtureSource.Suggested) ? "Suggested by AI" : "";
            furnitureCard.SetActive(pieces.Count > 0);
            emptyText.gameObject.SetActive(pieces.Count == 0);
            if (!IsVisible)
                SetVisible(true);
            scroll.JumpToTop();
        }
    }
}
