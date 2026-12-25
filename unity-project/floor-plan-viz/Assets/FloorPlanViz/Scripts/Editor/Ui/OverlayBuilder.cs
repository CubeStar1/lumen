using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using static FloorPlanViz.Editor.UiKit;
using UButton = UnityEngine.UI.Button;

namespace FloorPlanViz.Editor
{
    static class OverlayBuilder
    {
        const float SheetWidth = 640f;
        const float AlertWidth = 280f;
        const float SheetSlide = -260f;
        const float AlertScale = 1.12f;
        const float MenuWidth = 268f;
        const float MenuScale = 0.72f;

        static readonly string[] Suggestions =
        {
            "Add a window to the kitchen's outside wall",
            "Add a sofa facing the TV in the living room",
            "Turn the smallest bedroom into a study",
        };

        public static EditSheet Edit(Transform root)
        {
            var (screen, safe, dismiss) = Overlay<EditSheet>("EditSheet", root, Theme.Scrim);
            var (host, card) = Sheet(safe);
            Heading(card, "Edit with AI", "Describe a change in your own words and the plan is rebuilt.");
            var field = TextField("InstructionField", card, "e.g. add a door between the kitchen and dining room", multiline: true, height: 96f);

            Label("SuggestionsHeader", card, "SUGGESTIONS", TextStyle.Footnote, Theme.SecondaryLabel).margin = new Vector4(4f, 4f, 0f, 0f);
            var chips = new UButton[Suggestions.Length];
            for (var i = 0; i < Suggestions.Length; i++)
                chips[i] = Chip(card, Suggestions[i]);

            var (cancel, apply) = ButtonPair(card, "Cancel", "Apply change");
            Wire(screen, host, new Vector2(0f, SheetSlide));
            SerializedWiring.Set(screen, "instructionField", field);
            SerializedWiring.Set(screen, "applyButton", apply);
            SerializedWiring.Set(screen, "cancelButton", cancel);
            SerializedWiring.Set(screen, "dismissArea", dismiss);
            SerializedWiring.Set(screen, "suggestions", chips);
            return screen;
        }

        public static SettingsSheet Settings(Transform root)
        {
            var (screen, safe, dismiss) = Overlay<SettingsSheet>("SettingsSheet", root, Theme.Scrim);
            var (host, card) = Sheet(safe);
            Heading(card, "Server", "The computer running the Floor Plan backend. It needs to be on the same Wi-Fi as this device.");
            var field = TextField("ServerField", card, "http://192.168.1.10:8000", multiline: false, height: 46f);
            field.keyboardType = TouchScreenKeyboardType.URL;
            var badge = Connection(card);
            var (test, done) = ButtonPair(card, "Test connection", "Done", ButtonStyle.Tinted);

            Wire(screen, host, new Vector2(0f, SheetSlide));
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
            Fill(panel, Theme.Surface, 14f);
            DropShadow(panel, 26f, 0.26f);
            Column(panel, Pad(0), 0f);
            FitContent(panel, horizontal: false, vertical: true);
            var list = Card("List", panel, 14f, clip: true);
            Column(list, Pad(0), 0f);

            Wire(screen, panel, Vector2.zero, MenuScale);
            SerializedWiring.Set(screen, "origin", origin);
            SerializedWiring.Set(screen, "panel", panel);
            SerializedWiring.Set(screen, "list", list);
            SerializedWiring.Set(screen, "rowTemplate", MenuItem(list));
            SerializedWiring.Set(screen, "dismissArea", dismiss);
            return screen;
        }

        static MenuRow MenuItem(Transform parent)
        {
            var rect = Node("Row", parent);
            Size(rect, height: 48f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.92f);
            Row(rect, Pad(16, 14, 0, 0), 10f);
            var label = Label("Label", rect, "", TextStyle.Body, Theme.Label, wrap: false);
            Size(label, width: 0f, flexibleWidth: 1f);
            var icon = Icon("Icon", rect, Icons.Edit, 22f, Theme.Label);
            var row = rect.gameObject.AddComponent<MenuRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "labelText", label);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 0f));
            return row;
        }

        public static PromptDialog Prompt(Transform root)
        {
            var (screen, safe, _) = Overlay<PromptDialog>("PromptDialog", root, Theme.Scrim);
            var card = Alert(safe);
            var body = Node("Body", card);
            Column(body, Pad(16, 16, 20, 16), 14f);
            var title = Label("Title", body, "Rename", TextStyle.Headline, Theme.Label, TextAlignmentOptions.Center);
            var message = Label("Message", body, "", TextStyle.Footnote, Theme.Label, TextAlignmentOptions.Center);
            var field = TextField("Field", body, "Name", multiline: false, height: 38f, radius: 8f);

            Separator(card);
            var buttons = Node("Buttons", card);
            Size(buttons, height: 46f);
            Row(buttons, Pad(0), 0f, TextAnchor.MiddleCenter);
            var cancel = TextButton("CancelButton", buttons, "Cancel", ButtonStyle.Plain, height: 46f, radius: 0f);
            Size(cancel, width: 0f, height: 46f, flexibleWidth: 1f);
            var divider = Node("Divider", buttons);
            Size(divider, width: Hairline, height: 46f);
            Fill(divider, Theme.Separator);
            var confirm = TextButton("ConfirmButton", buttons, "Save", ButtonStyle.Plain, height: 46f, radius: 0f);
            Size(confirm, width: 0f, height: 46f, flexibleWidth: 1f);
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>();
            confirmLabel.fontWeight = FontWeight.SemiBold;

            Wire(screen, card, Vector2.zero, AlertScale);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "messageText", message);
            SerializedWiring.Set(screen, "field", field);
            SerializedWiring.Set(screen, "cancelButton", cancel);
            SerializedWiring.Set(screen, "confirmButton", confirm);
            SerializedWiring.Set(screen, "confirmLabel", confirmLabel);
            return screen;
        }

        public static PictureViewer Picture(Transform root)
        {
            var screen = Page<PictureViewer>("PictureViewer", root);
            var backdrop = Fill(Stretch(Node("Backdrop", screen.transform)), Color.black);
            var panel = Stretch(Node("Panel", screen.transform));
            HitArea(panel);
            var middle = Vector2.one * 0.5f;
            var picture = Place(Node("Picture", panel), middle, middle, middle, Vector2.zero, Vector2.zero).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.raycastTarget = false;
            var zoom = panel.gameObject.AddComponent<PinchZoom>();
            SerializedWiring.Set(zoom, "picture", picture);

            var safe = SafeArea(screen.transform);
            var bar = Place(Node("Bar", safe), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f));
            var controls = bar.gameObject.AddComponent<CanvasGroup>();
            var titleBack = Place(Node("TitleBack", bar), middle, middle, middle, Vector2.zero, new Vector2(0f, 34f));
            Fill(titleBack, Theme.Glass, 17f);
            Row(titleBack, Pad(16, 16, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(titleBack, horizontal: true, vertical: false);
            var title = Label("Title", titleBack, "", TextStyle.Headline, Theme.OnGlass, TextAlignmentOptions.Center, wrap: false);
            var close = IconButton("CloseButton", bar, Icons.Close, 36f, 21f, Theme.OnGlass, Theme.Glass);
            var right = new Vector2(1f, 0.5f);
            Place((RectTransform)close.transform, right, right, right, new Vector2(-16f, 0f), Vector2.one * 36f);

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
            var body = Node("Body", card);
            Column(body, Pad(20, 20, 26, 16), 8f, TextAnchor.UpperCenter).childForceExpandWidth = true;
            var spinnerRow = Node("SpinnerRow", body);
            Row(spinnerRow, Pad(0), 0f, TextAnchor.MiddleCenter);
            ActivityIndicator("Spinner", spinnerRow, 34f, Theme.Accent);
            Spacer(body, 4f);
            var title = Label("Title", body, "Working", TextStyle.Headline, Theme.Label, TextAlignmentOptions.Center);
            var stage = Label("Stage", body, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Center);
            Separator(card);
            var cancel = TextButton("CancelButton", card, "Cancel", ButtonStyle.Plain, height: 46f, radius: 0f);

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
            var cancel = TextButton("CancelButton", cancelRow, "Cancel", ButtonStyle.Gray, height: 44f, radius: 22f);
            Size(cancel, width: 120f, height: 44f);
            cancel.GetComponent<UnityEngine.UI.Image>().color = Color.white.WithAlpha(0.14f);
            cancel.GetComponentInChildren<TMP_Text>().color = Theme.OnGlass;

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

            var card = Card("Card", host, 16f);
            DropShadow(card, 14f, 0.18f);
            Row(card, Pad(14, 16, 12, 12), 10f);
            var icon = Icon("Icon", card, Icons.CheckCircle, 22f, Theme.Green);
            var message = Label("Message", card, "", TextStyle.Subhead, Theme.Label);
            Size(message, width: 0f, flexibleWidth: 1f);
            var action = TextButton("ActionButton", card, "", ButtonStyle.Tinted, height: 34f, radius: 17f);
            Size(action, width: 88f, height: 34f);
            var actionLabel = action.GetComponentInChildren<TMP_Text>();
            actionLabel.fontSize = 15f;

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
            dismiss.transition = UnityEngine.UI.Selectable.Transition.None;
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

        static (RectTransform host, RectTransform card) Sheet(RectTransform safe)
        {
            var host = BottomHost(safe, SheetWidth, 0);
            var card = Card("Card", host, 16f);
            Column(card, Pad(20, 20, 8, 20), 12f);

            var skirt = Place(Node("Skirt", card), Vector2.zero, Vector2.right, new Vector2(0.5f, 1f), new Vector2(0f, 20f), new Vector2(0f, 400f));
            skirt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            skirt.SetAsFirstSibling();
            Fill(skirt, Theme.Surface);

            var grabberRow = Node("GrabberRow", card);
            Row(grabberRow, Pad(0, 0, 0, 2), 0f, TextAnchor.MiddleCenter);
            var grabber = Node("Grabber", grabberRow);
            Size(grabber, width: 36f, height: 5f);
            Fill(grabber, Theme.TertiaryLabel, 2.5f);
            return (host, card);
        }

        static RectTransform Alert(RectTransform safe)
        {
            var card = Place(Node("Card", safe), Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(AlertWidth, 0f));
            Fill(card, Theme.Surface.WithAlpha(0.98f), 14f);
            card.gameObject.AddComponent<UnityEngine.UI.Mask>();
            Column(card, Pad(0), 0f);
            FitContent(card, horizontal: false, vertical: true);
            return card;
        }

        static void Heading(Transform card, string title, string detail)
        {
            var block = Node("Heading", card);
            Column(block, Pad(4, 4, 6, 2), 4f);
            Label("Title", block, title, TextStyle.Title3, Theme.Label);
            Label("Detail", block, detail, TextStyle.Subhead, Theme.SecondaryLabel);
        }

        static UButton Chip(Transform parent, string text)
        {
            var button = TextButton("Suggestion", parent, text, ButtonStyle.Tinted, height: 40f, radius: 10f);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontWeight = FontWeight.Regular;
            label.fontSize = 15f;
            label.alignment = TextAlignmentOptions.Left;
            var content = button.transform.Find("Content").GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            content.childAlignment = TextAnchor.MiddleLeft;
            content.padding = Pad(14, 14, 0, 0);
            return button;
        }

        static (UButton secondary, UButton primary) ButtonPair(Transform parent, string secondary, string primary, ButtonStyle secondaryStyle = ButtonStyle.Gray)
        {
            var row = Node("Buttons", parent);
            Row(row, Pad(0, 0, 6, 0), 10f, TextAnchor.MiddleCenter, expand: true);
            return (TextButton("SecondaryButton", row, secondary, secondaryStyle), TextButton("PrimaryButton", row, primary, ButtonStyle.Filled));
        }

        static void Wire(AppScreen screen, RectTransform panel, Vector2 slideFrom, float scaleFrom = 1f)
        {
            SerializedWiring.Set(screen, "scaleFrom", scaleFrom);
            SerializedWiring.Set(screen, "slidingPanel", panel);
            SerializedWiring.Set(screen, "slideFrom", slideFrom);
        }
    }
}
