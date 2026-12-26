using System.Linq;
using FloorPlanViz.Stage;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds a plan's page. <see cref="DetailLayout"/> arranges its two parts, the stage and the panel, to suit the screen.</summary>
    static class DetailBuilder
    {
        internal const float NavHeight = 54f;
        internal const float HeaderHeight = 84f;
        const float EdgeWidth = 22f;
        internal const float PanelSide = 20f;
        const float SheetRadius = 22f;

        /// <summary>Wider than any panel, so its content always fills it.</summary>
        const float FullWidth = 4000f;

        /// <summary>How far backgrounds run past the safe area, to the screen's edges.</summary>
        const float Overhang = 200f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static PlanDetailScreen Build(Transform root, PlanStage stage, PageStack stack)
        {
            var screen = Page<PlanDetailScreen>("PlanDetail", root);
            var layout = screen.gameObject.AddComponent<DetailLayout>();
            var backdrop = Fill(Stretch(Node("Back", screen.transform), bottom: -Overhang, top: -Overhang), PlanStage.Paper);
            backdrop.raycastTarget = true;

            var stageArea = Stretch(Node("Stage", screen.transform));
            var controls = BuildStage(stageArea, screen, stage, stack);

            var panel = Stretch(Node("Panel", screen.transform));
            OwnCanvas(panel);
            var backing = Backing(panel);
            DropShadow(backing, 18f, 0.1f);
            var content = Stretch(Node("Content", panel));
            content.gameObject.AddComponent<KeyboardAvoider>();
            var (overview, overviewBody, slot) = BuildOverview(content, layout);
            var (room, roomBody, roomBacking) = BuildRoom(content, layout);
            var (vastu, vastuBody, vastuBacking) = VastuBuilder.Panel(content, layout);
            var (finding, findingBody, findingBacking) = VastuBuilder.FindingDetail(content, layout);
            var (sun, sunBody, sunBacking) = SunBuilder.Panel(content, layout);
            var (sunRoom, sunRoomBody, sunRoomBacking) = SunBuilder.RoomDetail(content, layout);
            var (choices, choicesBody, choicesBacking) = SunBuilder.Choices(content, layout);
            var (photo, photoBody, photoBacking) = PhotoBuilder.Panel(content, layout);
            var (photoDetail, photoDetailBody, photoDetailBacking) = PhotoBuilder.Detail(content, layout);
            var (chat, log, chatBody, chatBacking) = BuildChat(content, layout);
            var (chats, chatsBody, chatsBacking) = BuildChats(content, layout);
            var (versions, versionsBody, versionsBacking) = BuildVersions(content, layout);
            var (dock, composer, ideas, idea) = Dock(content);
            var view = ViewButton(slot);
            var conversation = screen.gameObject.AddComponent<ChatView>();
            SerializedWiring.Set(conversation, "log", log);
            SerializedWiring.Set(conversation, "composer", composer);

            var edge = Place(Node("Edge", screen.transform), Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero, new Vector2(EdgeWidth, -NavHeight));
            HitArea(edge);
            SerializedWiring.Set(edge.gameObject.AddComponent<EdgeSwipe>(), "stack", stack);

            SerializedWiring.Set(layout, "stage", stageArea);
            SerializedWiring.Set(layout, "panel", panel);
            SerializedWiring.Set(layout, "bodies", new[] { overviewBody, roomBody, vastuBody, findingBody, sunBody, sunRoomBody, choicesBody, photoBody, photoDetailBody, chatBody, chatsBody, versionsBody });
            SerializedWiring.Set(layout, "overviewBody", overviewBody);
            SerializedWiring.Set(layout, "dock", dock);
            SerializedWiring.Set(layout, "stageControls", controls);
            SerializedWiring.Set(layout, "backings", new[] { backing, roomBacking, vastuBacking, findingBacking, sunBacking, sunRoomBacking, choicesBacking, photoBacking, photoDetailBacking, chatBacking, chatsBacking, versionsBacking });
            SerializedWiring.Set(layout, "grabbers", new[] { overview.transform, room.transform, vastu.transform, finding.transform, sun.transform, sunRoom.transform, choices.transform, photo.transform, photoDetail.transform, chat.transform, chats.transform, versions.transform }
                .Select(Grabber).ToArray());

            SerializedWiring.Set(screen, "layout", layout);
            SerializedWiring.Set(screen, "overview", overview);
            SerializedWiring.Set(screen, "roomPanel", room);
            SerializedWiring.Set(screen, "vastuPanel", vastu);
            SerializedWiring.Set(screen, "findingPanel", finding);
            var sunlight = screen.gameObject.AddComponent<SunView>();
            SerializedWiring.Set(sunlight, "clock", SunBuilder.Clock(stageArea));
            SerializedWiring.Set(sunlight, "panel", sun);
            SerializedWiring.Set(sunlight, "roomPanel", sunRoom);
            SerializedWiring.Set(sunlight, "choices", choices);
            SerializedWiring.Set(screen, "sun", sunlight);
            var photos = screen.GetComponent<PhotoView>();
            SerializedWiring.Set(photos, "panel", photo);
            SerializedWiring.Set(photos, "detailPanel", photoDetail);
            SerializedWiring.Set(photos, "overviewStrip", overview.GetComponentInChildren<PhotoStrip>(true));
            SerializedWiring.Set(screen, "photos", photos);
            SerializedWiring.Set(screen, "backdrop", backdrop);
            SerializedWiring.Set(screen, "viewButton", view);
            SerializedWiring.Set(screen, "chat", conversation);
            SerializedWiring.Set(screen, "chatPanel", chat);
            SerializedWiring.Set(screen, "chatsPanel", chats);
            SerializedWiring.Set(screen, "versionsPanel", versions);
            SerializedWiring.Set(screen, "ideasRow", ideas);
            SerializedWiring.Set(screen, "ideaTemplate", idea);
            return screen;
        }

        static (ChatPanel panel, ChatLog log, RectTransform body, RectTransform backing) BuildChat(Transform parent, DetailLayout layout)
        {
            var panel = Page<ChatPanel>("Chat", parent);
            var backing = Backing(panel.transform);
            var body = Stretch(Node("Body", panel.transform), top: HeaderHeight);
            var log = ChatBuilder.Log(body, ChatInk.OnPaper, (int)PanelSide);
            var header = Header(panel.transform, layout);
            var close = HeaderButton("CloseButton", header, Icons.Close, 22f, isLeft: true);
            var versions = HeaderButton("VersionsButton", header, Icons.History, 22f, isLeft: false);
            var start = HeaderButton("NewButton", header, Icons.AddComment, 21f, isLeft: false, place: 1);
            var detail = HeaderTitle(header, Theme.AppName, buttons: 2);
            var copy = (RectTransform)detail.transform.parent;
            var chats = Pressable(copy, HitArea(copy), 0.6f);
            var more = Icon("Chevron", copy, Icons.ExpandMore, 18f, Theme.SecondaryLabel);
            more.rectTransform.sizeDelta = Vector2.one * 18f;
            SerializedWiring.Set(more.gameObject.AddComponent<TextFollower>(), "text", detail);
            more.GetComponent<LayoutElement>().ignoreLayout = true;

            SerializedWiring.Set(panel, "newButton", start);
            SerializedWiring.Set(panel, "chatsButton", chats);
            SerializedWiring.Set(panel, "slidingPanel", body.GetChild(0) as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -36f));
            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "versionsButton", versions);
            SerializedWiring.Set(panel, "detailText", detail);
            panel.gameObject.SetActive(false);
            return (panel, log, body, backing);
        }

        static (ChatsPanel panel, RectTransform body, RectTransform backing) BuildChats(Transform parent, DetailLayout layout)
        {
            var panel = Page<ChatsPanel>("Chats", parent);
            var backing = Backing(panel.transform);
            var (body, _, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var back = HeaderButton("BackButton", header, Icons.ChevronLeft, 26f, isLeft: true);
            var start = HeaderButton("NewButton", header, Icons.AddComment, 21f, isLeft: false);
            HeaderTitle(header, "Chats").text = "A new one starts afresh";
            var empty = Label("Empty", content, "Nothing has been said about this plan yet.", TextStyle.Subhead, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "newButton", start);
            SerializedWiring.Set(panel, "rowTemplate", ChatBuilder.ChatItem(content));
            SerializedWiring.Set(panel, "empty", empty.gameObject);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static (VersionsPanel panel, RectTransform body, RectTransform backing) BuildVersions(Transform parent, DetailLayout layout)
        {
            var panel = Page<VersionsPanel>("Versions", parent);
            var backing = Backing(panel.transform);
            var (body, _, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var back = HeaderButton("BackButton", header, Icons.ChevronLeft, 26f, isLeft: true);
            HeaderTitle(header, "Versions").text = "Tap one to go to it";

            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "rowTemplate", ChatBuilder.VersionItem(content));
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        /// <param name="place">How many buttons it stands in from the edge.</param>
        internal static Button HeaderButton(string name, Transform header, string glyph, float iconSize, bool isLeft, int place = 0)
        {
            var side = new Vector2(isLeft ? 0f : 1f, 0.5f);
            var button = IconButton(name, header, glyph, 40f, iconSize, Theme.Accent, Theme.Background);
            Place((RectTransform)button.transform, side, side, side, new Vector2((isLeft ? 1f : -1f) * (PanelSide + place * 48f), -4f), Vector2.one * 40f);
            return button;
        }

        /// <summary>A panel's name between its header's buttons. Returns the line under it.</summary>
        internal static TMP_Text HeaderTitle(Transform header, string title, int buttons = 1)
        {
            var copy = Stretch(Node("Copy", header), PanelSide + 52f, 0f, PanelSide + 4f + buttons * 48f, 8f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            Label("Title", copy, title, TextStyle.Headline, Theme.Label, wrap: false);
            return Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
        }

        /// <summary>The message box at the foot of the panel, whatever the panel is showing, with a few ideas over it.</summary>
        static (RectTransform dock, ChatComposer composer, GameObject ideas, ChatOption idea) Dock(Transform parent)
        {
            var dock = Place(Node("Dock", parent), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            OwnCanvas(dock);
            var back = Stretch(Node("Back", dock), bottom: -Overhang);
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(back, Theme.Surface).raycastTarget = true;
            Column(dock, Pad(14, 14, 8, 14), 10f);
            FitContent(dock, horizontal: false, vertical: true);
            var (ideas, idea) = ChatBuilder.IdeasRow(dock);
            return (dock, ChatBuilder.Composer(dock, ChatInk.OnPaper), ideas, idea);
        }

        static CompareBar CompareBar(Transform parent)
        {
            var screen = Page<CompareBar>("CompareBar", parent);
            var top = new Vector2(0.5f, 1f);
            var pill = Place(Node("Pill", screen.transform), top, top, top, new Vector2(0f, -NavHeight - 12f), new Vector2(286f, 48f));
            Fill(pill, Theme.Surface, 24f).raycastTarget = true;
            DropShadow(pill, 14f, 0.16f);
            Row(pill, Pad(10, 6, 0, 0), 8f, TextAnchor.MiddleCenter);
            var sides = Segmented("Sides", pill, vertical: false, onGlass: false);
            Size(sides, width: 0f, height: 34f, flexibleWidth: 1f);
            var done = TextButton("DoneButton", pill, "Done", ButtonStyle.Tinted, height: 36f, radius: 18f);
            Size(done, width: 76f, height: 36f);
            done.GetComponentInChildren<TMP_Text>().fontSize = 15f;
            SerializedWiring.Set(screen, "slidingPanel", pill);
            SerializedWiring.Set(screen, "slideFrom", new Vector2(0f, 30f));
            SerializedWiring.Set(screen, "sides", sides);
            SerializedWiring.Set(screen, "doneButton", done);
            screen.gameObject.SetActive(false);
            return screen;
        }

        static RectTransform[] BuildStage(RectTransform area, PlanDetailScreen screen, PlanStage stage, PageStack stack)
        {
            var outline = Stretch(Node("Outline", area), 64f, PlanDetailScreen.OutlineFoot, 64f, 64f).gameObject.AddComponent<PlanOutlineGraphic>();
            var outlineGroup = outline.gameObject.AddComponent<CanvasGroup>();
            var name = Label("Name", outline.transform, "", TextStyle.Footnote, Theme.Label, TextAlignmentOptions.Center);
            name.fontWeight = FontWeight.Medium;
            Place(name.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.zero);
            var labels = outline.gameObject.AddComponent<PlanLabels>();
            SerializedWiring.Set(labels, "outline", outline);
            SerializedWiring.Set(labels, "template", name);

            var cover = Picture("Cover", area, PictureFit.Height, radius: 0f);
            var picture = Stretch(Node("Preview", area)).gameObject.AddComponent<RawImage>();
            picture.enabled = false;
            var preview = picture.gameObject.AddComponent<PlanPreview>();
            SerializedWiring.Set(preview, "stage", stage);
            SerializedWiring.Set(preview, "stack", stack);
            var original = Original(area);
            var walkControls = HudBuilder.WalkControls(area, new Vector2(92f, 104f));
            var (frame, photoBar) = PhotoBuilder.Frame(area);
            var modes = PhotoBuilder.Picker("PhotoModes", area);
            var photos = screen.gameObject.AddComponent<PhotoView>();
            SerializedWiring.Set(photos, "walkControls", walkControls);
            SerializedWiring.Set(photos, "frame", frame);
            SerializedWiring.Set(photos, "modePicker", modes);

            var bar = Place(Node("NavBar", area), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, NavHeight));
            OwnCanvas(bar);
            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            var back = Floating("BackButton", bar, Icons.ChevronLeft, 28f, left, new Vector2(16f, 0f));
            var more = Floating("MoreButton", bar, Icons.MoreHoriz, 22f, right, new Vector2(-16f, 0f));
            var views = Segmented("Views", bar, vertical: false, onGlass: false);
            Place((RectTransform)views.transform, Middle, Middle, Middle, Vector2.zero, new Vector2(228f, 34f));

            var levels = Segmented("Levels", area, vertical: true, onGlass: false);
            Place((RectTransform)levels.transform, left, left, left, new Vector2(16f, 0f), Vector2.zero);

            SerializedWiring.Set(screen, "backButton", back);
            SerializedWiring.Set(screen, "moreButton", more);
            SerializedWiring.Set(screen, "viewPicker", views);
            SerializedWiring.Set(screen, "levelPicker", levels);
            SerializedWiring.Set(screen, "preview", preview);
            var toolbar = Toolbar(area);
            SerializedWiring.Set(screen, "toolbar", toolbar);
            SerializedWiring.Set(screen, "cover", cover);
            SerializedWiring.Set(screen, "outline", outline);
            SerializedWiring.Set(screen, "wheel", VastuBuilder.Wheel(outline));
            SerializedWiring.Set(screen, "outlineGroup", outlineGroup);
            SerializedWiring.Set(screen, "original", original);
            SerializedWiring.Set(screen, "compareBar", CompareBar(area));
            return new[] { (RectTransform)toolbar.transform, (RectTransform)levels.transform, photoBar };
        }

        /// <summary>A white disc with an icon, for a control that sits on the picture.</summary>
        static Button Floating(string name, Transform parent, string glyph, float iconSize, Vector2 corner, Vector2 offset)
        {
            var button = IconButton(name, parent, glyph, 40f, iconSize, Theme.Accent, Theme.Surface);
            var rect = Place((RectTransform)button.transform, corner, corner, corner, offset, Vector2.one * 40f);
            DropShadow(rect, 10f, 0.12f);
            return button;
        }

        /// <summary>The white bar at the foot of the picture that round buttons sit in.</summary>
        internal static RectTransform ToolbarBar(string name, Transform parent)
        {
            var bottom = new Vector2(0.5f, 0f);
            var bar = Place(Node(name, parent), bottom, bottom, bottom, new Vector2(0f, 34f), Vector2.zero);
            OwnCanvas(bar);
            Fill(bar, Theme.Surface, 30f).raycastTarget = true;
            DropShadow(bar, 16f, 0.14f);
            Row(bar, Pad(12, 12, 9, 7), 4f, TextAnchor.MiddleCenter);
            FitContent(bar, horizontal: true, vertical: true);
            return bar;
        }

        static ModelToolbar Toolbar(Transform parent)
        {
            var bar = ToolbarBar("Toolbar", parent);
            var toolbar = bar.gameObject.AddComponent<ModelToolbar>();
            SerializedWiring.Set(toolbar, "roofButton", ToolbarItem(bar, "Roof", onGlass: false));
            SerializedWiring.Set(toolbar, "furnitureButton", ToolbarItem(bar, "Furniture", onGlass: false));
            SerializedWiring.Set(toolbar, "labelsButton", ToolbarItem(bar, "Labels", onGlass: false));
            SerializedWiring.Set(toolbar, "spreadButton", ToolbarItem(bar, "Spread", onGlass: false));
            SerializedWiring.Set(toolbar, "vastuButton", ToolbarItem(bar, "Vastu", onGlass: false));
            SerializedWiring.Set(toolbar, "sunButton", ToolbarItem(bar, "Sunlight", onGlass: false));
            SerializedWiring.Set(toolbar, "photoButton", ToolbarItem(bar, "Render", onGlass: false));
            SerializedWiring.Set(toolbar, "resetButton", ToolbarItem(bar, "Reset", onGlass: false));
            return toolbar;
        }

        /// <summary>The panel's white surface, on to the edges of the screen. Its rounded corners show only where it is a sheet.</summary>
        internal static RectTransform Backing(Transform panel)
        {
            var back = Stretch(Node("Back", panel), bottom: -Overhang);
            Fill(back, Theme.Surface, SheetRadius).raycastTarget = true;
            return back;
        }

        static GameObject Grabber(Transform parent)
        {
            var top = new Vector2(0.5f, 1f);
            var grabber = Place(Node("Grabber", parent), top, top, top, new Vector2(0f, -7f), new Vector2(36f, 5f));
            Fill(grabber, Theme.TertiaryLabel, 2.5f);
            return grabber.gameObject;
        }

        internal static RectTransform Header(Transform parent, DetailLayout layout)
        {
            var header = Place(Node("Header", parent), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, HeaderHeight));
            HitArea(header);
            SerializedWiring.Set(header.gameObject.AddComponent<SheetHandle>(), "layout", layout);
            return header;
        }

        /// <summary>A scrolling column that is cut off at the panel's edges.</summary>
        internal static (RectTransform body, MomentumScroll scroll, RectTransform content) Body(Transform parent)
        {
            var body = Stretch(Node("Body", parent), top: HeaderHeight);
            var side = (int)PanelSide;
            var (scroll, content) = Scroll("Scroll", body, Pad(side, side, 8, 32), 0f, FullWidth);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            return (body, scroll, content);
        }

        static (OverviewPanel panel, RectTransform body, RectTransform actions) BuildOverview(Transform parent, DetailLayout layout)
        {
            var rect = Stretch(Node("Overview", parent));
            var panel = rect.gameObject.AddComponent<OverviewPanel>();
            var (body, scroll, content) = Body(rect);
            var header = Header(rect, layout);
            var copy = Stretch(Node("Copy", header), PanelSide, 0f, PanelSide, 18f);
            Column(copy, Pad(0), 2f);
            var title = Label("Title", copy, "Plan", TextStyle.Title1, Theme.Label, wrap: false);
            title.fontSize = 26f;
            var summary = Label("Summary", copy, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            var slot = Place(Node("Actions", rect), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -HeaderHeight), new Vector2(0f, 62f));

            var bar = Card("AreaBar", content, 5f, Theme.Fill, clip: true);
            Size(bar, height: 10f);
            var areas = Stretch(Node("Areas", bar)).gameObject.AddComponent<AreaBar>();
            areas.raycastTarget = false;

            PhotoBuilder.Strip(content);
            var count = Heading(content, "Rooms");
            var rooms = Node("Rooms", content);
            Column(rooms, Pad(0), 0f);
            var room = RoomItem(rooms);

            Heading(content, "Furniture");
            var furniture = Tile("Furniture", content);
            Row(furniture, Pad(14, 8, 10, 10), 10f);
            Icon("Icon", furniture, Icons.Weekend, 22f, Theme.SecondaryLabel);
            var status = Label("Status", furniture, "", TextStyle.Subhead, Theme.Label);
            Size(status, width: 0f, flexibleWidth: 1f);
            var furnish = TextButton("FurnishButton", furniture, "Furnish", ButtonStyle.Tinted, height: 36f, radius: 18f);
            Size(furnish, width: 92f, height: 36f);
            furnish.GetComponentInChildren<TMP_Text>().fontSize = 15f;
            var furnitureMenu = IconButton("MenuButton", furniture, Icons.MoreHoriz, 36f, 22f, Theme.SecondaryLabel, Color.clear);

            Spacer(content, 14f);
            var notes = Notes(content);

            SerializedWiring.Set(panel, "titleText", title);
            SerializedWiring.Set(panel, "summaryText", summary);
            SerializedWiring.Set(panel, "areaBar", areas);
            SerializedWiring.Set(panel, "roomCount", count);
            SerializedWiring.Set(panel, "roomTemplate", room);
            SerializedWiring.Set(panel, "furnitureText", status);
            SerializedWiring.Set(panel, "furnishButton", furnish);
            SerializedWiring.Set(panel, "furnitureMenuButton", furnitureMenu);
            SerializedWiring.Set(panel, "notes", notes);
            SerializedWiring.Set(panel, "scroll", scroll);
            return (panel, body, slot);
        }

        static (RoomPanel panel, RectTransform body, RectTransform backing) BuildRoom(Transform parent, DetailLayout layout)
        {
            var panel = Page<RoomPanel>("Room", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var left = new Vector2(0f, 0.5f);
            var right = new Vector2(1f, 0.5f);
            var back = TextButton("BackButton", header, "All rooms", ButtonStyle.Plain, Icons.ChevronLeft, 44f, 0f);
            back.GetComponent<Image>().color = Color.clear;
            back.gameObject.AddComponent<PressFeedback>();
            Place((RectTransform)back.transform, left, left, left, new Vector2(0f, -4f), new Vector2(140f, 44f));
            var next = IconButton("NextButton", header, Icons.ChevronRight, 40f, 26f, Theme.Accent, Theme.AccentTint);
            Place((RectTransform)next.transform, right, right, right, new Vector2(-PanelSide, -4f), Vector2.one * 40f);
            var previous = IconButton("PreviousButton", header, Icons.ChevronLeft, 40f, 26f, Theme.Accent, Theme.AccentTint);
            Place((RectTransform)previous.transform, right, right, right, new Vector2(-PanelSide - 48f, -4f), Vector2.one * 40f);

            var title = Node("Title", content);
            Row(title, Pad(0, 0, 0, 16), 14f);
            var (badge, icon) = RoomBadge(title, 52f, 28f, 14f);
            var copy = Node("Copy", title);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "Room", TextStyle.Title1, Theme.Label, wrap: false);
            name.fontSize = 24f;
            var type = Label("Type", copy, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);

            var first = StatRow(content);
            var area = Stat(first, "Area");
            var size = Stat(first, "Size");
            Spacer(content, 10f);
            var second = StatRow(content);
            var windows = Stat(second, "Windows");
            var doors = Stat(second, "Doors");
            var share = Label("Share", content, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            share.margin = new Vector4(2f, 12f, 0f, 0f);
            share.GetComponent<LayoutElement>().minHeight = 30f;

            var suggested = Heading(content, "Furniture");
            var furniture = Node("FurnitureList", content);
            Column(furniture, Pad(0), 0f);
            var piece = FurnitureItem(furniture);
            var empty = Label("Empty", content, "Nothing in this room yet.", TextStyle.Subhead, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "slidingPanel", content.parent as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(36f, 0f));
            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "previousButton", previous);
            SerializedWiring.Set(panel, "nextButton", next);
            SerializedWiring.Set(panel, "iconBackground", badge);
            SerializedWiring.Set(panel, "iconText", icon);
            SerializedWiring.Set(panel, "nameText", name);
            SerializedWiring.Set(panel, "typeText", type);
            SerializedWiring.Set(panel, "areaValue", area);
            SerializedWiring.Set(panel, "sizeValue", size);
            SerializedWiring.Set(panel, "windowsValue", windows);
            SerializedWiring.Set(panel, "doorsValue", doors);
            SerializedWiring.Set(panel, "shareText", share);
            SerializedWiring.Set(panel, "furnitureCard", furniture.gameObject);
            SerializedWiring.Set(panel, "furnitureTemplate", piece);
            SerializedWiring.Set(panel, "suggestedText", suggested);
            SerializedWiring.Set(panel, "emptyText", empty);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static Button ViewButton(Transform parent)
        {
            var view = TextButton("ViewButton", parent, "View in AR", ButtonStyle.Filled, Icons.ViewInAr, 48f);
            Place((RectTransform)view.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Middle, Vector2.zero, new Vector2(-2f * PanelSide, 48f));
            return view;
        }

        /// <summary>A section's title, with room for a number at the end of the line.</summary>
        internal static TMP_Text Heading(Transform parent, string title)
        {
            var row = Node(title + "Heading", parent);
            Row(row, Pad(0, 0, 24, 8), 8f);
            var label = Label("Title", row, title, TextStyle.Title3, Theme.Label, wrap: false);
            Size(label, width: 0f, flexibleWidth: 1f);
            return Label("Count", row, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
        }

        static RectTransform Tile(string name, Transform parent) => Card(name, parent, 14f, Theme.Background);

        static RectTransform StatRow(Transform parent)
        {
            var row = Node("Stats", parent);
            Row(row, Pad(0), 10f, TextAnchor.MiddleLeft, expand: true);
            return row;
        }

        static TMP_Text Stat(Transform parent, string caption)
        {
            var tile = Tile(caption, parent);
            Size(tile, width: 0f, flexibleWidth: 1f);
            Column(tile, Pad(14, 10, 12, 12), 2f);
            var value = Label("Value", tile, "–", TextStyle.Title3, Theme.Label, wrap: false);
            Label("Caption", tile, caption, TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            return value;
        }

        internal static (Image badge, TMP_Text icon) RoomBadge(Transform parent, float size, float iconSize, float radius)
        {
            var badge = Node("Badge", parent);
            Size(badge, width: size, height: size);
            var fill = Fill(badge, Theme.Fill, radius);
            var icon = Icon("Icon", badge, Icons.Category, iconSize, new Color(0f, 0f, 0f, 0.6f));
            Stretch(icon.rectTransform);
            return (fill, icon);
        }

        static RoomRow RoomItem(Transform parent)
        {
            var rect = Node("RoomRow", parent);
            Size(rect, height: 58f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
            Row(rect, Pad(0), 12f);
            var (badge, icon) = RoomBadge(rect, 36f, 20f, 10f);
            var copy = Node("Copy", rect);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "Room", TextStyle.Body, Theme.Label, wrap: false);
            var type = Label("Type", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var area = Label("Area", rect, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            Icon("Chevron", rect, Icons.ChevronRight, 20f, Theme.TertiaryLabel);

            var row = rect.gameObject.AddComponent<RoomRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "iconBackground", badge);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "typeText", type);
            SerializedWiring.Set(row, "areaText", area);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 48f));
            return row;
        }

        static FurnitureRow FurnitureItem(Transform parent)
        {
            var rect = Node("FurnitureRow", parent);
            Size(rect, height: 46f);
            Row(rect, Pad(0), 8f);
            var name = Label("Name", rect, "", TextStyle.Body, Theme.Label, wrap: false);
            Size(name, width: 0f, flexibleWidth: 1f);
            var count = Label("Count", rect, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            var mark = Icon("Suggested", rect, Icons.AutoAwesome, 17f, Theme.Accent);
            var row = rect.gameObject.AddComponent<FurnitureRow>();
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "countText", count);
            SerializedWiring.Set(row, "suggestedMark", mark.gameObject);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 0f));
            return row;
        }

        static NotesCard Notes(Transform parent)
        {
            var card = Tile("Notes", parent);
            Column(card, Pad(0), 0f);
            var line = Node("Line", card);
            Size(line, height: 48f);
            var button = Pressable(line, HitArea(line), 0.6f);
            Row(line, Pad(14, 12, 0, 0), 10f);
            var icon = Icon("Icon", line, Icons.Info, 22f, Theme.SecondaryLabel);
            var title = Label("Title", line, "", TextStyle.Subhead, Theme.Label, wrap: false);
            Size(title, width: 0f, flexibleWidth: 1f);
            var chevron = Icon("Chevron", line, Icons.ExpandMore, 24f, Theme.SecondaryLabel);
            var body = Node("Body", card);
            Column(body, Pad(14, 14, 0, 14), 0f);
            var notes = Label("Notes", body, "", TextStyle.Subhead, Theme.SecondaryLabel);

            var component = card.gameObject.AddComponent<NotesCard>();
            SerializedWiring.Set(component, "button", button);
            SerializedWiring.Set(component, "iconText", icon);
            SerializedWiring.Set(component, "titleText", title);
            SerializedWiring.Set(component, "chevron", chevron.rectTransform);
            SerializedWiring.Set(component, "body", body.gameObject);
            SerializedWiring.Set(component, "notesText", notes);
            return component;
        }

        static UploadedPicture Original(Transform parent)
        {
            var rect = Stretch(Node("Original", parent));
            var button = Pressable(rect, HitArea(rect), 1f);

            var frame = Stretch(Node("Frame", rect), 24f, 32f, 24f, 64f);
            var picture = Stretch(Node("Picture", frame)).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            var pictureGroup = picture.gameObject.AddComponent<CanvasGroup>();
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            var corner = Vector2.right;
            var hint = Place(Node("Expand", rect), corner, corner, corner, new Vector2(-16f, 34f), Vector2.one * 36f);
            Fill(hint, Theme.Glass, 18f);
            Stretch(Icon("Icon", hint, Icons.OpenInFull, 18f, Theme.OnGlass).rectTransform);

            var spinner = ActivityIndicator("Spinner", rect, 28f, Theme.SecondaryLabel);
            Place(spinner.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.one * 28f);
            var failure = Label("Failure", rect, "Couldn't load your drawing.\nTap to try again.", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Center);
            Stretch(failure.rectTransform, 24f, 0f, 24f, 0f);

            var original = rect.gameObject.AddComponent<UploadedPicture>();
            SerializedWiring.Set(original, "image", picture);
            SerializedWiring.Set(original, "fitter", fitter);
            SerializedWiring.Set(original, "imageGroup", pictureGroup);
            SerializedWiring.Set(original, "expandHint", hint.gameObject);
            SerializedWiring.Set(original, "spinner", spinner.gameObject);
            SerializedWiring.Set(original, "failure", failure.gameObject);
            SerializedWiring.Set(original, "button", button);
            rect.gameObject.SetActive(false);
            return original;
        }
    }
}
