using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A plan's page: its 3D model, floor plan or original drawing, beside a panel of details. Picking a room, in the picture or in the list,
    /// brings it forward in both.
    /// </summary>
    public sealed class PlanDetailScreen : AppScreen
    {
        /// <summary>The place of "All" in a building's level picker, as the level that is shown.</summary>
        const int AllLevels = -1;

        const float OutlineFade = 2.6f;

        static readonly string[] Views = { "3D", "Plan" };
        static readonly string[] ViewsWithOriginal = { "3D", "Plan", "Original" };

        [SerializeField] DetailLayout layout;
        [SerializeField] Button backButton;
        [SerializeField] Button moreButton;
        [SerializeField] SegmentedControl levelPicker;
        [SerializeField] SegmentedControl viewPicker;
        [SerializeField] PlanPreview preview;
        [SerializeField] ModelToolbar toolbar;
        [SerializeField] RoundedPicture cover;
        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] CanvasGroup outlineGroup;
        [SerializeField] UploadedPicture original;
        [SerializeField] OverviewPanel overview;
        [SerializeField] RoomPanel roomPanel;
        [SerializeField] CanvasGroup panelGroup;
        [SerializeField] Button viewButton;
        [SerializeField] Button editButton;

        enum View
        {
            Model,
            Plan,
            Original,
        }

        List<LevelGeometry> levels = new();
        PlanDocument shown;
        int shownLevel;
        (int level, RoomData room)? picked;

        public event Action BackRequested;
        public event Action<RectTransform> MoreRequested;
        public event Action ViewRequested;
        public event Action EditRequested;

        /// <summary>Asks for furniture in the empty rooms of the level with this index, or of every level.</summary>
        public event Action<int?> FurnishRequested;

        public event Action<RectTransform> FurnitureMenuRequested;

        /// <summary>The original drawing has been tapped, to be seen larger.</summary>
        public event Action<Texture> PictureOpened;

        /// <summary>Downloads the drawing a plan, or one level of it, was read from.</summary>
        public Func<string, int?, CancellationToken, Awaitable<Texture2D>> LoadPicture { private get; set; }

        View Selected => (View)viewPicker.Selected;

        bool IsBuilding => levels.Count > 1;

        /// <summary>The level on show, or the lowest while all of them are.</summary>
        int NearestLevel => Mathf.Max(shownLevel, 0);

        /// <summary>The index of the level a change should apply to, as the backend numbers it.</summary>
        public int EditedLevel => levels[picked?.level ?? NearestLevel].Index;

        /// <summary>Where the plan's picture sits on the page.</summary>
        public RectTransform PictureArea => (RectTransform)preview.transform;

        public bool ShowsModel => Selected == View.Model && preview.IsReady;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            moreButton.onClick.AddListener(() => MoreRequested?.Invoke((RectTransform)moreButton.transform));
            viewButton.onClick.AddListener(() => ViewRequested?.Invoke());
            editButton.onClick.AddListener(() => EditRequested?.Invoke());
            levelPicker.Changed += segment => ShowLevel(segment == 0 ? AllLevels : levels.Count - segment);
            viewPicker.Changed += _ => ShowView();
            original.Opened += picture => PictureOpened?.Invoke(picture);
            toolbar.Changed += DressModel;
            toolbar.ResetRequested += ShowWhole;
            preview.Built += OnBuilt;
            preview.Tapped += Pick;
            preview.DoubleTapped += ShowWhole;
            outline.Tapped += room => Pick(room == null ? null : (NearestLevel, room));
            overview.RoomPicked += (level, room) => Pick((level, room));
            overview.FurnishRequested += () => FurnishRequested?.Invoke(shownLevel == AllLevels ? null : levels[shownLevel].Index);
            overview.FurnitureMenuRequested += button => FurnitureMenuRequested?.Invoke(button);
            roomPanel.BackRequested += () => Pick(null);
            roomPanel.StepRequested += Step;
        }

        void OnDisable() => original.Release();

        /// <summary>Shows a plan. A picture of its model, if there is one, stands in until the model itself is ready.</summary>
        public void Show(PlanDocument document, Texture picture = null)
        {
            if (picture != null)
                viewPicker.Select((int)View.Model);
            cover.Picture = picture;
            toolbar.Restore();
            layout.LowerSheet();
            SetWorking(false);
            Forget();
            Load(document, document.Plan.Geometry.Levels.Count > 1 ? AllLevels : 0);
            overview.JumpToTop();
        }

        /// <summary>Shows a changed plan without losing the user's place.</summary>
        public void Refresh(PlanDocument document)
        {
            cover.Picture = null;
            var before = picked;
            Forget();
            Load(document, shownLevel);
            if (before is not { } last || last.level >= levels.Count)
                return;
            var same = levels[last.level].Rooms.FirstOrDefault(r => r.Id == last.room.Id);
            if (same != null)
                Pick((last.level, same));
        }

        void Load(PlanDocument document, int level)
        {
            shown = document;
            var geometry = document.Plan.Geometry;
            levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();
            level = Mathf.Clamp(level, IsBuilding ? AllLevels : 0, levels.Count - 1);
            moreButton.gameObject.SetActive(document.IsSaved);
            levelPicker.gameObject.SetActive(IsBuilding);
            levelPicker.SetSegments(levels.Select(l => Format.LevelLabel(l.Name)).Append("All").Reverse().ToList(), level == AllLevels ? 0 : levels.Count - level);
            viewPicker.SetSegments(document.HasImage ? ViewsWithOriginal : Views, viewPicker.Selected);
            preview.Show(geometry, makesEntrance: cover.Picture == null);
            ShowLevel(level);
            ShowView();
        }

        public void SetName(string name) => overview.SetName(name);

        /// <summary>Holds the panel while a change to the plan is worked out.</summary>
        public void SetWorking(bool working)
        {
            panelGroup.interactable = !working;
            panelGroup.alpha = working ? 0.5f : 1f;
        }

        void ShowView()
        {
            var isModel = Selected == View.Model;
            preview.SetShown(isModel);
            toolbar.gameObject.SetActive(isModel);
            cover.gameObject.SetActive(isModel);
            original.gameObject.SetActive(Selected == View.Original);
            if (Selected != View.Plan)
                return;
            outline.Draw();
            if (shownLevel == AllLevels)
                levelPicker.Select(levels.Count - (picked?.level ?? 0), notify: true);
        }

        /// <summary>Without a picture of the model, the floor plan stands in until the model is ready, then clears for it.</summary>
        protected override void Update()
        {
            base.Update();
            var isCovered = Selected == View.Original || (Selected == View.Model && (preview.IsReady || cover.Picture != null));
            outlineGroup.alpha = Mathf.MoveTowards(outlineGroup.alpha, isCovered ? 0f : 1f, Time.unscaledDeltaTime * OutlineFade);
            outlineGroup.blocksRaycasts = !isCovered;
        }

        void ShowLevel(int level)
        {
            shownLevel = level;
            if (picked is { } last && level != AllLevels && last.level != level)
                Pick(null);
            var first = NearestLevel;
            outline.SetGeometry(levels[first], shown.Plan.Geometry.Bounds);
            overview.Show(shown, ShownLevels(), IsBuilding);
            if (shown.HasImage)
                PointToOriginal(shown.Id, shown.HasLevelImages ? levels[first].Index : null);
            DressModel();
        }

        List<(int index, LevelGeometry level)> ShownLevels() =>
            levels.Select((level, index) => (index, level)).Where(l => shownLevel == AllLevels || l.index == shownLevel).ToList();

        void PointToOriginal(string id, int? level) =>
            original.SetSource($"{id}/{level}", cancellation => LoadPicture(id, level, cancellation));

        void OnBuilt()
        {
            DressModel();
            if (picked is { } room)
                preview.Bring(room.level, room.room);
        }

        /// <summary>Lifts off the floors above the one on show, or above the room that is picked out.</summary>
        void DressModel()
        {
            if (!preview.IsReady)
                return;
            toolbar.Apply(preview.Model, picked != null);
            preview.Model.VisibleUpTo = picked?.level ?? (shownLevel == AllLevels ? levels.Count - 1 : shownLevel);
        }

        void ShowWhole()
        {
            Pick(null);
            if (preview.IsReady)
                preview.ShowWhole();
        }

        void Forget()
        {
            picked = null;
            roomPanel.Cut(false);
            outline.Highlighted = null;
        }

        void Pick((int level, RoomData room)? choice)
        {
            if (choice == null && picked == null)
                return;
            picked = choice;
            outline.Highlighted = choice?.room;
            DressModel();
            if (preview.IsReady)
                preview.Bring(choice?.level ?? 0, choice?.room);
            if (choice is { } room)
            {
                roomPanel.Show(room.room, levels[room.level], IsBuilding);
                layout.LowerSheet();
            }
            else
                roomPanel.SetVisible(false);
        }

        /// <summary>Goes along the list of rooms, round from the last to the first.</summary>
        void Step(int by)
        {
            if (picked is not { } current)
                return;
            var rooms = ShownLevels().SelectMany(l => l.level.Rooms.Select(room => (level: l.index, room))).OrderByDescending(r => r.room.Area).ToList();
            var index = rooms.FindIndex(r => ReferenceEquals(r.room, current.room));
            Pick(rooms[(index + by + rooms.Count) % rooms.Count]);
        }
    }
}
