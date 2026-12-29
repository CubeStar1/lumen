using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;
using UButton = UnityEngine.UI.Button;

namespace FloorPlanViz.Editor
{
    static class OverlayBuilder
    {
        const float SheetWidth = 520f;
        const float AlertWidth = 320f;
        const float SheetSlide = -260f;
        const float AlertScale = 1.12f;
        const float MenuWidth = 262f;
        const float MenuRowHeight = 46f;
        const float MenuScale = 0.72f;

        static ScreenSnapshot snapshot;

        /// <summary>Lays down the picture of the screen that the glass of everything built after it shows.</summary>
        public static void Prepare(Transform root)
        {
            var layer = Stretch(Node("ScreenBehind", root));
            layer.gameObject.AddComponent<GlassBackdrop>();
            snapshot = layer.gameObject.AddComponent<ScreenSnapshot>();
        }

        public static SettingsSheet Settings(Transform root)
        {
            var (screen, safe, dismiss) = Overlay<SettingsSheet>("SettingsSheet", root, Theme.Scrim);
            var (host, card) = Sheet(safe);
            Heading(card, "Appearance");
            var look = Segmented("Look", card, Track.Panel);
            Spacer(card, 4f);
            Heading(card, "Server", "The computer running the Floor Plan backend. It needs to be on the same Wi-Fi as this device.");
            var field = TextField("ServerField", card, "http://192.168.1.10:8000", multiline: false, height: LargeButton);
            field.keyboardType = TouchScreenKeyboardType.URL;
            var badge = Connection(card);
            var (test, done) = ButtonPair(card, "Test connection", "Done", "TestButton", "DoneButton");

            Wire(screen, host, new Vector2(0f, SheetSlide));
            SerializedWiring.Set(screen, "lookSwitch", look);
            SerializedWiring.Set(screen, "serverField", field);
            SerializedWiring.Set(screen, "testButton", test);
            SerializedWiring.Set(screen, "doneButton", done);
            SerializedWiring.Set(screen, "dismissArea", dismiss);
            SerializedWiring.Set(screen, "status", badge);
            return screen;
        }

        static ConnectionBadge Connection(Transform parent)
        {
            var rect = Node("Connection", parent);
            Size(rect, height: 26f);
            Row(rect, Pad(0), 7f);
            var badge = rect.gameObject.AddComponent<ConnectionBadge>();
            SerializedWiring.Set(badge, "dot", Circle("Dot", rect, 8f, Theme.TertiaryLabel));
            SerializedWiring.Set(badge, "label", Label("Label", rect, "Connecting…", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false));
            return badge;
        }

        public static PopoverMenu Menu(Transform root)
        {
            var (screen, safe, dismiss) = Overlay<PopoverMenu>("Menu", root, Color.black.WithAlpha(0.08f));
            var middle = Vector2.one * 0.5f;
            var origin = Place(Node("Origin", safe), middle, middle, middle, Vector2.zero, Vector2.zero);
            var panel = Place(Node("Panel", origin), middle, middle, Vector2.one, Vector2.zero, new Vector2(MenuWidth, 0f));
            Turning(Glass(panel, GlassLook.Menu, Corner.Panel)).raycastTarget = true;
            Column(panel, Pad(0, 0, 8, 8), 0f);
            FitContent(panel, horizontal: false, vertical: true);

            Wire(screen, panel, Vector2.zero, MenuScale);
            SerializedWiring.Set(screen, "origin", origin);
            SerializedWiring.Set(screen, "panel", panel);
            SerializedWiring.Set(screen, "list", panel);
            SerializedWiring.Set(screen, "rowTemplate", MenuItem("Row", panel, Icons.Edit, ""));
            SerializedWiring.Set(screen, "dismissArea", dismiss);
            return screen;
        }

        /// <summary>A choice in a menu: an icon and what it does.</summary>
        internal static MenuRow MenuItem(string name, Transform parent, string glyph, string words)
        {
            var rect = MenuLine(name, parent);
            var button = RowButton(rect);
            var (icon, label) = MenuWords(rect, glyph, words);
            var detail = Label("Detail", rect, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            detail.gameObject.SetActive(false);
            var row = rect.gameObject.AddComponent<MenuRow>();
            var line = Node("Separator", rect);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(line, Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-36f, Hairline));
            Fill(line, Theme.Separator);
            line.gameObject.SetActive(false);
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "labelText", label);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "separator", line.gameObject);
            return row;
        }

        internal static RectTransform MenuLine(string name, Transform parent)
        {
            var rect = Node(name, parent);
            Size(rect, height: MenuRowHeight);
            Row(rect, Pad(18, 18, 0, 0), 13f);
            return rect;
        }

        internal static (TMP_Text icon, TMP_Text label) MenuWords(Transform line, string glyph, string words)
        {
            var icon = Icon("Icon", line, glyph, 22f, Theme.Brand);
            var label = Label("Label", line, words, TextStyle.Body, Theme.Label, wrap: false);
            label.fontSize = 16f;
            Size(label, width: 0f, flexibleWidth: 1f);
            return (icon, label);
        }

        public static PromptDialog Prompt(Transform root)
        {
            var (screen, safe, _) = Overlay<PromptDialog>("PromptDialog", root, Theme.Scrim);
            var card = Alert(safe);
            var copy = Copy("Copy", card);
            var title = Label("Title", copy, "Rename", TextStyle.Headline, Theme.Label);
            Spacer(copy, 5f);
            var message = Label("Message", copy, "", TextStyle.Subhead, Theme.SecondaryLabel);
            var field = TextField("Field", card, "Name", multiline: false, height: LargeButton);
            var (cancel, confirm) = ButtonPair(card, "Cancel", "Save", "CancelButton", "ConfirmButton");
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>();

            Wire(screen, card, Vector2.zero, AlertScale);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "messageText", message);
            SerializedWiring.Set(screen, "field", field);
            SerializedWiring.Set(screen, "cancelButton", cancel);
            SerializedWiring.Set(screen, "confirmButton", confirm);
            SerializedWiring.Set(screen, "confirmLabel", confirmLabel);
            SerializedWiring.Set(screen, "confirmFill", confirm.GetComponent<Image>());
            return screen;
        }

        public static PictureViewer Picture(Transform root)
        {
            var screen = Page<PictureViewer>("PictureViewer", root);
            var backdrop = Fill(Stretch(Node("Backdrop", screen.transform)), Color.black);
            var panel = Stretch(Node("Panel", screen.transform));
            HitArea(panel);
            var middle = Vector2.one * 0.5f;
            var picture = Place(Node("Picture", panel), middle, middle, middle, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            var zoom = panel.gameObject.AddComponent<PinchZoom>();
            SerializedWiring.Set(zoom, "picture", picture);

            var safe = SafeArea(screen.transform);
            var bar = Place(Node("Bar", safe), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f));
            var controls = bar.gameObject.AddComponent<CanvasGroup>();
            var titleBack = Place(Node("TitleBack", bar), middle, middle, middle, Vector2.zero, new Vector2(0f, FloatingControl));
            Glass(titleBack, GlassLook.Smoke, Corner.Round);
            Row(titleBack, Pad(18, 18, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(titleBack, horizontal: true, vertical: false);
            var title = Label("Title", titleBack, "", TextStyle.Headline, Theme.OnGlass, TextAlignmentOptions.Center, wrap: false);
            var close = SmokeButton("CloseButton", bar, Icons.Close, FloatingControl, 23f);
            var right = new Vector2(1f, 0.5f);
            Place((RectTransform)close.transform, right, right, right, new Vector2(-16f, 0f), Vector2.one * FloatingControl);

            Wire(screen, panel, Vector2.zero, 0.94f);
            SerializedWiring.Set(screen, "zoom", zoom);
            SerializedWiring.Set(screen, "backdrop", backdrop);
            SerializedWiring.Set(screen, "controls", controls);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "closeButton", close);
            return screen;
        }

        public static ProcessingOverlay Processing(Transform root)
        {
            var screen = Page<ProcessingOverlay>("Processing", root);
            HitArea(Stretch(Node("Blocker", screen.transform)));
            var content = Stretch(Node("Content", screen.transform));
            var group = content.gameObject.AddComponent<CanvasGroup>();
            Fill(Stretch(Node("Scrim", content)), Theme.Scrim);
            var card = Alert(SafeArea(content));
            var spinnerRow = Copy("SpinnerRow", card);
            Row(Node("Line", spinnerRow), Pad(0), 0f);
            ActivityIndicator("Spinner", spinnerRow.GetChild(0), 30f, Theme.Accent);
            var copy = Copy("Copy", card);
            var title = Label("Title", copy, "Working", TextStyle.Headline, Theme.Label);
            Spacer(copy, 5f);
            var stage = Label("Stage", copy, "", TextStyle.Subhead, Theme.SecondaryLabel);
            var cancel = TextButton("CancelButton", card, "Cancel", ButtonStyle.Secondary);

            SerializedWiring.Set(screen, "behind", snapshot);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "stageText", stage);
            SerializedWiring.Set(screen, "content", group);
            SerializedWiring.Set(screen, "cancelButton", cancel);
            return screen;
        }

        /// <summary>White type over the dark 3D scene, low on the screen so the model has the middle to itself.</summary>
        public static GenerationScreen Generation(Transform root)
        {
            var screen = Page<GenerationScreen>("Generation", root);
            HitArea(Stretch(Node("Blocker", screen.transform)));
            var safe = SafeArea(screen.transform);
            var (working, workingColumn) = Words("Working", safe);
            var title = Label("Title", workingColumn, "", TextStyle.Title1, Theme.OnGlass, TextAlignmentOptions.Center);

            var stageRow = Node("StageRow", workingColumn);
            Size(stageRow, height: 24f);
            var stage = Label("Stage", stageRow, "", TextStyle.Body, Theme.OnGlass.WithAlpha(0.72f), TextAlignmentOptions.Center, wrap: false);
            Stretch(stage.rectTransform);

            var barRow = Node("BarRow", workingColumn);
            Size(barRow, height: 20f);
            var track = Place(Node("Track", barRow), Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(230f, 4f));
            Fill(track, Color.white.WithAlpha(0.16f), 2f);
            var fill = Place(Node("Fill", track), Vector2.zero, Vector2.up, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Fill(fill, Theme.Hologram, 2f);

            var elapsed = Label("Elapsed", workingColumn, "", TextStyle.Footnote, Theme.OnGlass.WithAlpha(0.5f), TextAlignmentOptions.Center, wrap: false);
            var cancelRow = Node("CancelRow", workingColumn);
            Row(cancelRow, Pad(0, 0, 8, 0), 0f, TextAnchor.MiddleCenter);
            var cancel = TextButton("CancelButton", cancelRow, "Cancel", ButtonStyle.Smoke);
            Size(cancel, width: 120f, height: LargeButton);

            var (ready, readyColumn) = Words("Ready", safe);
            ready.blocksRaycasts = false;
            var readyTitle = Label("Title", readyColumn, "", TextStyle.LargeTitle, Theme.OnGlass, TextAlignmentOptions.Center);
            var readyDetail = Label("Detail", readyColumn, "", TextStyle.Body, Theme.OnGlass.WithAlpha(0.72f), TextAlignmentOptions.Center);
            Spacer(readyColumn, 56f);

            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "stageText", stage);
            SerializedWiring.Set(screen, "elapsedText", elapsed);
            SerializedWiring.Set(screen, "barFill", fill);
            SerializedWiring.Set(screen, "working", working);
            SerializedWiring.Set(screen, "ready", ready);
            SerializedWiring.Set(screen, "readyTitle", readyTitle);
            SerializedWiring.Set(screen, "readyDetail", readyDetail);
            SerializedWiring.Set(screen, "cancelButton", cancel);
            return screen;
        }

        static (CanvasGroup group, RectTransform column) Words(string name, RectTransform safe)
        {
            var column = Place(Node(name, safe), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, 30f), Vector2.zero);
            Column(column, Pad(24), 8f, TextAnchor.LowerCenter);
            FitContent(column, horizontal: false, vertical: true);
            return (column.gameObject.AddComponent<CanvasGroup>(), column);
        }

        public static Toast ToastBanner(Transform root)
        {
            var screen = Page<Toast>("Toast", root);
            var safe = SafeArea(screen.transform);

            var host = Place(Node("Host", safe), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            Column(host, Pad(16, 16, 10, 0), 0f);
            Responsive(host, 460f, 16);
            FitContent(host, horizontal: false, vertical: true);

            var card = Node("Card", host);
            Turning(Glass(card, GlassLook.Menu, Corner.Panel));
            Row(card, Pad(16, 8, 8, 8), 10f);
            var icon = Icon("Icon", card, Icons.CheckCircle, 23f, Theme.Green);
            var message = Label("Message", card, "", TextStyle.Subhead, Theme.Label);
            message.fontWeight = FontWeight.Medium;
            Size(message, width: 0f, height: SmallButton, flexibleWidth: 1f);
            var action = TextButton("ActionButton", card, "", ButtonStyle.Secondary, height: SmallButton);
            Size(action, width: 88f, height: SmallButton);
            var actionLabel = action.GetComponentInChildren<TMP_Text>();

            Wire(screen, host, new Vector2(0f, 60f));
            SerializedWiring.Set(screen, "actionButton", action);
            SerializedWiring.Set(screen, "actionLabel", actionLabel);
            SerializedWiring.Set(screen, "iconText", icon);
            SerializedWiring.Set(screen, "messageText", message);
            return screen;
        }

        static (T screen, RectTransform safe, UButton dismiss) Overlay<T>(string name, Transform root, Color scrim) where T : AppScreen
        {
            var screen = Page<T>(name, root);
            var backdrop = Stretch(Node("Scrim", screen.transform));
            var image = Fill(backdrop, scrim);
            var dismiss = Pressable(backdrop, image, 1f);
            dismiss.transition = Selectable.Transition.None;
            var safe = SafeArea(screen.transform);
            safe.gameObject.AddComponent<KeyboardAvoider>();
            return (screen, safe, dismiss);
        }

        static RectTransform SafeArea(Transform parent)
        {
            var safe = Stretch(Node("Safe", parent));
            safe.gameObject.AddComponent<SafeAreaPanel>();
            return safe;
        }

        static RectTransform BottomHost(RectTransform safe, float maxWidth, int side)
        {
            var host = Place(Node("Host", safe), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            Column(host, Pad(side, side, 0, side), 8f);
            Responsive(host, maxWidth, side);
            FitContent(host, horizontal: false, vertical: true);
            return host;
        }

        /// <summary>A dialog that comes up from the foot of the screen, clear of its edges.</summary>
        static (RectTransform host, RectTransform card) Sheet(RectTransform safe)
        {
            var host = BottomHost(safe, SheetWidth, 12);
            var card = Node("Card", host);
            Turning(Glass(card, GlassLook.Popup, Corner.Panel)).raycastTarget = true;
            Column(card, Pad(16, 16, 20, 16), 12f);
            return (host, card);
        }

        /// <summary>A dialog in the middle of the screen: words on the left, then its buttons.</summary>
        static RectTransform Alert(RectTransform safe)
        {
            var card = Place(Node("Card", safe), Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(AlertWidth, 0f));
            Turning(Glass(card, GlassLook.Popup, Corner.Panel)).raycastTarget = true;
            Column(card, Pad(16, 16, 22, 16), 16f);
            FitContent(card, horizontal: false, vertical: true);
            return card;
        }

        static void Heading(Transform card, string title, string detail = null)
        {
            var block = Node("Heading", card);
            Column(block, Pad(CardInset, CardInset, 0, 2), 4f);
            Label("Title", block, title, TextStyle.Title3, Theme.Label);
            if (detail != null)
                Label("Detail", block, detail, TextStyle.Subhead, Theme.SecondaryLabel);
        }

        /// <summary>A dialog's two buttons, side by side.</summary>
        static (UButton secondary, UButton primary) ButtonPair(Transform parent, string secondary, string primary, string secondaryName, string primaryName)
        {
            var row = Node("Buttons", parent);
            Row(row, Pad(0, 0, 2, 0), 8f, TextAnchor.MiddleCenter, expand: true);
            var pair = (TextButton(secondaryName, row, secondary, ButtonStyle.Secondary), TextButton(primaryName, row, primary, ButtonStyle.Primary));
            Size(pair.Item1, width: 0f, height: LargeButton, flexibleWidth: 1f);
            Size(pair.Item2, width: 0f, height: LargeButton, flexibleWidth: 1f);
            return pair;
        }

        static void Wire(AppScreen screen, RectTransform panel, Vector2 slideFrom, float scaleFrom = 1f)
        {
            SerializedWiring.Set(screen, "scaleFrom", scaleFrom);
            SerializedWiring.Set(screen, "slidingPanel", panel);
            SerializedWiring.Set(screen, "slideFrom", slideFrom);
            SerializedWiring.Set(screen, "behind", snapshot);
        }
    }
}
