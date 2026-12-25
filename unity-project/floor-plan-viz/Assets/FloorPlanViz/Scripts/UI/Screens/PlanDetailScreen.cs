using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A plan's 3D model, 2D drawing and original upload, key figures, room list and the model's notes, with the way into AR. A building shows one level at a time.</summary>
    public sealed class PlanDetailScreen : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] Button moreButton;
        [SerializeField] TMP_Text navTitle;
        [SerializeField] TMP_Text titleText;
        [SerializeField] SegmentedControl levelPicker;
        [SerializeField] SegmentedControl viewPicker;
        [SerializeField] PlanPreview preview;
        [SerializeField] RoundedPicture cover;
        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] CanvasGroup outlineGroup;
        [SerializeField] UploadedPicture original;
        [SerializeField] CountUp roomsValue;
        [SerializeField] CountUp areaValue;
        [SerializeField] TMP_Text sizeValue;
        [SerializeField] TMP_Text furnitureText;
        [SerializeField] Button furnishButton;
        [SerializeField] Button clearFurnitureButton;
        [SerializeField] RectTransform roomGroup;
        [SerializeField] RoomRow roomTemplate;
        [SerializeField] GameObject notesSection;
        [SerializeField] TMP_Text notesText;
        [SerializeField] Button viewButton;
        [SerializeField] MomentumScroll scroll;

        public event Action BackRequested;
        public event Action<RectTransform> MoreRequested;
        public event Action ViewRequested;

        /// <summary>Asks for furniture in the empty rooms of the level with this index.</summary>
        public event Action<int> FurnishRequested;

        public event Action ClearFurnitureRequested;

        /// <summary>The original drawing has been tapped, to be seen larger.</summary>
        public event Action<Texture> PictureOpened;

        /// <summary>Downloads the drawing a plan, or one level of it, was read from.</summary>
        public Func<string, int?, CancellationToken, Awaitable<Texture2D>> LoadPicture { private get; set; }

        enum View
        {
            Model,
            Plan,
            Original,
        }

        const float OutlineFade = 2.6f;

        static readonly string[] Views = { "3D model", "Floor plan" };
        static readonly string[] ViewsWithOriginal = { "3D model", "Floor plan", "Original" };

        readonly List<RoomRow> rows = new();
        List<LevelGeometry> levels = new();
        IReadOnlyList<string> warnings = Array.Empty<string>();
        PlanDocument shown;
        PlanBounds bounds;
        int shownLevel;
        bool canFurnish;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            moreButton.onClick.AddListener(() => MoreRequested?.Invoke((RectTransform)moreButton.transform));
            viewButton.onClick.AddListener(() => ViewRequested?.Invoke());
            furnishButton.onClick.AddListener(() => FurnishRequested?.Invoke(levels[shownLevel].Index));
            clearFurnitureButton.onClick.AddListener(() => ClearFurnitureRequested?.Invoke());
            roomTemplate.gameObject.SetActive(false);
            levelPicker.Changed += ShowLevel;
            viewPicker.Changed += _ => ShowView();
            original.Opened += picture => PictureOpened?.Invoke(picture);
        }

        void OnDisable() => original.Release();

        View Selected => (View)viewPicker.Selected;

        /// <summary>Where the plan's picture sits on the page.</summary>
        public RectTransform PictureArea => (RectTransform)preview.transform;

        public bool ShowsModel => Selected == View.Model && preview.IsReady;

        /// <summary>Shows a plan. A picture of its model, if there is one, stands in until the model itself is ready.</summary>
        public void Show(PlanDocument document, Texture picture = null)
        {
            if (picture != null)
                viewPicker.Select((int)View.Model);
            cover.Picture = picture;
            Refresh(document, level: 0);
            scroll.JumpToTop();
        }

        /// <summary>Shows a changed plan without losing the user's place.</summary>
        public void Refresh(PlanDocument document)
        {
            cover.Picture = null;
            Refresh(document, shownLevel);
        }

        void Refresh(PlanDocument document, int level)
        {
            shown = document;
            var geometry = document.Plan.Geometry;
            var size = geometry.Bounds.Size;
            levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();
            bounds = geometry.Bounds;
            warnings = document.Plan.Warnings;
            canFurnish = document.IsSaved;
            level = Mathf.Clamp(level, 0, levels.Count - 1);

            SetName(document.Name);
            moreButton.gameObject.SetActive(document.IsSaved);
            levelPicker.gameObject.SetActive(levels.Count > 1);
            levelPicker.SetSegments(levels.Select(l => Format.LevelLabel(l.Name)).ToList(), level);
            viewPicker.SetSegments(document.HasImage ? ViewsWithOriginal : Views, viewPicker.Selected);
            sizeValue.text = Format.Size(size.x, size.y);
            ShowLevel(level);
            ShowNotes(document);
            preview.Show(geometry, makesEntrance: cover.Picture == null);
            ShowView();
        }

        /// <summary>The model draws every level, so its picker only matters to the floor plan.</summary>
        void ShowView()
        {
            preview.SetShown(Selected == View.Model);
            cover.gameObject.SetActive(Selected == View.Model);
            original.gameObject.SetActive(Selected == View.Original);
            if (Selected == View.Plan)
                outline.Draw();
        }

        /// <summary>Without a picture of the model, the floor plan stands in until the model is ready, then clears for it.</summary>
        protected override void Update()
        {
            base.Update();
            var isCovered = Selected == View.Original || (Selected == View.Model && (preview.IsReady || cover.Picture != null));
            outlineGroup.alpha = Mathf.MoveTowards(outlineGroup.alpha, isCovered ? 0f : 1f, Time.unscaledDeltaTime * OutlineFade);
        }

        public void SetName(string name) => navTitle.text = titleText.text = name;

        void ShowLevel(int index)
        {
            shownLevel = index;
            var level = levels[index];
            var indoor = level.Rooms.Where(r => !r.Outdoor).ToList();
            outline.SetGeometry(level, bounds);
            roomsValue.Show(indoor.Count, value => Mathf.RoundToInt(value).ToString());
            areaValue.Show(indoor.Sum(r => r.Area), Format.Area);
            var furniture = new FurnitureSummary(new[] { level }, warnings);
            furnitureText.text = furniture.Status;
            furnishButton.gameObject.SetActive(canFurnish && furniture.EmptyRooms > 0);
            clearFurnitureButton.gameObject.SetActive(canFurnish && levels.SelectMany(l => l.Fixtures).Any(f => f.Source == FixtureSource.Suggested));
            ShowRooms(level);
            if (shown.HasImage)
                PointToOriginal(shown.Id, shown.HasLevelImages ? level.Index : null);
        }

        void PointToOriginal(string id, int? level) =>
            original.SetSource($"{id}/{level}", cancellation => LoadPicture(id, level, cancellation));

        void ShowRooms(LevelGeometry level)
        {
            var rooms = level.Rooms.OrderByDescending(r => r.Area).ToList();
            while (rows.Count < rooms.Count)
                rows.Add(Instantiate(roomTemplate, roomGroup));
            for (var i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < rooms.Count);
                if (i < rooms.Count)
                    rows[i].Bind(rooms[i], i == rooms.Count - 1);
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
