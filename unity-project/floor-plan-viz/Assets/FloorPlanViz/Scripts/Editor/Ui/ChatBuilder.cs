using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the conversation with the assistant: its messages, the box they are written in, and its form in AR.</summary>
    static class ChatBuilder
    {
        const float BoxRadius = 24f;
        const float CardRadius = 19f;
        const float ArWidth = 600f;
        const float FullWidth = 4000f;

        static readonly Vector2 Bottom = new(0.5f, 0f);

        public static ChatLog Log(RectTransform area, ChatInk ink, int side)
        {
            var (scroll, content) = Scroll("Scroll", area, Pad(side, side, 6, 16), 18f, FullWidth);
            SerializedWiring.Set(scroll, "keepsEnd", true);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            var (welcome, idea) = Welcome(content, ink);
            var entry = Entry(content, ink);
            var log = area.gameObject.AddComponent<ChatLog>();
            SerializedWiring.Set(log, "scroll", scroll);
            SerializedWiring.Set(log, "entryTemplate", entry);
            SerializedWiring.Set(log, "welcome", welcome);
            SerializedWiring.Set(log, "ideaTemplate", idea);
            return log;
        }

        static (GameObject welcome, ChatOption idea) Welcome(Transform parent, ChatInk ink)
        {
            var column = Node("Welcome", parent);
            Column(column, Pad(0, 0, 10, 0), 8f);
            Label("Title", column, "What would you like to change?", TextStyle.Title3, ink.Text);
            var hint = ink.IsGlass
                ? "Ask in your own words. Every change can be undone."
                : "Ask in your own words, and tap a room to talk about it. Every change can be undone.";
            Label("Hint", column, hint, TextStyle.Subhead, ink.Faint);
            Spacer(column, 6f);
            return (column.gameObject, Option(column, ink));
        }

        static ChatEntry Entry(Transform parent, ChatInk ink)
        {
            var rect = Node("Entry", parent);
            Column(rect, Pad(0), 0f);
            var entry = rect.gameObject.AddComponent<ChatEntry>();
            Question(rect, entry, ink);
            Answer(rect, entry, ink);
            return entry;
        }

        static void Question(Transform parent, ChatEntry entry, ChatInk ink)
        {
            var part = Node("User", parent);
            Column(part, Pad(0), 5f, TextAnchor.UpperRight).childForceExpandWidth = false;
            var room = Label("Room", part, "", TextStyle.Footnote, ink.Faint, TextAlignmentOptions.Right, wrap: false);

            var line = Node("Line", part);
            Row(line, Pad(0), 0f, TextAnchor.UpperRight);
            Size(line, flexibleWidth: 1f);
            Size(Node("Margin", line), width: 44f, flexibleWidth: 1f);
            var bubble = Node("Bubble", line);
            Fill(bubble, ink.Bubble, 18f);
            Size(bubble, flexibleWidth: 0f);
            Column(bubble, Pad(15, 15, 10, 10), 0f);
            var text = Label("Text", bubble, "", TextStyle.Body, Color.white);
            text.fontSize = 16f;

            SerializedWiring.Set(entry, "userPart", part.gameObject);
            SerializedWiring.Set(entry, "roomLine", room.gameObject);
            SerializedWiring.Set(entry, "roomText", room);
            SerializedWiring.Set(entry, "userText", text);
        }

        static void Answer(Transform parent, ChatEntry entry, ChatInk ink)
        {
            var part = Node("Assistant", parent);
            Column(part, Pad(0), 10f);

            var fold = Node("Fold", part);
            Size(fold, height: 26f);
            var foldButton = Pressable(fold, HitArea(fold), 0.6f);
            Row(fold, Pad(0), 6f);
            Icon("Mark", fold, Icons.CheckCircle, 18f, Theme.Green);
            var foldText = Label("Label", fold, "", TextStyle.Subhead, ink.Faint, wrap: false);
            var chevron = Icon("Chevron", fold, Icons.ExpandMore, 20f, ink.Faint);

            var steps = Node("Steps", part);
            Column(steps, Pad(0), 7f);
            var step = Step(steps, ink);

            var text = Label("Text", part, "", TextStyle.Body, ink.Text);
            text.fontSize = 16f;
            text.lineSpacing = 8f;

            var options = Node("Options", part);
            Column(options, Pad(0, 0, 2, 0), 8f);
            var option = Option(options, ink);

            var card = Changes(part, ink);

            var retryRow = Node("RetryRow", part);
            Row(retryRow, Pad(0), 0f);
            var retry = LinkButton("RetryButton", retryRow, "Try again", ink);
            Size(retry, width: 104f, height: 36f);
            retry.GetComponent<Image>().color = ink.Tile;

            SerializedWiring.Set(entry, "assistantPart", part.gameObject);
            SerializedWiring.Set(entry, "foldButton", foldButton);
            SerializedWiring.Set(entry, "foldText", foldText);
            SerializedWiring.Set(entry, "foldChevron", chevron.rectTransform);
            SerializedWiring.Set(entry, "steps", steps.gameObject);
            SerializedWiring.Set(entry, "stepTemplate", step);
            SerializedWiring.Set(entry, "answerText", text);
            SerializedWiring.Set(entry, "options", options.gameObject);
            SerializedWiring.Set(entry, "optionTemplate", option);
            SerializedWiring.Set(entry, "card", card);
            SerializedWiring.Set(entry, "retryButton", retry);
        }

        static ChatStepRow Step(Transform parent, ChatInk ink)
        {
            var rect = Node("Step", parent);
            Row(rect, Pad(0), 8f, TextAnchor.UpperLeft);
            var spinner = ActivityIndicator("Spinner", rect, 18f, ink.Link);
            var mark = Icon("Mark", rect, Icons.CheckCircle, 18f, Theme.Green);
            var title = Label("Title", rect, "", TextStyle.Subhead, ink.Text);
            Size(title, width: 0f, flexibleWidth: 1f);
            var row = rect.gameObject.AddComponent<ChatStepRow>();
            SerializedWiring.Set(row, "spinner", spinner.gameObject);
            SerializedWiring.Set(row, "mark", mark);
            SerializedWiring.Set(row, "titleText", title);
            return row;
        }

        static ChatOption Option(Transform parent, ChatInk ink)
        {
            var rect = Node("Option", parent);
            Size(rect, height: 46f);
            var button = Pressable(rect, Fill(rect, ink.Tile, 14f), 0.9f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(15, 10, 0, 0), 8f);
            var label = Label("Label", rect, "", TextStyle.Subhead, ink.Text, wrap: false);
            label.fontWeight = FontWeight.Medium;
            Size(label, width: 0f, flexibleWidth: 1f);
            Icon("Chevron", rect, Icons.ChevronRight, 20f, ink.Faint);
            return AddOption(rect, button, label);
        }

        static ChatOption AddOption(RectTransform rect, Button button, TMP_Text label)
        {
            var option = rect.gameObject.AddComponent<ChatOption>();
            SerializedWiring.Set(option, "button", button);
            SerializedWiring.Set(option, "labelText", label);
            return option;
        }

        /// <summary>What an answer changed: a card, and the line it folds to.</summary>
        static ChangeCard Changes(Transform parent, ChatInk ink)
        {
            var root = Node("Changes", parent);
            Column(root, Pad(0), 0f);
            var changes = root.gameObject.AddComponent<ChangeCard>();
            FoldedChanges(root, changes, ink);

            var card = Node("Card", root);
            Surface(card, ink);
            Column(card, Pad(0), 0f);
            SerializedWiring.Set(changes, "slider", Slider(card));

            var groups = Node("Groups", card);
            Column(groups, Pad(14, 14, 13, 13), 14f);
            var buttons = Node("Buttons", card);
            Row(buttons, Pad(14, 14, 0, 14), 9f, TextAnchor.MiddleCenter);
            var compare = CardButton("CompareButton", buttons, Icons.Compare, "Compare", ink, ink.IsGlass ? ink.Link : Theme.Accent, Theme.AccentTint);
            var version = CardButton("VersionButton", buttons, Icons.Undo, "Undo", ink, ink.Text, ink.Tile);
            if (ink.IsGlass)
                compare.gameObject.SetActive(false);

            var words = version.GetComponentsInChildren<TMP_Text>();
            SerializedWiring.Set(changes, "card", card.gameObject);
            SerializedWiring.Set(changes, "groupTemplate", Group(groups, ink));
            SerializedWiring.Set(changes, "compareButton", compare);
            SerializedWiring.Set(changes, "versionButton", version);
            SerializedWiring.Set(changes, "versionIcon", words[0]);
            SerializedWiring.Set(changes, "versionText", words[1]);
            return changes;
        }

        /// <summary>A white card with a hairline round it, or a lighter patch of the glass.</summary>
        static Image Surface(RectTransform card, ChatInk ink)
        {
            if (ink.IsGlass)
                return Fill(card, ink.Tile, CardRadius);
            var edge = Fill(card, Theme.Separator, CardRadius);
            var face = Stretch(Node("Face", card), 1f, 1f, 1f, 1f);
            face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(face, Theme.Surface, CardRadius - 1f);
            return edge;
        }

        static void FoldedChanges(Transform parent, ChangeCard changes, ChatInk ink)
        {
            var line = Node("Line", parent);
            var button = Pressable(line, Surface(line, ink), 0.92f);
            Size(line, height: 64f);
            Row(line, Pad(8, 14, 0, 0), 12f);
            var frame = Node("Frame", line);
            Size(frame, width: 48f, height: 48f);
            Fill(frame, Theme.Fill, 11f);
            var picture = Picture("Picture", frame, PictureFit.Fill, 11f);
            var copy = Node("Copy", line);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var title = Label("Title", copy, "", TextStyle.Subhead, ink.Text, wrap: false);
            title.fontWeight = FontWeight.SemiBold;
            var detail = Label("Detail", copy, "", TextStyle.Footnote, ink.Faint, wrap: false);
            var chevron = Icon("Chevron", line, Icons.ExpandMore, 22f, ink.Faint);
            var redo = Link("RedoButton", line, "Redo", height: 44f);
            redo.GetComponent<HorizontalLayoutGroup>().spacing = 5f;
            redo.GetComponentInChildren<TMP_Text>().color = ink.Link;
            Icon("Icon", redo.transform, Icons.Redo, 19f, ink.Link).transform.SetAsFirstSibling();

            SerializedWiring.Set(changes, "line", line.gameObject);
            SerializedWiring.Set(changes, "lineButton", button);
            SerializedWiring.Set(changes, "linePicture", picture);
            SerializedWiring.Set(changes, "lineTitle", title);
            SerializedWiring.Set(changes, "lineDetail", detail);
            SerializedWiring.Set(changes, "lineChevron", chevron.gameObject);
            SerializedWiring.Set(changes, "redoButton", redo);
        }

        /// <summary>The picture across the top of a card, before the change on the left of a handle and after it on the right.</summary>
        static CompareSlider Slider(Transform card)
        {
            const float height = 186f;
            const float grip = 36f;
            var rect = Node("Slider", card);
            Size(rect, height: height);
            HitArea(rect);
            Fill(Stretch(Node("Empty", rect), 1f, 0f, 1f, 1f), Theme.Background, CardRadius - 1f);
            var after = UnderGlass(Shot(Stretch(Node("After", rect), 1f, 0f, 1f, 1f)));
            var window = Place(Node("Window", rect), Vector2.zero, new Vector2(0.33f, 1f), Vector2.zero, Vector2.zero, Vector2.zero);
            window.gameObject.AddComponent<RectMask2D>();
            var before = Shot(Place(Node("Before", window), Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero, Vector2.zero));

            var controls = Stretch(Node("Controls", rect));
            var dots = Stretch(Node("Spots", controls));
            var dot = Node("Spot", dots);
            dot.sizeDelta = Vector2.one * 14f;
            Fill(dot, Color.white, 7f);
            var core = Fill(Stretch(Node("Core", dot), 2.5f, 2.5f, 2.5f, 2.5f), Theme.Green, 4.5f);
            var spot = dot.gameObject.AddComponent<ChangeSpot>();
            SerializedWiring.Set(spot, "core", core);

            var middle = Vector2.one * 0.5f;
            var handle = Place(Node("Handle", controls), new Vector2(0.33f, 0f), new Vector2(0.33f, 1f), middle, Vector2.zero, new Vector2(2.5f, 0f));
            Fill(handle, Color.white);
            var disc = Place(Node("Grip", handle), middle, middle, middle, Vector2.zero, Vector2.one * grip);
            Glass(disc, GlassLook.Lens, Round);
            var arrows = Icon("Icon", disc, Icons.UnfoldMore, 20f, Theme.Brand);
            Stretch(arrows.rectTransform);
            arrows.rectTransform.localEulerAngles = Vector3.forward * 90f;

            var slider = rect.gameObject.AddComponent<CompareSlider>();
            SerializedWiring.Set(slider, "after", after);
            SerializedWiring.Set(slider, "beforeWindow", window);
            SerializedWiring.Set(slider, "before", before);
            SerializedWiring.Set(slider, "handle", handle);
            SerializedWiring.Set(slider, "beforeLabel", Side(controls, "Before", 0f));
            SerializedWiring.Set(slider, "afterLabel", Side(controls, "After", 1f));
            SerializedWiring.Set(slider, "dotTemplate", spot);
            SerializedWiring.Set(slider, "controls", controls.gameObject);
            return slider;
        }

        static RoundedPicture Shot(RectTransform rect)
        {
            var picture = rect.gameObject.AddComponent<RoundedPicture>();
            picture.raycastTarget = false;
            SerializedWiring.Set(picture, "fit", (int)PictureFit.Fill);
            SerializedWiring.Set(picture, "radius", CardRadius - 1f);
            SerializedWiring.Set(picture, "squareBottom", true);
            return picture;
        }

        static GameObject Side(Transform parent, string words, float side)
        {
            var corner = new Vector2(side, 0f);
            var label = Place(Node(words, parent), corner, corner, corner, new Vector2(side > 0f ? -10f : 10f, 9f), new Vector2(0f, 22f));
            Fill(label, Theme.Brand.WithAlpha(0.55f), 9f);
            Row(label, Pad(9, 9, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(label, horizontal: true, vertical: false);
            Label("Text", label, words, TextStyle.Caption, Color.white, wrap: false).fontWeight = FontWeight.SemiBold;
            return label.gameObject;
        }

        static ChangeGroup Group(Transform parent, ChatInk ink)
        {
            var rect = Node("Group", parent);
            Column(rect, Pad(0), 11f);
            var head = Node("Head", rect);
            Row(head, Pad(0), 11f);
            var (badge, icon) = HeaderBuilder.Badge(head, 34f, 20f, 10f);
            var copy = Node("Copy", head);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var title = Label("Title", copy, "", TextStyle.Body, ink.Text, wrap: false);
            (title.fontSize, title.fontWeight) = (16f, FontWeight.SemiBold);
            var tally = Label("Tally", copy, "", TextStyle.Footnote, ink.Faint, wrap: false);
            var chips = Node("Chips", rect);
            chips.gameObject.AddComponent<FlowLayout>();
            var group = rect.gameObject.AddComponent<ChangeGroup>();
            SerializedWiring.Set(group, "badge", badge);
            SerializedWiring.Set(group, "iconText", icon);
            SerializedWiring.Set(group, "titleText", title);
            SerializedWiring.Set(group, "tallyText", tally);
            SerializedWiring.Set(group, "chipTemplate", Chip(chips, 31f, 14f, ink));
            return group;
        }

        static Button CardButton(string name, Transform parent, string glyph, string words, ChatInk ink, Color text, Color background)
        {
            var rect = Node(name, parent);
            Size(rect, width: 0f, height: 42f, flexibleWidth: 1f);
            var button = Pressable(rect, Fill(rect, background, 12f), 0.88f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(6, 6, 0, 0), 7f, TextAnchor.MiddleCenter);
            Icon("Icon", rect, glyph, 19f, text);
            var label = Label("Label", rect, words, TextStyle.Subhead, text, wrap: false);
            (label.fontSize, label.fontWeight) = (14.5f, FontWeight.SemiBold);
            return button;
        }

        /// <summary>One change, with an icon of what it is about.</summary>
        internal static ChangeChip Chip(Transform parent, float height, float textSize, ChatInk ink)
        {
            var rect = Node("Chip", parent);
            Size(rect, height: height);
            var background = Fill(rect, ink.Tile, height * 0.3f);
            Row(rect, Pad((int)(height * 0.25f), (int)(height * 0.33f), 0, 0), height * 0.17f, TextAnchor.MiddleCenter);
            var icon = Icon("Icon", rect, Icons.Add, textSize * 1.27f, ink.Text);
            var label = Label("Label", rect, "", TextStyle.Footnote, ink.Text, wrap: false);
            (label.fontSize, label.fontWeight) = (textSize, FontWeight.Medium);
            var chip = rect.gameObject.AddComponent<ChangeChip>();
            SerializedWiring.Set(chip, "background", background);
            SerializedWiring.Set(chip, "iconText", icon);
            SerializedWiring.Set(chip, "labelText", label);
            SerializedWiring.Set(chip, "onGlass", ink.IsGlass);
            return chip;
        }

        static Button LinkButton(string name, Transform parent, string title, ChatInk ink)
        {
            var rect = Node(name, parent);
            var button = Pressable(rect, Fill(rect, Color.clear, 18f), 0.8f);
            rect.gameObject.AddComponent<PressFeedback>();
            var label = Label("Label", rect, title, TextStyle.Subhead, ink.Link, TextAlignmentOptions.Center, wrap: false);
            label.fontWeight = FontWeight.Medium;
            Stretch(label.rectTransform);
            return button;
        }

        /// <summary>The message box, in one line that grows. On paper it starts with a way back to earlier chats.</summary>
        public static (ChatComposer composer, Button history) Composer(Transform parent, ChatInk ink)
        {
            var box = Node("Composer", parent);
            Graphic shape = ink.IsGlass ? Fill(box, ink.Box, BoxRadius) : Glass(box, GlassLook.Field, BoxRadius);
            shape.raycastTarget = true;
            Row(box, Pad(ink.IsGlass ? 18 : 8, 6, 6, 6), ink.IsGlass ? 8f : 4f);
            var history = ink.IsGlass ? null : IconButton("ChatsButton", box, Icons.History, 36f, 22f, Theme.SecondaryLabel, Color.clear);
            if (!ink.IsGlass)
                Size(Node("Lead", box), width: 4f);
            var field = GrowingTextField("Message", box, ink.Text, ink.Faint);
            Size(field, flexibleWidth: 1f);
            foreach (var words in new[] { field.textComponent, (TMP_Text)field.placeholder })
                words.fontSize = 16f;
            field.pointSize = 16f;
            var send = IconButton("SendButton", box, Icons.ArrowUpward, 36f, 21f, Color.white, ink.Tile);

            var composer = box.gameObject.AddComponent<ChatComposer>();
            SerializedWiring.Set(composer, "field", field);
            SerializedWiring.Set(composer, "placeholder", (TMP_Text)field.placeholder);
            SerializedWiring.Set(composer, "sendButton", send);
            SerializedWiring.Set(composer, "sendDisc", send.GetComponent<Image>());
            SerializedWiring.Set(composer, "sendIcon", send.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(composer, "idleDisc", ink.IsGlass ? ink.Tile : Theme.TertiaryLabel);
            SerializedWiring.Set(composer, "stopDisc", ink.StopDisc);
            return (composer, history);
        }

        public static ArChat InAr(Transform parent)
        {
            var ink = ChatInk.OnGlass;
            var screen = Page<ArChat>("ArChat", parent);
            var safe = Stretch(Node("Safe", screen.transform));
            safe.gameObject.AddComponent<KeyboardAvoider>();
            var host = Place(Node("Host", safe), Vector2.zero, Vector2.right, Bottom, Vector2.zero, Vector2.zero);
            Column(host, Pad(14, 14, 0, 16), 8f);
            Responsive(host, ArWidth, 14);
            FitContent(host, horizontal: false, vertical: true);

            var whole = Card("Whole", host, BoxRadius, ink.Box);
            whole.GetComponent<Image>().raycastTarget = true;
            var wholeSize = Size(whole, height: 300f);
            var log = Log(Stretch(Node("Log", whole), top: 46f), ink, 18);
            var title = Label("Title", whole, Theme.AppName, TextStyle.Headline, ink.Text, wrap: false);
            Place(title.rectTransform, Vector2.up, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-36f, 24f));
            var fold = IconButton("FoldButton", whole, Icons.ExpandMore, 34f, 24f, ink.Text, Color.clear);
            Place((RectTransform)fold.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-8f, -7f), Vector2.one * 34f);

            var start = IconButton("NewButton", whole, Icons.AddComment, 34f, 19f, ink.Text, Color.clear);
            Place((RectTransform)start.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-48f, -7f), Vector2.one * 34f);
            SerializedWiring.Set(screen, "newButton", start);

            var latest = Latest(host, ink, screen);

            var row = Node("Row", host);
            Row(row, Pad(0), 10f, TextAnchor.LowerCenter);
            var (composer, _) = Composer(row, ink);
            Size(composer, width: 0f, flexibleWidth: 1f);
            var close = IconButton("CloseButton", row, Icons.Close, 46f, 22f, ink.Text, ink.Box);

            var view = screen.gameObject.AddComponent<ChatView>();
            SerializedWiring.Set(view, "log", log);
            SerializedWiring.Set(view, "composer", composer);
            SerializedWiring.Set(screen, "view", view);
            SerializedWiring.Set(screen, "closeButton", close);
            SerializedWiring.Set(screen, "composerRow", row);
            SerializedWiring.Set(screen, "latest", latest);
            SerializedWiring.Set(screen, "whole", wholeSize);
            SerializedWiring.Set(screen, "foldButton", fold);
            SerializedWiring.Set(screen, "slidingPanel", host);
            SerializedWiring.Set(screen, "slideFrom", new Vector2(0f, -80f));
            screen.gameObject.SetActive(false);
            return screen;
        }

        static GameObject Latest(Transform parent, ChatInk ink, ArChat screen)
        {
            var card = Card("Latest", parent, BoxRadius, ink.Box);
            var open = Pressable(card, card.GetComponent<Image>(), 0.85f);
            Row(card, Pad(18, 12, 13, 13), 12f);
            var spinner = ActivityIndicator("Spinner", card, 20f, ink.Link);
            var copy = Node("Copy", card);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 3f);
            var question = Label("Question", copy, "", TextStyle.Footnote, ink.Faint, wrap: false);
            var answer = Label("Answer", copy, "", TextStyle.Subhead, ink.Text);
            var undo = LinkButton("UndoButton", card, "Undo", ink);
            Size(undo, width: 56f, height: 40f);
            Icon("Chevron", card, Icons.ExpandLess, 24f, ink.Faint);

            SerializedWiring.Set(screen, "openButton", open);
            SerializedWiring.Set(screen, "spinner", spinner.gameObject);
            SerializedWiring.Set(screen, "questionText", question);
            SerializedWiring.Set(screen, "answerText", answer);
            SerializedWiring.Set(screen, "undoButton", undo);
            return card.gameObject;
        }
    }
}
