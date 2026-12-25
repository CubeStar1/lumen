using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A plan's page: its 3D model, floor plan or original drawing, beside a panel of details. Picking a room, in the picture or in the list,
    /// brings it forward in both. The panel gives way to the conversation with the assistant, whose message box is always at hand.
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
        [SerializeField] Button viewButton;
        [SerializeField] ChatView chat;
        [SerializeField] ChatPanel chatPanel;
        [SerializeField] ChatsPanel chatsPanel;
        [SerializeField] VersionsPanel versionsPanel;
        [SerializeField] CompareBar compareBar;
        [SerializeField] GameObject ideasRow;
        [SerializeField] ChatOption ideaTemplate;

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
        VersionLog versions;
        RowPool<ChatOption> ideas;

        public event Action BackRequested;
        public event Action<RectTransform> MoreRequested;
        public event Action ViewRequested;

        /// <summary>Asks for furniture in the empty rooms of the level with this index, or of every level.</summary>
        public event Action<int?> FurnishRequested;

        public event Action<RectTransform> FurnitureMenuRequested;

        /// <summary>The list of the plan's versions is wanted; it is given back with <see cref="ShowVersions"/>.</summary>
        public event Action VersionsRequested;

        public event Action<int> VersionPicked;

        /// <summary>The list of the plan's chats is wanted; it is given back with <see cref="ShowChats"/>.</summary>
        public event Action ChatsRequested;

        public event Action NewChatRequested;
        public event Action<ChatSummary> ChatPicked;
        public event Action<ChatSummary> ChatDeleteRequested;

        /// <summary>The original drawing has been tapped, to be seen larger.</summary>
        public event Action<Texture> PictureOpened;

        /// <summary>Downloads the drawing a plan, or one level of it, was read from.</summary>
        public Func<string, int?, CancellationToken, Awaitable<Texture2D>> LoadPicture { private get; set; }

        View Selected => (View)viewPicker.Selected;

        bool IsBuilding => levels.Count > 1;

        /// <summary>The level on show, or the lowest while all of them are.</summary>
        int NearestLevel => Mathf.Max(shownLevel, 0);

        public ChatView Chat => chat;

        public CompareBar CompareBar => compareBar;

        /// <summary>What a message is about: the room that is picked out, or the level on show, as the backend numbers it.</summary>
        public (int? level, RoomRef room) Subject => picked is { } pick
            ? (levels[pick.level].Index, new RoomRef { Level = levels[pick.level].Index, Id = pick.room.Id, Name = RoomLabel.TitleCase(pick.room.Name) })
            : (shownLevel == AllLevels ? null : levels[shownLevel].Index, null);

        /// <summary>Where the plan's picture sits on the page.</summary>
        public RectTransform PictureArea => (RectTransform)preview.transform;

        public bool ShowsModel => Selected == View.Model && preview.IsReady;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            moreButton.onClick.AddListener(() => MoreRequested?.Invoke((RectTransform)moreButton.transform));
            viewButton.onClick.AddListener(() => ViewRequested?.Invoke());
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

            layout.Arranged += () =>
            {
                ShowToolbar();
                ShowIdeas();
            };
            chat.Composer.Focused += () =>
            {
                OpenChat();
                layout.RaiseSheet();
            };
            chat.Said += _ =>
            {
                OpenChat();
                layout.LowerSheet();
            };
            chat.Composer.SubjectCleared += () => Pick(null);
            chatPanel.CloseRequested += CloseChat;
            chatPanel.VersionsRequested += () => VersionsRequested?.Invoke();
            chatPanel.ChatsRequested += () => ChatsRequested?.Invoke();
            chatPanel.NewRequested += () => NewChatRequested?.Invoke();
            chatsPanel.BackRequested += () => chatsPanel.SetVisible(false);
            chatsPanel.NewRequested += () => NewChatRequested?.Invoke();
            chatsPanel.Picked += summary => ChatPicked?.Invoke(summary);
            chatsPanel.DeleteRequested += summary => ChatDeleteRequested?.Invoke(summary);
            versionsPanel.BackRequested += () => versionsPanel.SetVisible(false);
            versionsPanel.Picked += version => VersionPicked?.Invoke(version);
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
            Forget();
            chatPanel.Cut(false);
            chatsPanel.Cut(false);
            versionsPanel.Cut(false);
            compareBar.Cut(false);
            layout.IsChatting = false;
            Load(document, document.Plan.Geometry.Levels.Count > 1 ? AllLevels : 0);
            overview.JumpToTop();
        }

        /// <summary>Shows a changed plan without losing the user's place.</summary>
        public void Refresh(PlanDocument document)
        {
            cover.Picture = null;
            var before = picked;
            picked = null;
            outline.Highlighted = null;
            Load(document, shownLevel, isChange: true);
            var same = before is { } last && last.level < levels.Count ? levels[last.level].Rooms.FirstOrDefault(r => r.Id == last.room.Id) : null;
            if (same != null)
                Pick((before.Value.level, same));
            else if (before != null)
                roomPanel.SetVisible(false);
        }

        void Load(PlanDocument document, int level, bool isChange = false)
        {
            shown = document;
            var geometry = document.Plan.Geometry;
            levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();
            level = Mathf.Clamp(level, IsBuilding ? AllLevels : 0, levels.Count - 1);
            moreButton.gameObject.SetActive(document.IsSaved);
            levelPicker.gameObject.SetActive(IsBuilding);
            levelPicker.SetSegments(levels.Select(l => Format.LevelLabel(l.Name)).Append("All").Reverse().ToList(), level == AllLevels ? 0 : levels.Count - level);
            viewPicker.SetSegments(document.HasImage ? ViewsWithOriginal : Views, viewPicker.Selected);
            if (isChange)
                preview.Replace(geometry);
            else
                preview.Show(geometry, makesEntrance: cover.Picture == null);
            ShowLevel(level);
            ShowView();
        }

        public void SetName(string name) => overview.SetName(name);

        /// <summary>The sample plan has been given a place on the server, and can now do what other plans can.</summary>
        public void ShowSaved()
        {
            moreButton.gameObject.SetActive(true);
            overview.Show(shown, ShownLevels(), IsBuilding);
        }

        public void ShowChat(IReadOnlyList<ChatMessage> messages, string title, int version)
        {
            chat.Show(messages, version);
            chatPanel.SetTitle(title);
        }

        public void ShowChats(IReadOnlyList<ChatSummary> chats, string current) => chatsPanel.Show(chats, current);

        public void ShowVersions(VersionLog log)
        {
            versions = log;
            OpenChat();
            versionsPanel.Show(log);
        }

        /// <summary>Ticks the version that is on show, if the list of them is open.</summary>
        public void MarkVersion(int version)
        {
            if (!versionsPanel.IsVisible)
                return;
            versions.Current = version;
            versionsPanel.Show(versions);
        }

        /// <summary>Clears the way to look at the model, with a switch for the two plans to compare.</summary>
        public void BeginComparison()
        {
            viewPicker.Select((int)View.Model, notify: true);
            layout.LowerSheet();
            compareBar.Open();
        }

        /// <summary>Moves in on a room of the level with this index, unless one is picked out already.</summary>
        public void GoToRoom(int levelIndex, string roomId)
        {
            var level = levels.FindIndex(l => l.Index == levelIndex);
            var room = level < 0 ? null : levels[level].Rooms.FirstOrDefault(r => r.Id == roomId);
            if (room != null && picked == null)
                Pick((level, room));
        }

        /// <summary>A phone has no room for the model's toolbar beside a conversation.</summary>
        void ShowToolbar() => toolbar.gameObject.SetActive(Selected == View.Model && !(layout.IsSheet && chatPanel.IsVisible));

        void ShowIdeas() => ideasRow.SetActive(!chatPanel.IsVisible && !layout.IsSheet);

        /// <summary>Brings the chat to the front, over the plan's details and the lists of chats and versions.</summary>
        public void OpenChat()
        {
            chatPanel.SetVisible(true);
            chatsPanel.SetVisible(false);
            versionsPanel.SetVisible(false);
            layout.IsChatting = true;
            ShowSubject();
        }

        void CloseChat()
        {
            chatPanel.SetVisible(false);
            chatsPanel.SetVisible(false);
            versionsPanel.SetVisible(false);
            layout.IsChatting = false;
            layout.LowerSheet();
            ShowSubject();
            if (picked is { } pick)
                roomPanel.Show(pick.room, levels[pick.level], IsBuilding);
            else
                roomPanel.SetVisible(false);
        }

        /// <summary>Says what the next message would be about, with a few ideas for it.</summary>
        void ShowSubject()
        {
            var composer = chat.Composer;
            if (picked is { } pick)
                composer.SetSubject(RoomStyle.Icon(pick.room.Type), RoomLabel.TitleCase(pick.room.Name), isRoom: true);
            else if (shownLevel == AllLevels || !IsBuilding)
                composer.SetSubject(Icons.Home, IsBuilding ? "Whole building" : "Whole plan", isRoom: false);
            else
                composer.SetSubject(Icons.Layers, levels[shownLevel].Name, isRoom: false);

            var texts = ChatIdeas.For(shown.Plan.Geometry, picked?.room);
            chat.ShowIdeas(texts);
            ideas ??= new RowPool<ChatOption>(ideaTemplate);
            ideas.Show(texts, (row, text, _) => row.Bind(text, true, chat.Say));
            ShowIdeas();
        }

        void ShowView()
        {
            var isModel = Selected == View.Model;
            preview.SetShown(isModel);
            ShowToolbar();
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
            ShowSubject();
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
            ShowSubject();
            if (choice != null)
                layout.LowerSheet();
            if (chatPanel.IsVisible)
                return;
            if (choice is { } room)
                roomPanel.Show(room.room, levels[room.level], IsBuilding);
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
