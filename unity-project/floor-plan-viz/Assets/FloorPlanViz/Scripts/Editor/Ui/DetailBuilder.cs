using FloorPlanViz.Stage;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds a plan's page. <see cref="DetailLayout"/> arranges its two parts, the picture and the panel, to suit the screen.</summary>
    static class DetailBuilder
    {
        internal const float NavHeight = 60f;
        internal const float FootHeight = 34f;
        internal const float RowHeight = 50f;
        const float TallRowHeight = 58f;

        /// <summary>Every bar at the foot of the picture is as tall as this, with the button at its end this far from the edge.</summary>
        const float FootBarHeight = 60f;
        internal const int FootInset = 8;

        const float PanelSide = PanelFrames.Side;
        const float EdgeWidth = 22f;

        /// <summary>How far backgrounds run past the safe area, to the screen's edges.</summary>
        const float Overhang = 200f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;
        static readonly Vector2 Bottom = new(0.5f, 0f);

        public static PlanDetailScreen Build(Transform root, PlanStage stage, PageStack stack, PageZoom zoom)
        {
            var screen = Page<PlanDetailScreen>("PlanDetail", root);
            var layout = screen.gameObject.AddComponent<DetailLayout>();
            HitArea(Stretch(Node("Back", screen.transform), bottom: -Overhang, top: -Overhang));
            SerializedWiring.Set(screen, "layout", layout);

            var standIn = Stretch(Node("StandIn", screen.transform));
            var picture = Stretch(Node("Preview", screen.transform));
            // Before any glass is made, as each sheet looks for the picture it lies over.
            picture.gameObject.AddComponent<GlassBackdrop>();
            var area = Stretch(Node("Stage", screen.transform));
            var column = Stretch(Node("Column", screen.transform));
            column.gameObject.AddComponent<KeyboardAvoider>();
            var panel = Stretch(Node("Panel", column));
            OwnCanvas(panel);
            var glass = Glass(panel, GlassLook.Panel, Corner.Panel);
            glass.raycastTarget = true;
            SerializedWiring.Set(panel.gameObject.AddComponent<DuskInk>(), "sheet", glass);
            var content = Stretch(Node("Content", panel));
            var frames = new PanelFrames(layout, content);

            BuildPicture(standIn, picture, area, screen, stage, stack);
            var doorPill = VastuBuilder.Pill(area);
            var directionBar = VastuBuilder.DirectionBar(area);
            var clock = SunBuilder.Clock(area);
            var shutter = PhotoBuilder.Shutter(area, screen.transform.Find("Stage/NavBar/Modes").GetComponent<SegmentedControl>());
            var levels = Segmented("Levels", area, Track.Glass, vertical: true);
            var left = new Vector2(0f, 0.5f);
            Place((RectTransform)levels.transform, left, left, left, new Vector2(16f, 0f), Vector2.zero);
            var (menu, eye) = Menu(area, screen.transform);
            var compare = CompareBar(area);
            var look = VersionBar(area);
            var photoFrame = PhotoBuilder.Frame(area);

            var tabs = Segmented("Tabs", column, Track.Glass, hasIcons: true);
            OwnCanvas(tabs);
            BuildTabs(frames, tabs, screen, directionBar, clock, shutter, photoFrame);
            var dock = BuildConversation(frames, column, screen);
            var talk = Floating("TalkButton", column, Icons.AutoAwesome, DetailLayout.TabsHeight, 27f, Vector2.right, Vector2.zero);
            talk.GetComponentInChildren<TMP_Text>().color = Theme.Accent;
            SerializedWiring.Set(screen, "talkButton", talk);

            menu.transform.SetAsLastSibling();

            var edge = Place(Node("Edge", screen.transform), Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero, new Vector2(EdgeWidth, -NavHeight));
            HitArea(edge);
            SerializedWiring.Set(edge.gameObject.AddComponent<EdgeSwipe>(), "stack", stack);
            SerializedWiring.Set(screen, "edge", edge.gameObject);

            SerializedWiring.Set(screen, "doorPill", doorPill);
            SerializedWiring.Set(screen, "levelPicker", levels);
            SerializedWiring.Set(screen, "modelMenu", menu);
            SerializedWiring.Set(screen, "compareBar", compare);
            SerializedWiring.Set(screen, "versionBar", look);
            SerializedWiring.Set(layout, "stage", area);
            SerializedWiring.Set(layout, "standIn", standIn);
            SerializedWiring.Set(layout, "picture", picture);
            SerializedWiring.Set(screen, "zoom", zoom);
            SerializedWiring.Set(zoom, "page", screen.GetComponent<CanvasGroup>());
            SerializedWiring.Set(zoom, "pictureArea", standIn);
            SerializedWiring.Set(layout, "panel", panel);
            SerializedWiring.Set(layout, "tabs", (RectTransform)tabs.transform);
            SerializedWiring.Set(layout, "dock", dock);
            SerializedWiring.Set(layout, "talkButton", (RectTransform)talk.transform);
            SerializedWiring.Set(layout, "stageControls", new[]
            {
                (RectTransform)levels.transform, eye, (RectTransform)doorPill.transform, (RectTransform)directionBar.transform, (RectTransform)shutter.transform,
                (RectTransform)compare.transform.GetChild(0), (RectTransform)look.transform.GetChild(0),
            });
            frames.Wire();
            return screen;
        }

        static void BuildTabs(PanelFrames frames, SegmentedControl tabs, PlanDetailScreen screen, GameObject directionBar, SunClock clock, Shutter shutter, PhotoFrame photoFrame)
        {
            var overview = Overview(frames);
            var (room, roomStrip) = Room(frames);
            SerializedWiring.Set(screen, "overview", overview);
            SerializedWiring.Set(screen, "roomPanel", room);
            SerializedWiring.Set(screen, "vastuPanel", VastuBuilder.Panel(frames));
            SerializedWiring.Set(screen, "findingPanel", VastuBuilder.FindingDetail(frames));

            var sunlight = screen.gameObject.AddComponent<SunView>();
            SerializedWiring.Set(sunlight, "clock", clock);
            SerializedWiring.Set(sunlight, "panel", SunBuilder.Panel(frames));
            SerializedWiring.Set(sunlight, "roomPanel", SunBuilder.RoomDetail(frames));
            SerializedWiring.Set(screen, "sun", sunlight);
            SerializedWiring.Set(screen, "notePanel", Note(frames));

            var photos = screen.GetComponent<PhotoView>();
            SerializedWiring.Set(photos, "shutter", shutter);
            SerializedWiring.Set(photos, "frame", photoFrame);
            SerializedWiring.Set(photos, "panel", PhotoBuilder.Panel(frames));
            SerializedWiring.Set(photos, "roomStrip", roomStrip);
            SerializedWiring.Set(screen, "photos", photos);
            SerializedWiring.Set(screen, "direction", VastuBuilder.Question(frames, screen, directionBar));

            SerializedWiring.Set(screen, "header", HeaderBuilder.Plan(frames, tabs));
            SerializedWiring.Set(sunlight, "choices", SunBuilder.Choices(frames));
        }

        static RectTransform BuildConversation(PanelFrames frames, Transform column, PlanDetailScreen screen)
        {
            SerializedWiring.Set(screen, "versionsPanel", HistoryBuilder.Versions(frames));
            var (chat, log) = HistoryBuilder.Chat(frames);
            SerializedWiring.Set(screen, "chatPanel", chat);
            SerializedWiring.Set(screen, "chatsPanel", HistoryBuilder.Chats(frames));

            var dock = Place(Node("Dock", column), Vector2.zero, Vector2.right, Bottom, Vector2.zero, Vector2.zero);
            OwnCanvas(dock);
            Column(dock, Pad(0), 0f);
            FitContent(dock, horizontal: false, vertical: true);
            var (composer, history) = ChatBuilder.Composer(dock, ChatInk.OnPaper);

            var conversation = screen.gameObject.AddComponent<ChatView>();
            SerializedWiring.Set(conversation, "log", log);
            SerializedWiring.Set(conversation, "composer", composer);
            SerializedWiring.Set(screen, "chat", conversation);
            SerializedWiring.Set(screen, "chatsButton", history);
            return dock;
        }

        /// <param name="standIn">Where the floor plan goes, under the live picture.</param>
        static void BuildPicture(RectTransform standIn, RectTransform live, RectTransform area, PlanDetailScreen screen, PlanStage stage, PageStack stack)
        {
            var outline = Stretch(Node("Outline", standIn), 64f, PlanDetailScreen.OutlineFoot, 64f, 64f).gameObject.AddComponent<PlanOutlineGraphic>();
            var outlineGroup = outline.gameObject.AddComponent<CanvasGroup>();
            var name = Label("Name", outline.transform, "", TextStyle.Footnote, Theme.Label, TextAlignmentOptions.Center);
            name.fontWeight = FontWeight.Medium;
            Place(name.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.zero);
            var labels = outline.gameObject.AddComponent<PlanLabels>();
            SerializedWiring.Set(labels, "outline", outline);
            SerializedWiring.Set(labels, "template", name);

            var picture = live.gameObject.AddComponent<RawImage>();
            picture.enabled = false;
            var preview = picture.gameObject.AddComponent<PlanPreview>();
            SerializedWiring.Set(preview, "stage", stage);
            SerializedWiring.Set(preview, "stack", stack);
            SerializedWiring.Set(preview, "clearArea", area);
            var photo = Stretch(Node("Photo", live)).gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            // The model fades out from behind it.
            photo.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            photo.enabled = false;
            SerializedWiring.Set(preview, "photo", photo);
            SerializedWiring.Set(preview, "photoMaterial", MaterialFactory.PhotoPrint("PhotoPrint"));
            var original = Original(area);
            var photos = screen.gameObject.AddComponent<PhotoView>();
            SerializedWiring.Set(photos, "walkControls", HudBuilder.WalkControls(area, new Vector2(92f, 168f)));

            SerializedWiring.Set(screen, "stageBar", Bar(area));
            SerializedWiring.Set(screen, "preview", preview);
            SerializedWiring.Set(screen, "outline", outline);
            SerializedWiring.Set(screen, "outlineGroup", outlineGroup);
            SerializedWiring.Set(screen, "wheel", VastuBuilder.Wheel(outline));
            SerializedWiring.Set(screen, "original", original);
        }

        static StageBar Bar(Transform area)
        {
            var rect = Place(Node("NavBar", area), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, NavHeight));
            OwnCanvas(rect);
            var left = new Vector2(0f, 0.5f);
            var pill = Place(Node("PlanPill", rect), left, left, left, new Vector2(16f, 0f), Vector2.one * FloatingControl);
            var sheet = Glass(pill, GlassLook.Control, Corner.Round);
            sheet.raycastTarget = true;
            Row(pill, Pad(0), 0f);
            var back = PillPart("BackButton", pill);
            Size(back, width: FloatingControl, height: FloatingControl);
            Stretch(Icon("Icon", back.transform, Icons.ChevronLeft, 28f, Theme.Brand).rectTransform);
            var divider = PillDivider(pill);
            var plan = PillPart("NameButton", pill);
            Size(plan, width: 0f, height: FloatingControl, flexibleWidth: 1f);
            Row(plan, Pad(12, 11, 0, 0), 4f);
            var name = Serif("Name", plan.transform, 22f, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            Size(name, width: 0f, flexibleWidth: 1f);
            var arrow = Icon("Arrow", plan.transform, Icons.ExpandMore, 20f, Theme.Brand);
            InkFollows(sheet);

            var views = Segmented("Views", rect, Track.Glass);
            var modes = Segmented("Modes", rect, Track.Glass);
            foreach (var picker in new[] { views, modes })
                Place((RectTransform)picker.transform, Middle, Middle, Middle, Vector2.zero, new Vector2(234f, FloatingControl));
            var (ar, words) = EndButton("ArButton", rect, "View in AR", ButtonStyle.GlassPrimary);
            var (model, modelWords) = EndButton("ModelButton", rect, "View in 3D", ButtonStyle.GlassSecondary);
            model.gameObject.SetActive(false);

            var bar = rect.gameObject.AddComponent<StageBar>();
            SerializedWiring.Set(bar, "backButton", back);
            SerializedWiring.Set(bar, "pill", pill);
            SerializedWiring.Set(bar, "divider", divider.gameObject);
            SerializedWiring.Set(bar, "nameButton", plan);
            SerializedWiring.Set(bar, "nameText", name);
            SerializedWiring.Set(bar, "nameArrow", arrow.gameObject);
            SerializedWiring.Set(bar, "viewPicker", views);
            SerializedWiring.Set(bar, "modePicker", modes);
            SerializedWiring.Set(bar, "arButton", ar);
            SerializedWiring.Set(bar, "arText", words);
            SerializedWiring.Set(bar, "modelButton", model);
            SerializedWiring.Set(bar, "modelText", modelWords);
            return bar;
        }

        /// <summary>The button at the end of the bar over the picture.</summary>
        static (Button button, TMP_Text words) EndButton(string name, Transform bar, string label, ButtonStyle style)
        {
            var right = new Vector2(1f, 0.5f);
            var button = TextButton(name, bar, label, style, Icons.ViewInAr, FloatingControl);
            Place((RectTransform)button.transform, right, right, right, new Vector2(-16f, 0f), new Vector2(136f, FloatingControl));
            var words = button.GetComponentsInChildren<TMP_Text>()[1];
            words.fontSize = 15f;
            var layout = words.transform.parent.GetComponent<HorizontalLayoutGroup>();
            (layout.padding, layout.spacing) = (Pad(8, 10, 0, 0), 6f);
            return (button, words);
        }

        /// <summary>The eye on the picture and the card of switches it grows into.</summary>
        static (ModelMenu menu, RectTransform eye) Menu(RectTransform area, Transform page)
        {
            var eye = Floating("EyeButton", area, Icons.Visibility, FloatingControl, 23f, Vector2.right, Vector2.zero);
            var menu = Page<ModelMenu>("ModelMenu", page);
            var dismiss = Stretch(Node("Dismiss", menu.transform));
            var dismissArea = Pressable(dismiss, HitArea(dismiss), 1f);
            var corner = Place(Node("Corner", menu.transform), Vector2.right, Vector2.right, Middle, Vector2.zero, Vector2.zero);
            var card = Place(Node("Card", corner), Middle, Middle, Vector2.right, Vector2.zero, new Vector2(262f, 0f));
            Turning(Glass(card, GlassLook.Popup, Corner.Panel)).raycastTarget = true;
            Column(card, Pad(0, 0, 8, 8), 0f);
            FitContent(card, horizontal: false, vertical: true);

            SerializedWiring.Set(menu, "furniture", Option(card, Icons.Weekend, "Furniture"));
            SerializedWiring.Set(menu, "roof", Option(card, Icons.Roofing, "Roof"));
            SerializedWiring.Set(menu, "labels", Option(card, Icons.Label, "Room names"));
            SerializedWiring.Set(menu, "spread", Option(card, Icons.Layers, "Spread the floors"));
            SerializedWiring.Set(menu, "thumbs", Option(card, Icons.Gamepad, "Thumbstick"));
            var end = Node("End", card);
            Column(end, Pad(0), 0f);
            Spacer(end, 6f);
            Separator(end, 18f);
            Spacer(end, 6f);
            var reset = OverlayBuilder.MenuItem("ResetButton", end, Icons.RestartAlt, "Reset the view").GetComponent<Button>();

            SerializedWiring.Set(menu, "area", area);
            SerializedWiring.Set(menu, "eyeButton", eye);
            SerializedWiring.Set(menu, "dismissArea", dismissArea);
            SerializedWiring.Set(menu, "resetButton", reset);
            SerializedWiring.Set(menu, "slidingPanel", card);
            SerializedWiring.Set(menu, "scaleFrom", 0.2f);
            SerializedWiring.Set(menu, "corner", corner);
            SerializedWiring.Set(menu, "card", card);
            menu.gameObject.SetActive(false);
            return (menu, (RectTransform)eye.transform);
        }

        static ToggleSwitch Option(Transform card, string glyph, string name)
        {
            var row = OverlayBuilder.MenuLine(name, card);
            OverlayBuilder.MenuWords(row, glyph, name);
            return Switch("Switch", row);
        }

        /// <summary>The app's one bar of glass at the foot of the picture, for what the open tab needs there.</summary>
        internal static RectTransform FootBar(string name, Transform parent, RectOffset padding, float spacing)
        {
            var bar = Place(Node(name, parent), Bottom, Bottom, Bottom, new Vector2(0f, FootHeight), new Vector2(0f, FootBarHeight));
            OwnCanvas(bar);
            Glass(bar, GlassLook.Bar, Corner.Round).raycastTarget = true;
            Row(bar, padding, spacing, TextAnchor.MiddleCenter);
            FitContent(bar, horizontal: true, vertical: false);
            return bar;
        }

        /// <summary>A filled button for a bar at the foot of the picture.</summary>
        internal static Button FootButton(string name, Transform bar, string words, float width, string icon = null)
        {
            var button = TextButton(name, bar, words, ButtonStyle.GlassPrimary, icon, FloatingControl);
            Size(button, width: width, height: FloatingControl);
            button.GetComponentsInChildren<TMP_Text>()[^1].fontSize = 15f;
            return button;
        }

        static CompareBar CompareBar(Transform parent)
        {
            var screen = Page<CompareBar>("CompareBar", parent);
            var bar = FootBar("Bar", screen.transform, Pad(4, 20, 0, 0), 16f);
            var sides = Segmented("Sides", bar, Track.Bar);
            Size(sides, width: 176f, height: 52f, flexibleWidth: 0f);
            var done = Link("DoneButton", bar, "Done", TextStyle.Body, 44f);
            InkFollows(bar.GetComponent<GlassPanel>());
            SerializedWiring.Set(screen, "slidingPanel", bar);
            SerializedWiring.Set(screen, "slideFrom", new Vector2(0f, -30f));
            SerializedWiring.Set(screen, "sides", sides);
            SerializedWiring.Set(screen, "doneButton", done);
            screen.gameObject.SetActive(false);
            return screen;
        }

        static VersionBar VersionBar(Transform parent)
        {
            var screen = Page<VersionBar>("VersionBar", parent);
            var bar = FootBar("Bar", screen.transform, Pad(22, FootInset, 0, 0), 14f);
            var name = Label("Name", bar, "", TextStyle.Subhead, Theme.Label, wrap: false);
            name.fontWeight = FontWeight.SemiBold;
            var back = Link("BackButton", bar, "Back to current", height: 44f);
            var use = FootButton("UseButton", bar, "Use this version", 150f);
            InkFollows(bar.GetComponent<GlassPanel>());
            SerializedWiring.Set(screen, "slidingPanel", bar);
            SerializedWiring.Set(screen, "slideFrom", new Vector2(0f, -30f));
            SerializedWiring.Set(screen, "nameText", name);
            SerializedWiring.Set(screen, "backButton", back);
            SerializedWiring.Set(screen, "useButton", use);
            screen.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>A glass disc with an icon, for a control that sits on the picture.</summary>
        static Button Floating(string name, Transform parent, string glyph, float size, float iconSize, Vector2 corner, Vector2 offset)
        {
            var button = GlassButton(name, parent, glyph, size, iconSize);
            Place((RectTransform)button.transform, corner, corner, corner, offset, Vector2.one * size);
            return button;
        }

        static OverviewPanel Overview(PanelFrames frames)
        {
            var rect = Stretch(Node("Overview", frames.Layer("Overview")));
            OwnCanvas(rect);
            var panel = rect.gameObject.AddComponent<OverviewPanel>();
            var cover = Place(Node("Cover", rect), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 218f)).gameObject.AddComponent<CoverPicture>();
            cover.raycastTarget = false;
            SerializedWiring.Set(cover, "radius", Corner.Panel);
            var (scroll, content) = frames.Body(rect, PlanHeader.Height);

            var count = Heading(content, "Rooms");
            var rooms = ListCard("Rooms", content);
            var room = RoomItem(rooms);

            Heading(content, "Furniture");
            var furniture = Card("Furniture", content);
            Row(furniture, Pad(CardInset, 8, 8, 8), 10f);
            Icon("Icon", furniture, Icons.Weekend, 22f, Theme.SecondaryLabel);
            var status = Label("Status", furniture, "", TextStyle.Subhead, Theme.Label);
            Size(status, width: 0f, flexibleWidth: 1f);
            var furnish = TextButton("FurnishButton", furniture, "Furnish", ButtonStyle.Secondary, height: SmallButton);
            Size(furnish, width: 92f, height: SmallButton);
            var furnitureMenu = IconButton("MenuButton", furniture, Icons.MoreHoriz, 36f, 22f, Theme.SecondaryLabel, Color.clear);

            Spacer(content, 14f);
            var notes = Notes(content);

            SerializedWiring.Set(panel, "cover", cover);
            SerializedWiring.Set(panel, "body", (RectTransform)scroll.transform.parent);
            SerializedWiring.Set(panel, "roomCount", count);
            SerializedWiring.Set(panel, "roomTemplate", room);
            SerializedWiring.Set(panel, "furnitureText", status);
            SerializedWiring.Set(panel, "furnishButton", furnish);
            SerializedWiring.Set(panel, "furnitureMenuButton", furnitureMenu);
            SerializedWiring.Set(panel, "notes", notes);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static (RoomPanel panel, PhotoStrip strip) Room(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<RoomPanel>("Room");
            Spacer(content, 12f);
            var walk = TextButton("WalkButton", content, "Walk in here", ButtonStyle.Primary, Icons.Walk, FloatingControl);
            walk.gameObject.SetActive(false);
            Spacer(content, 12f);
            var facts = ListCard("Facts", content);
            var sun = Fact(facts, "Sunlight", Icons.Sun, TilePaint.Sun);
            var vastu = Fact(facts, "Vastu", Icons.Explore, TilePaint.Vastu);
            var strip = PhotoBuilder.Strip(content, "Renders", limit: 1, link: "New render");

            var suggested = Heading(content, "Furniture");
            var furniture = ListCard("FurnitureList", content);
            var piece = FurnitureItem(furniture);
            var empty = Label("Empty", Copy("EmptyCopy", content), "Nothing in this room yet.", TextStyle.Subhead, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "walkButton", walk);
            SerializedWiring.Set(panel, "sunRow", sun);
            SerializedWiring.Set(panel, "vastuRow", vastu);
            SerializedWiring.Set(panel, "furnitureCard", furniture.gameObject);
            SerializedWiring.Set(panel, "furnitureTemplate", piece);
            SerializedWiring.Set(panel, "suggestedText", suggested);
            SerializedWiring.Set(panel, "emptyText", empty);
            SerializedWiring.Set(panel, "scroll", scroll);
            return (panel, strip);
        }

        static NotePanel Note(PanelFrames frames)
        {
            var (panel, content, _) = frames.Tab<NotePanel>("Note");
            var (title, note) = Summary(content);
            SerializedWiring.Set(panel, "titleText", title);
            SerializedWiring.Set(panel, "noteText", note);
            return panel;
        }

        /// <summary>A line that says the main thing, with a quieter one under it.</summary>
        internal static (TMP_Text headline, TMP_Text detail) Summary(Transform content)
        {
            var copy = Copy("Summary", content, 14, 0);
            var headline = Label("Headline", copy, "", TextStyle.Headline, Theme.Label);
            Spacer(copy, 3f);
            var detail = Label("Detail", copy, "", TextStyle.Subhead, Theme.SecondaryLabel);
            detail.fontSize = 14f;
            return (headline, detail);
        }

        /// <summary>A quiet title over a part of a panel, with room for something at the end of the line.</summary>
        internal static TMP_Text Heading(Transform parent, string title)
        {
            var row = Node(title + "Heading", parent);
            Row(row, Pad(CardInset, CardInset, 14, 7), 8f);
            var label = Label("Title", row, title, TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            label.fontSize = 14f;
            Size(label, width: 0f, flexibleWidth: 1f);
            var end = Label("Count", row, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            end.fontSize = 14f;
            return end;
        }

        /// <summary>One line of a list: a tinted icon and a name, with whatever is added to it at the end.</summary>
        internal static (RectTransform rect, Button button, Image badge, TMP_Text icon, TMP_Text name, GameObject separator) ListItem(string name, Transform parent)
        {
            var rect = Node(name, parent);
            Size(rect, height: RowHeight);
            var button = RowButton(rect);
            Row(rect, Pad(0), 12f);
            var (badge, icon) = HeaderBuilder.Badge(rect, 34f, 20f);
            var label = Label("Name", rect, "", TextStyle.Body, Theme.Label, wrap: false);
            label.fontSize = 16f;
            Size(label, width: 0f, flexibleWidth: 1f);
            return (rect, button, badge, icon, label, BottomSeparator(rect, 46f));
        }

        /// <summary>The same with a quieter line under the name.</summary>
        internal static (RectTransform rect, Button button, Image badge, TMP_Text icon, TMP_Text name, TMP_Text detail, GameObject separator) TallItem(string item, Transform parent)
        {
            var (rect, button, badge, icon, name, separator) = ListItem(item, parent);
            Size(rect, height: TallRowHeight);
            var copy = Node("Copy", rect);
            copy.SetSiblingIndex(name.transform.GetSiblingIndex());
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            name.transform.SetParent(copy, false);
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            return (rect, button, badge, icon, name, detail, separator);
        }

        /// <summary>The quiet words at the end of a line of a list.</summary>
        internal static TMP_Text Ending(string name, Transform row)
        {
            var text = Label(name, row, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            text.fontSize = 14.5f;
            return text;
        }

        static RoomRow RoomItem(Transform parent)
        {
            var (rect, button, badge, icon, name, separator) = ListItem("RoomRow", parent);
            var area = Ending("Area", rect);
            Icon("Chevron", rect, Icons.ChevronRight, 20f, Theme.TertiaryLabel);
            var row = rect.gameObject.AddComponent<RoomRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "iconBackground", badge);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "areaText", area);
            SerializedWiring.Set(row, "separator", separator);
            return row;
        }

        static FactRow Fact(Transform parent, string title, string glyph, Color colour)
        {
            var (rect, button, badge, icon, name, _) = ListItem(title, parent);
            (badge.color, icon.text, name.text) = (colour, glyph, title);
            Size(name, width: 0f, flexibleWidth: 0.6f);
            var value = Ending("Value", rect);
            Size(value, width: 0f, flexibleWidth: 1f);
            var mark = Icon("Mark", rect, Icons.CheckCircle, 20f, Theme.Green);
            Icon("Chevron", rect, Icons.ChevronRight, 20f, Theme.TertiaryLabel);
            var row = rect.gameObject.AddComponent<FactRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "valueText", value);
            SerializedWiring.Set(row, "markText", mark);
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
            var card = Card("Notes", parent);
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
            Glass(hint, GlassLook.Smoke, Corner.Round);
            Stretch(Icon("Icon", hint, Icons.OpenInFull, 18f, Theme.OnGlass).rectTransform);

            var spinner = ActivityIndicator("Spinner", rect, 28f, Theme.SecondaryLabel);
            Place(spinner.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.one * 28f);
            var failure = Label("Failure", rect, "Couldn't load your drawing.\nTap to try again.", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Center);
            Stretch(failure.rectTransform, 24f, 0f, 24f, 0f);
            failure.gameObject.AddComponent<DuskInk>();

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
