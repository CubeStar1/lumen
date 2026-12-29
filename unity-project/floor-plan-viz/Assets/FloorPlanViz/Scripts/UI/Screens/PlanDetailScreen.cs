using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A plan's page: its 3D model, floor plan or original drawing, beside a panel about the home or one place in it. The panel's tabs are the
    /// ways to look at that, and each has what it needs under the picture. The conversation with the assistant comes up over all of them.
    /// </summary>
    public sealed partial class PlanDetailScreen : AppScreen
    {
        /// <summary>The place of "All" in a building's level picker, as the level that is shown.</summary>
        const int AllLevels = -1;

        const float OutlineFade = 2.6f;

        /// <summary>Where the eye is while it is beside the button for AR, and while it is at the foot of the picture.</summary>
        const float EyeTop = 8f;
        const float EyeSide = 16f;
        const float EyeFoot = 34f;

        /// <summary>The same where the bar for renders has the foot of a phone's picture to itself.</summary>
        const float EyeOverBar = 98f;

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

        [Tooltip("The strip that the page is dragged away by.")]
        [SerializeField] GameObject edge;
        [SerializeField] PlanHeader header;

        [Header("Picture")]
        [SerializeField] StageBar stageBar;
        [SerializeField] SegmentedControl levelPicker;
        [SerializeField] PlanPreview preview;
        [SerializeField] ModelMenu modelMenu;
        [SerializeField] PageZoom zoom;
        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] CanvasGroup outlineGroup;
        [SerializeField] UploadedPicture original;
        [SerializeField] CompassWheel wheel;
        [SerializeField] DoorPill doorPill;

        [Header("Tabs")]
        [SerializeField] OverviewPanel overview;
        [SerializeField] RoomPanel roomPanel;
        [SerializeField] VastuPanel vastuPanel;
        [SerializeField] FindingPanel findingPanel;
        [SerializeField] NotePanel notePanel;
        [SerializeField] DirectionView direction;
        [SerializeField] SunView sun;
        [SerializeField] PhotoView photos;

        [Header("Conversation and history")]
        [SerializeField] ChatView chat;
        [SerializeField] ChatPanel chatPanel;
        [SerializeField] ChatsPanel chatsPanel;
        [SerializeField] Button chatsButton;
        [SerializeField] Button talkButton;
        [SerializeField] VersionsPanel versionsPanel;
        [SerializeField] CompareBar compareBar;
        [SerializeField] VersionBar versionBar;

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
        bool isAtDoor;
        VastuReport vastu;
        VastuReport knownVastu;
        SunReport knownSun;
        float? picturesAt;

        public event Action BackRequested;

        /// <summary>What can be done with the plan is wanted, beside this control.</summary>
        public event Action<RectTransform> MenuRequested;
        public event Action ArRequested;

        /// <summary>Asks for furniture in the empty rooms of the level with this index, or of every level.</summary>
        public event Action<int?> FurnishRequested;

        public event Action<RectTransform> FurnitureMenuRequested;

        /// <summary>The list of the plan's versions is wanted; it is given back with <see cref="ShowVersions"/>.</summary>
        public event Action VersionsRequested;

        /// <summary>A version is to be looked at.</summary>
        public event Action<int> VersionPicked;

        /// <summary>The user is done with looking at versions.</summary>
        public event Action VersionsClosed;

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

        /// <summary>The tab that is open.</summary>
        public PlanTab Tab { get; private set; }

        SegmentedControl ViewPicker => stageBar.ViewPicker;

        View Selected => (View)ViewPicker.Selected;

        bool IsBuilding => levels.Count > 1;

        /// <summary>The level on show, or the lowest while all of them are.</summary>
        int NearestLevel => Mathf.Max(shownLevel, 0);

        /// <summary>The room that the picture is about. A photo is of whatever the model shows, so nothing stands out while one is taken.</summary>
        (int level, RoomData room)? Focused => Tab == PlanTab.Renders ? null : picked;

        public ChatView Chat => chat;

        public CompareBar CompareBar => compareBar;

        public VersionBar VersionBar => versionBar;

        public VersionsPanel Versions => versionsPanel;

        public DirectionView Direction => direction;

        public SunView Sun => sun;

        public PhotoView Photos => photos;

        /// <summary>What a message is about: the room that is picked out, or the level on show, as the backend numbers it.</summary>
        public (int? level, RoomRef room) Subject => picked is { } pick
            ? (levels[pick.level].Index, new RoomRef { Level = levels[pick.level].Index, Id = pick.room.Id, Name = RoomLabel.TitleCase(pick.room.Name) })
            : (shownLevel == AllLevels ? null : levels[shownLevel].Index, null);

        /// <summary>The part of the live picture that is there, as shares of its size.</summary>
        public Rect PicturePart => preview.Clear;

        public bool ShowsVastu => vastu != null;

        /// <summary>Whether the picture is of the inside of a room, which the page's glass goes dark for.</summary>
        bool ShowsDarkRoom => Selected == View.Model && preview.IsReady && photos.Current == null;

        public bool ShowsModel => Selected == View.Model && preview.IsReady && photos.Current == null;

        /// <summary>How far a control at the foot of the picture reaches up it.</summary>
        static float Top(RectTransform control) => control.anchoredPosition.y + control.rect.height * control.localScale.y;

        void Awake()
        {
            WirePicture();
            WireTabs();
            WireConversation();
        }

        void WirePicture()
        {
            stageBar.BackRequested += () => BackRequested?.Invoke();
            stageBar.ArRequested += () => ArRequested?.Invoke();
            stageBar.MenuRequested += control => MenuRequested?.Invoke(control);
            ViewPicker.Changed += _ => ShowView();
            levelPicker.Changed += segment => ShowLevel(segment == 0 ? AllLevels : levels.Count - segment);
            original.Opened += picture => PictureOpened?.Invoke(picture);
            modelMenu.Prepare();
            modelMenu.Changed += DressModel;
            modelMenu.ResetRequested += ShowWhole;
            modelMenu.ThumbsChanged += on => photos.IsOnFoot = !on;
            doorPill.ChangeRequested += () => DirectionRequested?.Invoke();
            preview.Built += OnBuilt;
            preview.Tapped += room =>
            {
                if (photos.IsShown || direction.IsOpen)
                    return;
                Pick(room);
                if (room == null && layout.IsCard)
                    layout.LowerSheet();
            };
            preview.DoubleTapped += ShowWhole;
            outline.Tapped += room =>
            {
                if (!direction.IsOpen)
                    Pick(room == null ? null : (NearestLevel, room));
            };
            layout.Arranged += () =>
            {
                stageBar.Arrange(eye: !layout.IsSheet);
                ArrangePanel();
                ShowControls();
            };
        }

        void WireTabs()
        {
            header.TabPicked += tab =>
            {
                Uncover();
                ShowTab(tab);
            };
            header.MenuRequested += control => MenuRequested?.Invoke(control);
            header.CoverFollowed += FollowCover;
            header.BackRequested += () =>
            {
                if (photos.Current != null)
                    photos.Close();
                else
                    Pick(null);
            };
            header.StepRequested += by =>
            {
                if (photos.Current != null)
                    photos.Step(by);
                else
                    Step(by);
            };
            overview.RoomPicked += (level, room) => Pick((level, room));
            overview.FurnishRequested += () => FurnishRequested?.Invoke(shownLevel == AllLevels ? null : levels[shownLevel].Index);
            overview.FurnitureMenuRequested += button => FurnitureMenuRequested?.Invoke(button);
            roomPanel.TabRequested += ShowTab;

            vastuPanel.Picked += PickFinding;
            vastuPanel.ImproveRequested += () => chat.Say(ChatIdeas.ForVastu[0]);
            findingPanel.DirectionRequested += () => DirectionRequested?.Invoke();
            findingPanel.FixRequested += () => chat.Say(VastuStyle.Request(findingPanel.Finding));
            findingPanel.MainBedroomChosen += () => MainBedroomChosen?.Invoke($"{findingPanel.Finding.Level}:{findingPanel.Finding.Room}");
            direction.Turned += DressCompass;
            direction.DoorChanged += DressCompass;
            direction.Cancelled += CloseDirection;

            sun.RoomPicked += room => PickRoom(room.Level, room.Room);
            sun.Moved += () =>
            {
                if (preview.IsReady)
                    preview.MoveSun(sun.Now);
            };
            sun.LitChanged += () =>
            {
                ShowName();
                DressPlan();
                if (preview.IsReady)
                    preview.Model.Annotate(Mark);
            };

            photos.TabRequested += () => ShowTab(PlanTab.Renders);
            photos.Changed += Redress;
            photos.Listed += () =>
            {
                ShowCover();
                if (shown != null)
                    ShowName();
            };
            photos.InsideRequested += StandInside;
        }

        void WireConversation()
        {
            chat.Composer.Focused += () =>
            {
                if (chatsPanel.IsVisible)
                    NewChatRequested?.Invoke();
                OpenChat();
                layout.RaiseSheet();
            };
            chat.Said += _ =>
            {
                OpenChat();
                layout.LowerSheet();
            };
            chat.Find = changes => Room(changes.Level, changes.Room)?.room;
            chatPanel.CloseRequested += CloseChat;
            chatPanel.ChatsRequested += () => ChatsRequested?.Invoke();
            chatPanel.NewRequested += () => NewChatRequested?.Invoke();
            talkButton.onClick.AddListener(OpenChat);
            chatsButton.onClick.AddListener(() => ChatsRequested?.Invoke());
            chatsPanel.Rooms = summary => summary.Rooms.Select(r => Room(r.Level, r.Id)).Where(r => r != null).Select(r => PlaceLook.Of(r.Value.room)).ToList();
            chatsPanel.BackRequested += () =>
            {
                chatsPanel.SetVisible(false);
                layout.IsChatting = chatPanel.IsVisible;
                ShowSubject();
            };
            chatsPanel.NewRequested += () => NewChatRequested?.Invoke();
            chatsPanel.Picked += summary => ChatPicked?.Invoke(summary);
            chatsPanel.DeleteRequested += summary => ChatDeleteRequested?.Invoke(summary);
            versionsPanel.BackRequested += CloseVersions;
            versionsPanel.Picked += version => VersionPicked?.Invoke(version);
        }

        void OnDisable() => original.Release();

        /// <summary>Shows a plan. The still that the page opened with, if there is one, stands in for the model until that is ready.</summary>
        public void Show(PlanDocument document)
        {
            if (zoom.Still != null)
                ViewPicker.Select((int)View.Model);
            modelMenu.Restore();
            layout.LowerSheet();
            (picked, isAtDoor) = (null, false);
            (knownVastu, knownSun) = (null, null);
            outline.Highlighted = null;
            LeaveTab(cut: true);
            Tab = PlanTab.Overview;
            header.MarkTab(Tab);
            foreach (var screen in new AppScreen[] { roomPanel, chatPanel, chatsPanel, versionsPanel, compareBar, versionBar })
                screen.Cut(false);
            versionsPanel.Forget();
            ForgetCover();
            layout.IsChatting = false;
            Load(document, document.Plan.Geometry.Levels.Count > 1 ? AllLevels : 0);
            overview.JumpToTop();
            zoom.IsFilled = true;
        }

        /// <summary>Shows a changed plan without losing the user's place.</summary>
        public void Refresh(PlanDocument document)
        {
            zoom.DropStill();
            if (photos.IsInside)
                photos.StepOutside();
            var before = picked;
            picked = null;
            needsPortrait = true;
            outline.Highlighted = null;
            Load(document, shownLevel, isChange: true);
            var same = before is { } last && last.level < levels.Count ? levels[last.level].Rooms.FirstOrDefault(r => r.Id == last.room.Id) : null;
            if (same != null)
                Pick((before.Value.level, same));
            else if (before != null)
                ShowPlace();
        }

        void Load(PlanDocument document, int level, bool isChange = false)
        {
            shown = document;
            var geometry = document.Plan.Geometry;
            levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();
            level = Mathf.Clamp(level, IsBuilding ? AllLevels : 0, levels.Count - 1);
            levelPicker.gameObject.SetActive(IsBuilding);
            levelPicker.SetSegments(levels.Select(l => Format.LevelLabel(l.Name)).Append("All").Reverse().ToList(), level == AllLevels ? 0 : levels.Count - level);
            ViewPicker.SetSegments(document.HasImage ? ViewsWithOriginal : Views, ViewPicker.Selected);
            if (isChange)
                preview.Replace(geometry);
            else
                preview.Show(geometry, makesEntrance: zoom.Still == null);
            ShowLevel(level);
            ShowView();
        }

        /// <summary>The plan has another name, or can be changed now.</summary>
        public void SetName(string name)
        {
            stageBar.SetPlan(name, shown.IsSaved);
            header.SetPlan(name, shown.IsSaved);
        }

        public void OpenVersions() => VersionsRequested?.Invoke();

        /// <summary>The sample plan has been given a place on the server, and can now do what other plans can.</summary>
        public void ShowSaved()
        {
            ShowHome();
            overview.Show(shown, ShownLevels(), IsBuilding);
            ShowSubject();
        }

        /// <summary>Opens one of the tabs, for the home or the room that is on show.</summary>
        public void ShowTab(PlanTab tab)
        {
            if (chatPanel.IsVisible)
                CloseChat();
            SwitchTo(tab);
            if (tab != PlanTab.Overview && Selected == View.Original)
                ViewPicker.Select((int)View.Model, notify: true);
            switch (tab)
            {
                case PlanTab.Sunlight:
                    SunlightRequested?.Invoke();
                    break;
                case PlanTab.Vastu:
                    VastuRequested?.Invoke();
                    break;
                case PlanTab.Renders:
                    BeginPhoto();
                    break;
            }
            Redress();
        }

        /// <summary>Puts away whatever has come up over the tabs' own panels.</summary>
        void Uncover()
        {
            photos.Close();
            CloseVersions();
            if (chatsPanel.IsVisible)
                CloseChat();
        }

        void SwitchTo(PlanTab tab)
        {
            LeaveTab(cut: false, isKept: tab == Tab);
            Tab = tab;
            header.MarkTab(tab);
            isAtDoor &= tab == PlanTab.Vastu;
        }

        /// <summary>Puts away what the open tab has up.</summary>
        /// <param name="isKept">Whether the same tab is about to be opened again, so its panels can stay.</param>
        void LeaveTab(bool cut, bool isKept = false)
        {
            direction.Hide(cut);
            if (isKept)
                return;
            vastu = null;
            if (cut || sun.IsShown)
                sun.Hide(cut);
            photos.Hide(cut);
            foreach (var screen in new AppScreen[] { vastuPanel, findingPanel, notePanel })
            {
                if (cut)
                    screen.Cut(false);
                else
                    screen.SetVisible(false);
            }
        }

        /// <summary>What a tab needed could not be had, so the page goes back to the first.</summary>
        public void GiveUp(PlanTab tab)
        {
            if (tab == Tab)
                ShowTab(PlanTab.Overview);
        }

        /// <summary>Notes how the home fares by Vastu, for the short account of a room.</summary>
        public void Know(VastuReport report)
        {
            knownVastu = report;
            ShowFacts();
        }

        /// <summary>Notes how the sun comes into the home today, for the short account of a room.</summary>
        public void Know(SunReport report)
        {
            knownSun = report;
            ShowFacts();
        }

        /// <summary>Shows how the home fares by Vastu: in the panel, on its rooms and with a compass around it.</summary>
        public void ShowVastu(VastuReport report)
        {
            Know(report);
            if (Tab != PlanTab.Vastu)
                return;
            direction.Hide(cut: false);
            vastu = report;
            doorPill.Bearing = VastuStyle.Facing(report);
            vastuPanel.Show(report, Look);
            Redress();
        }

        /// <summary>Shows the home in the sun of a day, with when it comes into each room.</summary>
        /// <param name="month">The month whose typical day it is, or null for today.</param>
        public void ShowSunlight(SunReport report, int? month)
        {
            if (month == null)
                Know(report);
            if (Tab != PlanTab.Sunlight)
                return;
            direction.Hide(cut: false);
            sun.Show(report, month, Look);
            Redress();
        }

        /// <summary>Has the compass around the home turned until it is right. Vastu and sunlight both go by it.</summary>
        public void AskDirection(VastuReport known)
        {
            Pick(null);
            direction.Open(known, Tab == PlanTab.Sunlight ? "Lumen can then show when the sun reaches each room." : "Lumen can then show how well each room is placed.");
            Redress();
        }

        /// <summary>Leaves the direction as it was.</summary>
        void CloseDirection()
        {
            direction.Hide(cut: false);
            Redress();
        }

        /// <summary>Clears the way to choose a view of the model for a photo. In a room that is picked out it starts from inside.</summary>
        void BeginPhoto()
        {
            if (!preview.IsReady)
                return;
            layout.LowerSheet();
            Focus();
            photos.Begin(isInside: picked != null);
        }

        void StandInside()
        {
            DressModel();
            photos.StandOn(picked?.level ?? NearestLevel, picked?.room);
        }

        public Awaitable<byte[]> CapturePhoto(int pixels, CancellationToken cancellation) => preview.Capture(pixels, cancellation);

        public void ShowChat(IReadOnlyList<ChatMessage> messages, int version)
        {
            chat.Show(messages, version);
            chatPanel.IsUnderWay = messages.Count > 0;
        }

        public void ShowChats(IReadOnlyList<ChatSummary> chats, string current)
        {
            CloseVersions();
            chatsPanel.Show(chats, current);
            layout.IsChatting = true;
            ShowSubject();
        }

        /// <param name="seen">The version that is being looked at without the plan being at it, or null.</param>
        public void ShowVersions(VersionLog log, int? seen)
        {
            versionsPanel.Show(log, seen);
            if (layout.IsCard && seen == null)
                layout.RaiseSheet();
            ShowSubject();
        }

        void CloseVersions()
        {
            if (!versionsPanel.IsVisible)
                return;
            versionsPanel.SetVisible(false);
            VersionsClosed?.Invoke();
            ShowSubject();
        }

        /// <summary>Clears the way to look at the model, with a switch for the two plans to compare.</summary>
        public void BeginComparison()
        {
            LookAtModel();
            compareBar.Open();
            ShowControls();
        }

        /// <summary>Clears the way to look at the model as it was in a version.</summary>
        public void BeginLook(int version)
        {
            LookAtModel();
            versionBar.Open(version);
            ShowControls();
        }

        /// <summary>Takes away the controls for looking at another state of the plan.</summary>
        public void EndLook()
        {
            compareBar.SetVisible(false);
            versionBar.SetVisible(false);
            ShowControls();
        }

        void LookAtModel()
        {
            if (Tab == PlanTab.Renders)
            {
                SwitchTo(PlanTab.Overview);
                Redress();
            }
            ViewPicker.Select((int)View.Model, notify: true);
            layout.LowerSheet();
        }

        /// <summary>Moves in on a room of the level with this index, unless one is picked out already.</summary>
        public void GoToRoom(int levelIndex, string roomId)
        {
            if (picked == null)
                PickRoom(levelIndex, roomId);
        }

        void Redress()
        {
            DressPlan();
            DressModel();
            Focus();
            ShowControls();
            ShowPlace();
            ShowSubject();
        }

        /// <summary>How a room is shown in the list of sunlight.</summary>
        PlaceLook Look(RoomSun wanted) => Look(wanted.Level, wanted.Room);

        /// <summary>How a place is shown in Vastu's list.</summary>
        PlaceLook Look(VastuFinding finding) => Look(finding.Level, finding.Room);

        PlaceLook Look(int levelIndex, string roomId)
        {
            var found = Room(levelIndex, roomId);
            return PlaceLook.Of(found?.room, IsBuilding && found is { } place ? Format.LevelLabel(levels[place.level].Name) : null);
        }

        /// <summary>The room with this id on the level with this index, if there is such a one.</summary>
        (int level, RoomData room)? Room(int levelIndex, string roomId)
        {
            var level = levels.FindIndex(l => l.Index == levelIndex);
            var room = level < 0 || roomId == null ? null : levels[level].Rooms.FirstOrDefault(r => r.Id == roomId);
            return room == null ? null : (level, room);
        }

        void PickRoom(int levelIndex, string roomId)
        {
            if (Room(levelIndex, roomId) is { } room)
                Pick(room);
        }

        void PickFinding(VastuFinding finding)
        {
            isAtDoor = finding.Room == null;
            if (isAtDoor)
                ShowPlace();
            else
                PickRoom(finding.Level, finding.Room);
        }

        /// <summary>Puts up what the open tab has to say about the place that is picked out, under its name, or about the whole home.</summary>
        void ShowPlace()
        {
            ShowName();
            if (direction.IsOpen)
                return;
            photos.Room = picked is { } room ? RoomLabel.TitleCase(room.room.Name) : null;
            roomPanel.SetVisible(Tab == PlanTab.Overview && picked != null);
            if (roomPanel.IsVisible)
            {
                roomPanel.Show(RoomFacts.Of(picked.Value.room, levels[picked.Value.level]));
                ShowFacts();
            }
            var hasNote = ShowFinding() | ShowSunOfRoom();
            if (!hasNote)
                notePanel.SetVisible(false);
        }

        /// <returns>Whether there was only a note to show.</returns>
        bool ShowFinding()
        {
            var finding = vastu == null ? null
                : picked is { } room ? vastu.Of(levels[room.level].Index, room.room.Id)
                : isAtDoor ? vastu.Findings.FirstOrDefault(f => f.Room == null) : null;
            if (finding != null)
                findingPanel.Show(finding);
            else
                findingPanel.SetVisible(false);
            if (vastu == null || finding != null || picked == null)
                return false;
            notePanel.Show("No fixed place", "Vastu has nothing to say about where a room like this should be.");
            return true;
        }

        /// <returns>Whether there was only a note to show.</returns>
        bool ShowSunOfRoom()
        {
            var sunny = picked is { } room ? sun.Report?.Of(levels[room.level].Index, room.room.Id) : null;
            picturesAt = sunny == null ? null : Time.unscaledTime + PictureDelay;
            if (sunny != null)
                sun.ShowRoom(sunny);
            else
                sun.LeaveRoom();
            if (!sun.IsShown || sunny != null || picked == null)
                return false;
            notePanel.Show("Open to the sky", "Sunlight is worked out for rooms with walls around them.");
            return true;
        }

        void ShowFacts()
        {
            if (!roomPanel.IsVisible || picked is not { } pick)
                return;
            var (level, id) = (levels[pick.level].Index, pick.room.Id);
            roomPanel.ShowFacts(knownSun, knownSun?.Top == null ? null : knownSun.Of(level, id), knownVastu?.Top == null ? null : knownVastu.Of(level, id));
        }

        /// <summary>Brings the chat to the front, over the plan's details and the lists of chats and versions.</summary>
        public void OpenChat()
        {
            CloseVersions();
            chatPanel.SetVisible(true);
            chatsPanel.SetVisible(false);
            layout.IsChatting = true;
            ShowSubject();
        }

        void CloseChat()
        {
            chatPanel.SetVisible(false);
            chatsPanel.SetVisible(false);
            layout.IsChatting = false;
            layout.LowerSheet();
            ShowSubject();
            ShowPlace();
        }

        /// <summary>Says what the next message would be about, with a few ideas for it.</summary>
        void ShowSubject()
        {
            var subject = picked is { } pick ? RoomLabel.TitleCase(pick.room.Name)
                : Tab == PlanTab.Vastu ? "Vastu"
                : Tab == PlanTab.Sunlight ? "the sunlight"
                : IsBuilding && shownLevel != AllLevels ? levels[shownLevel].Name : "this home";
            chatPanel.Subject = subject;
            chat.Composer.Prompt = chatsPanel.IsVisible ? "Start a new chat" : chatPanel.IsVisible ? null : $"Ask Lumen about {subject}";
            chatsButton.gameObject.SetActive(shown.IsSaved && !chatPanel.IsVisible && !chatsPanel.IsVisible);
            chat.ShowIdeas(picked == null && Tab == PlanTab.Vastu ? ChatIdeas.ForVastu
                : picked == null && Tab == PlanTab.Sunlight ? ChatIdeas.ForSunlight
                : ChatIdeas.For(shown.Plan.Geometry, picked?.room));
        }

        /// <summary>Without a picture of the model, the floor plan stands in until the model is ready, then clears for it.</summary>
        protected override void Update()
        {
            base.Update();
            header.Unfolded = layout.Raised;
            var isCovered = IsInAr || Selected == View.Original || (Selected == View.Model && (preview.IsReady || zoom.Still != null));
            outlineGroup.alpha = Mathf.MoveTowards(outlineGroup.alpha, isCovered ? 0f : 1f, Time.unscaledDeltaTime * OutlineFade);
            outlineGroup.blocksRaycasts = !isCovered;
            preview.IsDark = (photos.IsInside && ShowsDarkRoom) || photos.Current is { View: PhotoVantage.Inside };
            var (photo, view, split) = photos.Picture;
            preview.ShowPhoto(photo, view, split);
            TakePortrait();
            if (picturesAt < Time.unscaledTime && preview.IsReady)
                TakePictures();
        }

        /// <summary>Keeps the marks for the direction where the camera has them.</summary>
        void LateUpdate()
        {
            if (!direction.IsOpen)
                return;
            var (ring, door) = preview.Marks;
            direction.PlaceMarks(ring, door);
        }

        void ShowLevel(int level)
        {
            shownLevel = level;
            if (picked is { } last && level != AllLevels && last.level != level)
                Pick(null);
            var first = NearestLevel;
            outline.SetGeometry(levels[first], shown.Plan.Geometry.Bounds);
            DressPlan();
            ShowHome();
            overview.Show(shown, ShownLevels(), IsBuilding);
            if (shown.HasImage)
                PointToOriginal(shown.Id, shown.HasLevelImages ? levels[first].Index : null);
            DressModel();
            if (photos.IsInside)
                photos.StandOn(first, null);
            ShowSubject();
        }

        /// <summary>Puts the plan's name and figures up.</summary>
        void ShowHome()
        {
            SetName(shown.Name);
            ShowName();
        }

        List<(int index, LevelGeometry level)> ShownLevels() =>
            levels.Select((level, index) => (index, level)).Where(l => shownLevel == AllLevels || l.index == shownLevel).ToList();

        void Pick((int level, RoomData room)? choice)
        {
            if (choice == null && picked == null && !isAtDoor)
                return;
            photos.Close();
            (picked, isAtDoor) = (choice, false);
            if (photos.IsInside && choice is { } room)
                photos.StandOn(room.level, room.room);
            DressModel();
            Focus();
            ShowControls();
            ShowSubject();
            if (choice != null && layout.IsCard && !photos.IsShown)
                layout.RaiseSheet();
            else if (choice != null)
                layout.LowerSheet();
            if (!chatPanel.IsVisible)
                ShowPlace();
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
