using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using FloorPlanViz.Stage;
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
        const float VerdictTint = 0.24f;
        const float SunTint = 0.42f;

        /// <summary>How high above the foot of the page the floor plan starts, to clear the controls there.</summary>
        public const float OutlineFoot = 100f;
        const float OutlineGap = 14f;

        /// <summary>Until the rest of the model has faded around a room, so it can be pictured.</summary>
        const float PictureDelay = 0.45f;

        /// <summary>Between the home's farthest corner and the compass around it, in metres.</summary>
        const float CompassClearance = 0.4f;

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
        [SerializeField] VastuPanel vastuPanel;
        [SerializeField] FindingPanel findingPanel;
        [SerializeField] CompassWheel wheel;
        [SerializeField] SunView sun;
        [SerializeField] PhotoView photos;
        [SerializeField] Image backdrop;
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
        VastuReport vastu;
        RowPool<ChatOption> ideas;
        float? picturesAt;
        RoomData roomToStandIn;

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

        /// <summary>Vastu's verdicts are wanted; they are given back with <see cref="ShowVastu"/>.</summary>
        public event Action VastuRequested;

        /// <summary>The sun over the home is wanted; it is given back with <see cref="ShowSunlight"/>.</summary>
        public event Action SunlightRequested;

        /// <summary>The direction the home lies in is to be set again.</summary>
        public event Action DirectionRequested;

        /// <summary>This room, as level and room id, is the main bedroom.</summary>
        public event Action<string> MainBedroomChosen;

        /// <summary>The original drawing has been tapped, to be seen larger.</summary>
        public event Action<Texture> PictureOpened;

        /// <summary>Downloads the drawing a plan, or one level of it, was read from.</summary>
        public Func<string, int?, CancellationToken, Awaitable<Texture2D>> LoadPicture { private get; set; }

        View Selected => (View)viewPicker.Selected;

        bool IsBuilding => levels.Count > 1;

        /// <summary>How far a control at the foot of the picture reaches up it.</summary>
        static float Top(RectTransform control) => control.anchoredPosition.y + control.rect.height * control.localScale.y;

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

        public bool ShowsVastu => vastu != null;

        public SunView Sun => sun;

        public PhotoView Photos => photos;

        public bool ShowsModel => Selected == View.Model && preview.IsReady && !photos.IsShown;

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
            toolbar.VastuToggled += () =>
            {
                if (ShowsVastu)
                    HideVastu();
                else
                    VastuRequested?.Invoke();
            };
            toolbar.SunlightRequested += () => SunlightRequested?.Invoke();
            preview.Built += OnBuilt;
            toolbar.PhotoRequested += BeginPhoto;
            photos.Changed += Redress;
            photos.InsideRequested += StandInside;
            preview.Tapped += room =>
            {
                if (!photos.IsShown)
                    Pick(room);
            };
            preview.DoubleTapped += ShowWhole;
            outline.Tapped += room => Pick(room == null ? null : (NearestLevel, room));
            overview.RoomPicked += (level, room) => Pick((level, room));
            overview.FurnishRequested += () => FurnishRequested?.Invoke(shownLevel == AllLevels ? null : levels[shownLevel].Index);
            overview.FurnitureMenuRequested += button => FurnitureMenuRequested?.Invoke(button);
            roomPanel.BackRequested += () => Pick(null);
            roomPanel.StepRequested += Step;

            vastuPanel.CloseRequested += HideVastu;
            vastuPanel.DirectionRequested += () => DirectionRequested?.Invoke();
            vastuPanel.Picked += PickFinding;
            findingPanel.BackRequested += () =>
            {
                findingPanel.SetVisible(false);
                Pick(null);
            };
            findingPanel.DirectionRequested += () => DirectionRequested?.Invoke();
            findingPanel.FixRequested += () => chat.Say(VastuStyle.Request(findingPanel.Finding));
            findingPanel.MainBedroomChosen += () => MainBedroomChosen?.Invoke($"{findingPanel.Finding.Level}:{findingPanel.Finding.Room}");

            sun.CloseRequested += HideSunlight;
            sun.RoomPicked += room => PickRoom(room.Level, room.Room);
            sun.RoomLeft += () =>
            {
                sun.LeaveRoom();
                Pick(null);
            };
            sun.Moved += () =>
            {
                if (preview.IsReady)
                    preview.MoveSun(sun.Now);
            };
            sun.LitChanged += () =>
            {
                DressPlan();
                if (preview.IsReady)
                    preview.Model.Annotate(SunNote);
            };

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
            ForgetVastu();
            ForgetSunlight(cut: true);
            photos.Hide(cut: true);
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
            if (photos.IsInside)
                photos.StepOutside();
            var before = picked;
            picked = null;
            outline.Highlighted = null;
            Load(document, shownLevel, isChange: true);
            var same = before is { } last && last.level < levels.Count ? levels[last.level].Rooms.FirstOrDefault(r => r.Id == last.room.Id) : null;
            if (same != null)
                Pick((before.Value.level, same));
            else if (before != null)
                ShowPicked();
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
            if (picked == null)
                PickRoom(levelIndex, roomId);
        }

        /// <summary>Shows how the home fares by Vastu: over its details, on its rooms and with a compass around it.</summary>
        public void ShowVastu(VastuReport report)
        {
            var isNew = vastu == null;
            ForgetSunlight(cut: false);
            vastu = report;
            toolbar.ShowsVastu = true;
            if (Selected == View.Original)
                viewPicker.Select((int)View.Model, notify: true);
            if (isNew && chatPanel.IsVisible)
                CloseChat();
            vastuPanel.Show(report, Look);
            DressPlan();
            DressModel();
            ShowSubject();
            if (findingPanel.IsVisible && findingPanel.Finding.Room == null)
                ShowFinding(report.Findings.FirstOrDefault(f => f.Room == null));
            else
                ShowPicked();
        }

        void HideVastu()
        {
            ForgetVastu();
            vastuPanel.SetVisible(false);
            findingPanel.SetVisible(false);
            Redress();
        }

        void ForgetVastu()
        {
            vastu = null;
            toolbar.ShowsVastu = false;
            vastuPanel.Cut(false);
            findingPanel.Cut(false);
        }

        /// <summary>Shows the home in the sun of a day, with when it comes into each room.</summary>
        /// <param name="month">The month whose typical day it is, or null for today.</param>
        public void ShowSunlight(SunReport report, int? month)
        {
            var isNew = !sun.IsShown;
            ForgetVastu();
            toolbar.ShowsSunlight = true;
            if (Selected == View.Original)
                viewPicker.Select((int)View.Model, notify: true);
            if (isNew && chatPanel.IsVisible)
                CloseChat();
            sun.Show(report, month, Look);
            Redress();
        }

        void HideSunlight()
        {
            ForgetSunlight(cut: false);
            Redress();
        }

        void ForgetSunlight(bool cut)
        {
            toolbar.ShowsSunlight = false;
            if (cut || sun.IsShown)
                sun.Hide(cut);
        }

        /// <summary>Clears the way to choose a view of the model for a photo. A room that was picked out is where to stand in first.</summary>
        void BeginPhoto()
        {
            if (!preview.IsReady)
                return;
            roomToStandIn = picked?.room;
            if (chatPanel.IsVisible)
                CloseChat();
            ForgetVastu();
            Pick(null);
            layout.LowerSheet();
            photos.Begin();
        }

        void StandInside()
        {
            DressModel();
            var level = roomToStandIn == null ? NearestLevel : levels.FindIndex(l => l.Rooms.Contains(roomToStandIn));
            photos.StandOn(Mathf.Max(level, 0), level < 0 ? null : roomToStandIn);
        }

        /// <summary>What a photo taken now would be of.</summary>
        public PhotoRequest DescribePhoto() => photos.Describe(preview.Model, !IsBuilding || shownLevel == AllLevels ? null : levels[shownLevel].Index);

        public Awaitable<byte[]> CapturePhoto(int pixels, CancellationToken cancellation) => preview.Capture(pixels, cancellation);

        void Redress()
        {
            DressPlan();
            DressModel();
            ShowToolbar();
            ShowSubject();
            ShowPicked();
        }

        /// <summary>The icon and name of a room in the list of sunlight.</summary>
        (string icon, string name) Look(RoomSun shownRoom)
        {
            var level = levels.FirstOrDefault(l => l.Index == shownRoom.Level);
            var room = level?.Rooms.FirstOrDefault(r => r.Id == shownRoom.Room);
            return (room == null ? Icons.Home : RoomStyle.Icon(room.Type), shownRoom.Name + (IsBuilding && level != null ? $" · {level.Name}" : ""));
        }

        /// <summary>The icon and name of a place in Vastu's list.</summary>
        (string icon, string name) Look(VastuFinding finding)
        {
            var level = levels.FirstOrDefault(l => l.Index == finding.Level);
            var room = level?.Rooms.FirstOrDefault(r => r.Id == finding.Room);
            var isMain = finding.Room != null && $"{finding.Level}:{finding.Room}" == vastu.Bedroom;
            var name = finding.Title + (isMain ? " · main" : "") + (IsBuilding && level != null && room != null ? $" · {level.Name}" : "");
            return (isMain ? Icons.KingBed : room == null ? Icons.DoorFront : RoomStyle.Icon(room.Type), name);
        }

        void PickFinding(VastuFinding finding)
        {
            if (!PickRoom(finding.Level, finding.Room))
                ShowFinding(finding);
        }

        /// <summary>Picks out a room of the level with this index, if there is such a one.</summary>
        bool PickRoom(int levelIndex, string roomId)
        {
            var level = levels.FindIndex(l => l.Index == levelIndex);
            var room = level < 0 ? null : levels[level].Rooms.FirstOrDefault(r => r.Id == roomId);
            if (room != null)
                Pick((level, room));
            return room != null;
        }

        void ShowFinding(VastuFinding finding)
        {
            if (finding == null)
            {
                findingPanel.SetVisible(false);
                return;
            }
            var (icon, name) = Look(finding);
            findingPanel.Show(finding, icon, name);
        }

        /// <summary>Puts the details of the room that is picked out over the plan's own: Vastu's verdict or its sunlight if either is on show, else its figures.</summary>
        void ShowPicked()
        {
            var finding = picked is { } room ? vastu?.Of(levels[room.level].Index, room.room.Id) : null;
            ShowFinding(finding);
            var sunny = picked is { } lit ? sun.Report?.Of(levels[lit.level].Index, lit.room.Id) : null;
            picturesAt = sunny == null ? null : Time.unscaledTime + PictureDelay;
            if (sunny != null)
                sun.ShowRoom(sunny, Look(sunny).icon, Look(sunny).name);
            else
                sun.LeaveRoom();
            if (picked is { } pick && finding == null && sunny == null)
                roomPanel.Show(pick.room, levels[pick.level], IsBuilding);
            else
                roomPanel.SetVisible(false);
        }

        /// <summary>Colours the floor plan by Vastu's verdicts or by where the sun is, inside a compass.</summary>
        void DressPlan()
        {
            if (vastu == null && !sun.IsShown)
            {
                wheel.Hide();
                outline.Verdicts = null;
                outline.Surround = null;
                return;
            }
            var level = levels[NearestLevel];
            outline.Verdicts = vastu != null ? Verdicts(level) : Shades(level);
            var bounds = shown.Plan.Geometry.Bounds;
            var centre = vastu?.Centre.ToVector2() ?? (bounds.Min.ToVector2() + bounds.Max.ToVector2()) / 2f;
            var radius = CompassRing.Radius(bounds.Min.ToVector2(), bounds.Max.ToVector2(), centre) + CompassClearance;
            outline.Surround = (centre, radius * (1f + CompassWheel.WidthShare) * (1f + CompassWheel.ArrowShare));
            wheel.Show((vastu?.Top ?? sun.Report.Top).Value, centre, radius);
        }

        Dictionary<RoomData, (Color, string)> Verdicts(LevelGeometry level) =>
            level.Rooms.Select(room => (room, finding: vastu.Of(level.Index, room.Id))).Where(r => r.finding != null)
                .ToDictionary(r => r.room, r => (Color.Lerp(Color.white, VastuStyle.Colour(r.finding.Rating), VerdictTint), VastuStyle.Capital(r.finding.ZoneName)));

        Dictionary<RoomData, (Color, string)> Shades(LevelGeometry level) =>
            level.Rooms.Select(room => (room, sunny: sun.Report.Of(level.Index, room.Id))).Where(r => r.sunny != null)
                .ToDictionary(r => r.room, r => r.sunny.IsSunlit(sun.Now.Minute)
                    ? (Color.Lerp(Color.white, SunStyle.Bright, SunTint), "In the sun")
                    : (Theme.Background, "In shade"));

        /// <summary>What the model's label says about a room while Vastu is on show.</summary>
        string Note(LevelGeometry level, RoomData room)
        {
            var finding = vastu.Of(level.Index, room.Id);
            return finding == null ? null
                : $"<size=130%><size=240%><voffset=-0.09em><color=#{ColorUtility.ToHtmlStringRGB(VastuStyle.Colour(finding.Rating))}>•</color></voffset></size> {finding.Title} <color=#8A8A8E>{finding.Zone}</color></size>";
        }

        /// <summary>Names the rooms the sun is in.</summary>
        string SunNote(LevelGeometry level, RoomData room)
        {
            var sunny = sun.Report.Of(level.Index, room.Id);
            return sunny == null || !sunny.IsSunlit(sun.Now.Minute) ? null
                : $"<size=110%><size=230%><voffset=-0.09em><color=#{ColorUtility.ToHtmlStringRGB(SunStyle.Bright)}>•</color></voffset></size> {sunny.Name}</size>";
        }

        /// <summary>The switches for the model, or the clock while the sun is on it. A phone has no room for either beside a conversation.</summary>
        void ShowToolbar()
        {
            var hasRoom = Selected != View.Original && !(layout.IsSheet && chatPanel.IsVisible);
            toolbar.gameObject.SetActive(hasRoom && !sun.IsShown && !photos.IsShown);
            viewPicker.gameObject.SetActive(!photos.IsShown);
            levelPicker.gameObject.SetActive(IsBuilding && photos.Current == null);
            preview.IsCovered = photos.Current != null;
            sun.IsClockVisible = hasRoom && sun.IsShown;
            var side = outline.rectTransform.offsetMin.x;
            outline.rectTransform.offsetMin = new Vector2(side, sun.IsShown ? Top(sun.ClockArea) + OutlineGap : OutlineFoot);
            toolbar.Arrange(Selected == View.Model);
        }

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
            if (picked != null)
                ShowPicked();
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

            var texts = picked != null || (vastu == null && !sun.IsShown) ? ChatIdeas.For(shown.Plan.Geometry, picked?.room)
                : vastu != null ? ChatIdeas.ForVastu : ChatIdeas.ForSunlight;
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
            backdrop.color = ShowsModel ? preview.Backdrop : PlanStage.Paper;
            if (picturesAt < Time.unscaledTime && preview.IsReady)
                TakePictures();
        }

        /// <summary>Pictures the room that is picked out in the sun of June and December.</summary>
        void TakePictures()
        {
            picturesAt = null;
            if (picked is { } room && sun.IsShown)
                sun.Illustrate((at, film) => preview.PictureRoom(room.level, room.room, at, film));
        }

        void ShowLevel(int level)
        {
            shownLevel = level;
            if (picked is { } last && level != AllLevels && last.level != level)
                Pick(null);
            var first = NearestLevel;
            outline.SetGeometry(levels[first], shown.Plan.Geometry.Bounds);
            DressPlan();
            overview.Show(shown, ShownLevels(), IsBuilding);
            if (shown.HasImage)
                PointToOriginal(shown.Id, shown.HasLevelImages ? levels[first].Index : null);
            DressModel();
            if (photos.IsInside)
                photos.StandOn(first, null);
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
            if (photos.IsShown)
                preview.Model.LabelsVisible = false;
            if (photos.IsInside)
                (preview.Model.Exploded, preview.Model.VisibleUpTo) = (false, levels.Count - 1);
            preview.Model.Annotate(vastu != null ? Note : sun.IsShown ? SunNote : null);
            if (sun.IsShown)
                preview.ShowSun(sun.Report, sun.Now, Top(sun.ClockArea));
            else
                preview.HideSun();
            preview.ShowCompass(vastu?.Top, vastu?.Centre.ToVector2() ?? Vector2.zero, Top((RectTransform)toolbar.transform));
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
            ShowPicked();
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
