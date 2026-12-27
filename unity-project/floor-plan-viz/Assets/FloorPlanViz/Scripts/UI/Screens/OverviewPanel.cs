using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What there is to a plan: its latest photos, its rooms, its furniture and notes.</summary>
    public sealed class OverviewPanel : MonoBehaviour
    {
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

        public void JumpToTop() => scroll.JumpToTop();

        /// <param name="shown">The levels to describe, with their place in the building.</param>
        public void Show(PlanDocument document, IReadOnlyList<(int index, LevelGeometry level)> shown, bool isBuilding)
        {
            var rooms = shown.SelectMany(s => s.level.Rooms.Select(room => (s.index, s.level, room))).OrderByDescending(r => r.room.Area).ToList();
            roomCount.text = rooms.Count.ToString();
            rows ??= new RowPool<RoomRow>(roomTemplate);
            rows.Show(rooms, (row, item, i) => row.Bind(PlaceLook.Of(item.room, isBuilding ? item.level.Name : null), item.room.Area, i == rooms.Count - 1,
                () => RoomPicked?.Invoke(item.index, item.room)));

            var furniture = new FurnitureSummary(shown.Select(s => s.level).ToList(), document.Plan.Warnings);
            furnitureText.text = furniture.Status;
            furnishButton.gameObject.SetActive(document.IsSaved && furniture.EmptyRooms > 0);
            furnitureMenuButton.gameObject.SetActive(document.IsSaved && document.Furniture.Suggested > 0);
            notes.Show(document.Plan);
        }
    }
}
