using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A plan's 2D drawing, key figures, room list and the model's notes, with the way into AR. A building shows one level at a time.</summary>
    public sealed class PlanDetailScreen : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] Button moreButton;
        [SerializeField] TMP_Text navTitle;
        [SerializeField] TMP_Text titleText;
        [SerializeField] SegmentedControl levelPicker;
        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] TMP_Text roomsValue;
        [SerializeField] TMP_Text areaValue;
        [SerializeField] TMP_Text sizeValue;
        [SerializeField] Button furnishButton;
        [SerializeField] Button clearFurnitureButton;
        [SerializeField] RectTransform roomGroup;
        [SerializeField] RoomRow roomTemplate;
        [SerializeField] GameObject notesSection;
        [SerializeField] TMP_Text notesText;
        [SerializeField] Button viewButton;
        [SerializeField] ScrollRect scroll;

        public event Action BackRequested;
        public event Action MoreRequested;
        public event Action ViewRequested;

        /// <summary>Asks for furniture in the empty rooms of the level with this index.</summary>
        public event Action<int> FurnishRequested;

        public event Action ClearFurnitureRequested;

        List<LevelGeometry> levels = new();
        PlanBounds bounds;
        int shownLevel;
        bool canFurnish;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            moreButton.onClick.AddListener(() => MoreRequested?.Invoke());
            viewButton.onClick.AddListener(() => ViewRequested?.Invoke());
            furnishButton.onClick.AddListener(() => FurnishRequested?.Invoke(levels[shownLevel].Index));
            clearFurnitureButton.onClick.AddListener(() => ClearFurnitureRequested?.Invoke());
            roomTemplate.gameObject.SetActive(false);
            levelPicker.Changed += ShowLevel;
        }

        public void Show(PlanDocument document)
        {
            Refresh(document, level: 0);
            scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>Shows a changed plan without losing the user's place.</summary>
        public void Refresh(PlanDocument document) => Refresh(document, shownLevel);

        void Refresh(PlanDocument document, int level)
        {
            var geometry = document.Plan.Geometry;
            var size = geometry.Bounds.Size;
            levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();
            bounds = geometry.Bounds;
            canFurnish = document.IsSaved;
            level = Mathf.Clamp(level, 0, levels.Count - 1);

            SetName(document.Name);
            moreButton.gameObject.SetActive(document.IsSaved);
            levelPicker.gameObject.SetActive(levels.Count > 1);
            levelPicker.SetSegments(levels.Select(l => Format.LevelLabel(l.Name)).ToList(), level);
            sizeValue.text = Format.Size(size.x, size.y);
            ShowLevel(level);
            ShowNotes(document);
        }

        public void SetName(string name) => navTitle.text = titleText.text = name;

        void ShowLevel(int index)
        {
            shownLevel = index;
            var level = levels[index];
            var indoor = level.Rooms.Where(r => !r.Outdoor).ToList();
            outline.SetGeometry(level, bounds);
            roomsValue.text = indoor.Count.ToString();
            areaValue.text = Format.Area(indoor.Sum(r => r.Area));
            furnishButton.gameObject.SetActive(canFurnish && level.Rooms.Any(r => r.Furnishable));
            clearFurnitureButton.gameObject.SetActive(canFurnish && levels.SelectMany(l => l.Fixtures).Any(f => f.Source == FixtureSource.Suggested));
            ShowRooms(level);
        }

        void ShowRooms(LevelGeometry level)
        {
            foreach (Transform child in roomGroup)
            {
                if (child != roomTemplate.transform)
                    Destroy(child.gameObject);
            }

            var rooms = level.Rooms.OrderByDescending(r => r.Area).ToList();
            for (var i = 0; i < rooms.Count; i++)
            {
                var row = Instantiate(roomTemplate, roomGroup);
                row.gameObject.SetActive(true);
                row.Bind(rooms[i], i == rooms.Count - 1);
            }
        }

        void ShowNotes(PlanDocument document)
        {
            var warnings = document.Plan.Warnings.Select(w => $"<color=#FF9500><b>Check:</b></color> {w}");
            var lines = PlanJson.Notes(document.Plan).Concat(warnings).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
            notesSection.SetActive(lines.Count > 0);
            notesText.text = string.Join("\n\n", lines);
        }
    }
}
