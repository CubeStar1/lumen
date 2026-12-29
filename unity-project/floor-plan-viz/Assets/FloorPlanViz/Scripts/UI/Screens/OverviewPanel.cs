using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What there is to a plan: a picture of it, its rooms, its furniture and notes.</summary>
    public sealed class OverviewPanel : MonoBehaviour
    {
        [SerializeField] CoverPicture cover;

        [Tooltip("The list, under the cover and what is written there.")]
        [SerializeField] RectTransform body;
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

        /// <param name="coverHeight">How tall the picture at the top is, or 0 for none.</param>
        public void Arrange(float coverHeight)
        {
            var rect = (RectTransform)cover.transform;
            cover.gameObject.SetActive(coverHeight > 0f);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, coverHeight);
            body.offsetMax = new Vector2(body.offsetMax.x, coverHeight > 0f ? -coverHeight - PlanHeader.UnderCover : -PlanHeader.Height);
        }

        /// <param name="focus">Which part of a picture that is too tall to keep: 0 for its foot, 1 for its top.</param>
        public void ShowCover(Texture picture, float focus) => cover.Show(picture, focus);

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
