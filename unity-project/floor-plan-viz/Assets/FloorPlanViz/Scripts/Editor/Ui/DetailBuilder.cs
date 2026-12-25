using FloorPlanViz.Stage;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    static class DetailBuilder
    {
        const float MaxWidth = 680f;
        const float NavHeight = 50f;
        const float BottomBarHeight = 78f;
        const float PlanHeight = 330f;
        const float EdgeWidth = 22f;
        const float HomeIndicator = 80f;

        /// <summary>How far the page's background runs past the safe area, so it hides the page beneath it to the screen's edges.</summary>
        const float Overhang = 200f;

        public static PlanDetailScreen Build(Transform root, PlanStage stage, PageStack stack)
        {
            var screen = Page<PlanDetailScreen>("PlanDetail", root);
            Fill(Stretch(Node("Back", screen.transform), bottom: -Overhang, top: -Overhang), Theme.Background);
            var (scroll, content) = Scroll("Scroll", screen.transform, Pad(20, 20, 4, 24), 12f, MaxWidth);
            Stretch((RectTransform)scroll.transform, top: NavHeight, bottom: BottomBarHeight);

            var title = Label("Title", content, "Plan", TextStyle.Title1, Theme.Label);
            title.margin = new Vector4(0f, 0f, 0f, 4f);

            var views = Segmented("Views", content, vertical: false, onGlass: false);
            var levels = Segmented("Levels", content, vertical: false, onGlass: false);

            var planCard = Card("PlanCard", content, 16f, clip: true);
            Size(planCard, height: PlanHeight);
            var outline = Stretch(Node("Outline", planCard), 14f, 14f, 14f, 14f).gameObject.AddComponent<PlanOutlineGraphic>();
            outline.raycastTarget = false;
            var outlineGroup = outline.gameObject.AddComponent<CanvasGroup>();
            var cover = Picture("Cover", planCard, PictureFit.Height, radius: 0f);
            var picture = Stretch(Node("Preview", planCard)).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.enabled = false;
            var preview = picture.gameObject.AddComponent<PlanPreview>();
            SerializedWiring.Set(preview, "stage", stage);
            SerializedWiring.Set(preview, "scroll", scroll);
            SerializedWiring.Set(preview, "stack", stack);
            var original = Original(planCard);

            var stats = Node("Stats", content);
            Row(stats, Pad(0), 10f, TextAnchor.MiddleLeft, expand: true);
            var rooms = Stat(stats, "Rooms");
            var area = Stat(stats, "Floor area");
            var size = Stat(stats, "Footprint");

            var furnitureRow = Node("Furniture", content);
            Row(furnitureRow, Pad(4, 4, 2, 2), 8f);
            Icon("Icon", furnitureRow, Icons.Weekend, 20f, Theme.SecondaryLabel);
            var furniture = Label("Status", furnitureRow, "", TextStyle.Subhead, Theme.SecondaryLabel);
            Size(furniture, width: 0f, flexibleWidth: 1f);

            var furnish = TextButton("FurnishButton", content, "Furnish empty rooms", ButtonStyle.Tinted, Icons.AutoAwesome);
            var clearFurniture = TextButton("ClearFurnitureButton", content, "Remove suggested furniture", ButtonStyle.Gray, Icons.Weekend);

            var roomsSection = Node("RoomsSection", content);
            Column(roomsSection, Pad(0), 0f);
            SectionHeader(roomsSection, "Rooms");
            var roomList = Card("RoomList", roomsSection, clip: true);
            Column(roomList, Pad(0), 0f);
            var roomRow = BuildRoomRow(roomList);

            var notesSection = Node("NotesSection", content);
            Column(notesSection, Pad(0), 0f);
            SectionHeader(notesSection, "Notes from the model");
            var notesCard = Card("NotesCard", notesSection);
            Column(notesCard, Pad(16, 16, 14, 14), 0f);
            var notes = Label("Notes", notesCard, "", TextStyle.Subhead, Theme.SecondaryLabel);

            var (back, more, navTitle) = NavBar(screen.transform, scroll);
            var view = BottomBar(screen.transform);
            var edge = Place(Node("Edge", screen.transform), Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero, new Vector2(EdgeWidth, -NavHeight));
            HitArea(edge);
            SerializedWiring.Set(edge.gameObject.AddComponent<EdgeSwipe>(), "stack", stack);

            SerializedWiring.Set(screen, "backButton", back);
            SerializedWiring.Set(screen, "moreButton", more);
            SerializedWiring.Set(screen, "navTitle", navTitle);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "levelPicker", levels);
            SerializedWiring.Set(screen, "viewPicker", views);
            SerializedWiring.Set(screen, "preview", preview);
            SerializedWiring.Set(screen, "cover", cover);
            SerializedWiring.Set(screen, "outline", outline);
            SerializedWiring.Set(screen, "outlineGroup", outlineGroup);
            SerializedWiring.Set(screen, "original", original);
            SerializedWiring.Set(screen, "roomsValue", rooms.gameObject.AddComponent<CountUp>());
            SerializedWiring.Set(screen, "areaValue", area.gameObject.AddComponent<CountUp>());
            SerializedWiring.Set(screen, "sizeValue", size);
            SerializedWiring.Set(screen, "furnitureText", furniture);
            SerializedWiring.Set(screen, "furnishButton", furnish);
            SerializedWiring.Set(screen, "clearFurnitureButton", clearFurniture);
            SerializedWiring.Set(screen, "roomGroup", roomList);
            SerializedWiring.Set(screen, "roomTemplate", roomRow);
            SerializedWiring.Set(screen, "notesSection", notesSection.gameObject);
            SerializedWiring.Set(screen, "notesText", notes);
            SerializedWiring.Set(screen, "viewButton", view);
            SerializedWiring.Set(screen, "scroll", scroll);
            return screen;
        }

        static UploadedPicture Original(Transform card)
        {
            var rect = Stretch(Node("Original", card));
            var button = Pressable(rect, HitArea(rect), 1f);

            var frame = Stretch(Node("Frame", rect), 10f, 10f, 10f, 10f);
            var picture = Stretch(Node("Picture", frame)).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.raycastTarget = false;
            var pictureGroup = picture.gameObject.AddComponent<CanvasGroup>();
            var fitter = picture.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;

            var corner = Vector2.right;
            var hint = Place(Node("Expand", rect), corner, corner, corner, new Vector2(-12f, 12f), Vector2.one * 32f);
            Fill(hint, Theme.Glass, 16f);
            Stretch(Icon("Icon", hint, Icons.OpenInFull, 17f, Theme.OnGlass).rectTransform);

            var middle = Vector2.one * 0.5f;
            var spinner = ActivityIndicator("Spinner", rect, 28f, Theme.SecondaryLabel);
            Place(spinner.rectTransform, middle, middle, middle, Vector2.zero, Vector2.one * 28f);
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

        static TMP_Text Stat(Transform parent, string caption)
        {
            var tile = Card(caption, parent);
            Size(tile, width: 0f, flexibleWidth: 1f);
            Column(tile, Pad(14, 10, 12, 12), 2f);
            var value = Label("Value", tile, "–", TextStyle.Title3, Theme.Label, wrap: false);
            Label("Caption", tile, caption, TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            return value;
        }

        static RoomRow BuildRoomRow(Transform parent)
        {
            var rect = Node("RoomRow", parent);
            Size(rect, height: 56f);
            Fill(rect, Theme.Surface);
            Row(rect, Pad(14, 16, 0, 0), 12f);

            var badge = Node("Badge", rect);
            Size(badge, width: 32f, height: 32f);
            var badgeFill = Fill(badge, Theme.Fill, 8f);
            var icon = Icon("Icon", badge, Icons.Category, 19f, new Color(0f, 0f, 0f, 0.6f));
            Stretch(icon.rectTransform);

            var copy = Node("Copy", rect);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "Room", TextStyle.Body, Theme.Label, wrap: false);
            var type = Label("Type", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var area = Label("Area", rect, "", TextStyle.Body, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            var separator = BottomSeparator(rect, 14f + 32f + 12f);

            var row = rect.gameObject.AddComponent<RoomRow>();
            SerializedWiring.Set(row, "iconBackground", badgeFill);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "typeText", type);
            SerializedWiring.Set(row, "areaText", area);
            SerializedWiring.Set(row, "separator", separator);
            return row;
        }

        static (UnityEngine.UI.Button back, UnityEngine.UI.Button more, TMP_Text title) NavBar(Transform parent, MomentumScroll scroll)
        {
            var (bar, title) = NavigationBar(parent, scroll, NavHeight, 36f);
            var back = TextButton("BackButton", bar, "Plans", ButtonStyle.Plain, Icons.ChevronLeft, NavHeight, 0f);
            back.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
            back.gameObject.AddComponent<PressFeedback>();
            var backRect = (RectTransform)back.transform;
            Place(backRect, Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero, new Vector2(110f, 0f));
            var backContent = backRect.Find("Content").GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            backContent.padding = Pad(6, 0, 0, 0);
            backContent.spacing = 0f;
            backContent.childAlignment = TextAnchor.MiddleLeft;
            backRect.Find("Content/Icon").GetComponent<TMP_Text>().fontSize = 30f;

            var more = IconButton("MoreButton", bar, Icons.MoreHoriz, 30f, 22f, Theme.Accent, Theme.AccentTint);
            Place((RectTransform)more.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), Vector2.one * 30f);

            return (back, more, title);
        }

        static UnityEngine.UI.Button BottomBar(Transform parent)
        {
            var bar = Place(Node("BottomBar", parent), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, BottomBarHeight));
            OwnCanvas(bar);
            Fill(Stretch(Node("Back", bar), bottom: -HomeIndicator), Theme.Background).raycastTarget = true;
            var column = Stretch(Node("Column", bar));
            Column(column, Pad(20, 20, 12, 16), 0f, TextAnchor.UpperCenter);
            Responsive(column, MaxWidth, 20);
            Fill(Place(Node("Separator", bar), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, Hairline)), Theme.Separator);
            return TextButton("ViewButton", column, "View in AR", ButtonStyle.Filled, Icons.ViewInAr);
        }
    }
}
