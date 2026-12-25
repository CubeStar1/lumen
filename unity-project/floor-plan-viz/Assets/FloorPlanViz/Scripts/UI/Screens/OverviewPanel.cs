using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The panel beside a plan: its key figures, how the floor divides between rooms, the rooms themselves, furniture and notes.</summary>
    public sealed class OverviewPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text summaryText;
        [SerializeField] AreaBar areaBar;
        [SerializeField] TMP_Text roomCount;
        [SerializeField] RoomRow roomTemplate;
        [SerializeField] TMP_Text furnitureText;
        [SerializeField] Button furnishButton;
        [SerializeField] Button furnitureMenuButton;
        [SerializeField] NotesCard notes;
        [SerializeField] MomentumScroll scroll;

        RowPool<RoomRow> rows;

        public event Action<int, RoomData> RoomPicked;
        public event Action FurnishRequested;
        public event Action<RectTransform> FurnitureMenuRequested;

        void Awake()
        {
            furnishButton.onClick.AddListener(() => FurnishRequested?.Invoke());
            furnitureMenuButton.onClick.AddListener(() => FurnitureMenuRequested?.Invoke((RectTransform)furnitureMenuButton.transform));
        }

        public void SetName(string name) => titleText.text = name;

        public void JumpToTop() => scroll.JumpToTop();

        /// <param name="shown">The levels to describe, with their place in the building.</param>
        public void Show(PlanDocument document, IReadOnlyList<(int index, LevelGeometry level)> shown, bool isBuilding)
        {
            SetName(document.Name);
            var rooms = shown.SelectMany(s => s.level.Rooms.Select(room => (s.index, s.level, room))).OrderByDescending(r => r.room.Area).ToList();
            var indoor = rooms.Where(r => !r.room.Outdoor).Select(r => r.room).ToList();
            var size = document.Plan.Geometry.Bounds.Size;
            summaryText.text = $"{Format.Area(indoor.Sum(r => r.Area))}  ·  {Format.Size(size.x, size.y)}";
            areaBar.Show(rooms.Select(r => r.room).ToList());
            roomCount.text = rooms.Count.ToString();

            var namesLevel = isBuilding && shown.Count > 1;
            rows ??= new RowPool<RoomRow>(roomTemplate);
            rows.Show(rooms, (row, item, i) =>
            {
                var measured = RoomFacts.Measure(RoomFacts.Outline(item.room));
                var size = Format.Size(measured.x, measured.y);
                row.Bind(item.room, namesLevel ? $"{size} · {item.level.Name}" : size, i == rooms.Count - 1, () => RoomPicked?.Invoke(item.index, item.room));
            });

            var levels = shown.Select(s => s.level).ToList();
            var furniture = new FurnitureSummary(levels, document.Plan.Warnings);
            furnitureText.text = furniture.Status;
            furnishButton.gameObject.SetActive(document.IsSaved && furniture.EmptyRooms > 0);
            furnitureMenuButton.gameObject.SetActive(document.IsSaved && document.Furniture.Suggested > 0);
            notes.Show(document.Plan);
        }
    }
}
