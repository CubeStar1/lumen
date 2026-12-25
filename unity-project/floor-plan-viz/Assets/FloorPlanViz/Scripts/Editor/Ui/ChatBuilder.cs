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
        const float BoxRadius = 22f;
        const float ChipHeight = 27f;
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

            var (card, group, compare, version) = ChangeCard(part, ink);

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
            SerializedWiring.Set(entry, "groupTemplate", group);
            SerializedWiring.Set(entry, "compareButton", compare);
            SerializedWiring.Set(entry, "versionButton", version);
            SerializedWiring.Set(entry, "versionLabel", version.GetComponentInChildren<TMP_Text>());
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

        /// <summary>Ideas side by side in one line, for over the message box. What doesn't fit can be swiped to.</summary>
        public static (GameObject row, ChatOption idea) IdeasRow(Transform parent)
        {
            var row = Node("Ideas", parent);
            Size(row, height: 34f);
            row.gameObject.AddComponent<RectMask2D>();
            HitArea(row);
            var content = Place(Node("Content", row), Vector2.zero, Vector2.up, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Row(content, Pad(6, 6, 0, 0), 8f);
            FitContent(content, horizontal: true, vertical: false);
            var scroll = row.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.vertical = false;

            var rect = Node("Idea", content);
            Size(rect, height: 34f);
            var button = Pressable(rect, Fill(rect, Theme.Background, 17f), 0.9f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(14, 14, 0, 0), 0f, TextAnchor.MiddleCenter);
            var label = Label("Label", rect, "", TextStyle.Footnote, Theme.Label, wrap: false);
            label.fontSize = 14f;
            label.fontWeight = FontWeight.Medium;
            return (row.gameObject, AddOption(rect, button, label));
        }

        static (GameObject card, ChangeGroup group, Button compare, Button version) ChangeCard(Transform parent, ChatInk ink)
        {
            var card = Node("Changes", parent);
            Fill(card, ink.Tile, 16f);
            Column(card, Pad(0), 0f);

            var groups = Node("Groups", card);
            Column(groups, Pad(14, 14, 12, 12), 12f);
            var rect = Node("Group", groups);
            Column(rect, Pad(0), 7f);
            var title = Label("Title", rect, "", TextStyle.Subhead, ink.Text, wrap: false);
            title.fontWeight = FontWeight.SemiBold;
            var chips = Node("Chips", rect);
            chips.gameObject.AddComponent<FlowLayout>();
            var chip = Chip(chips, ink);
            var group = rect.gameObject.AddComponent<ChangeGroup>();
            SerializedWiring.Set(group, "titleText", title);
            SerializedWiring.Set(group, "chipTemplate", chip);

            var line = Node("Separator", card);
            Size(line, height: Hairline);
            Fill(line, ink.Line);
            var buttons = Node("Buttons", card);
            Row(buttons, Pad(0), 0f, TextAnchor.MiddleCenter);
            var compare = LinkButton("CompareButton", buttons, "Compare", ink);
            var version = LinkButton("VersionButton", buttons, "Undo", ink);
            foreach (var button in new[] { compare, version })
                Size(button, width: 0f, height: 42f, flexibleWidth: 1f);
            if (ink.IsGlass)
                compare.gameObject.SetActive(false);
            return (card.gameObject, group, compare, version);
        }

        static ChangeChip Chip(Transform parent, ChatInk ink)
        {
            var rect = Node("Chip", parent);
            Size(rect, height: ChipHeight);
            var background = Fill(rect, ink.Tile, 8f);
            Row(rect, Pad(9, 9, 0, 0), 0f, TextAnchor.MiddleCenter);
            var label = Label("Label", rect, "", TextStyle.Footnote, ink.Text, wrap: false);
            label.fontWeight = FontWeight.Medium;
            var chip = rect.gameObject.AddComponent<ChangeChip>();
            SerializedWiring.Set(chip, "background", background);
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

        public static ChatComposer Composer(Transform parent, ChatInk ink)
        {
            var box = Node("Composer", parent);
            Fill(box, ink.Box, BoxRadius).raycastTarget = true;
            if (!ink.IsGlass)
                Outline(box);
            if (ink.IsGlass)
                Row(box, Pad(18, 5, 5, 5), 8f);
            else
                Column(box, Pad(16, 9, 13, 9), 9f);
            var field = GrowingTextField("Message", box, ink.Text, ink.Faint);
            Size(field, flexibleWidth: 1f);

            var bar = Node("Bar", box);
            Size(bar, height: 36f);
            Row(bar, Pad(0), 8f);
            var subject = Node("Subject", bar);
            Size(subject, height: 30f);
            Fill(subject, ink.Tile, 15f);
            Row(subject, Pad(11, 12, 0, 0), 6f);
            var icon = Icon("Icon", subject, Icons.Home, 17f, ink.Faint);
            var name = Label("Name", subject, "", TextStyle.Footnote, ink.Text, wrap: false);
            name.fontWeight = FontWeight.Medium;
            var clear = IconButton("ClearButton", subject, Icons.Close, 22f, 16f, ink.Faint, Color.clear);
            subject.gameObject.SetActive(!ink.IsGlass);
            Spacer(bar, flexible: true).gameObject.SetActive(!ink.IsGlass);
            var send = IconButton("SendButton", bar, Icons.ArrowUpward, 36f, 21f, Color.white, ink.Tile);

            var composer = box.gameObject.AddComponent<ChatComposer>();
            SerializedWiring.Set(composer, "field", field);
            SerializedWiring.Set(composer, "placeholder", (TMP_Text)field.placeholder);
            SerializedWiring.Set(composer, "sendButton", send);
            SerializedWiring.Set(composer, "sendDisc", send.GetComponent<Image>());
            SerializedWiring.Set(composer, "sendIcon", send.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(composer, "subjectIcon", icon);
            SerializedWiring.Set(composer, "subjectText", name);
            SerializedWiring.Set(composer, "clearSubjectButton", clear);
            SerializedWiring.Set(composer, "idleDisc", ink.IsGlass ? ink.Tile : Theme.TertiaryLabel);
            SerializedWiring.Set(composer, "stopDisc", ink.StopDisc);
            return composer;
        }

        /// <summary>Sets a white box off from the white around it.</summary>
        static void Outline(RectTransform box)
        {
            DropShadow(box, 16f, 0.2f);
            var edge = Stretch(Node("Edge", box), -1f, -1f, -1f, -1f);
            edge.SetSiblingIndex(1);
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(edge, Theme.Hex(0xD8D8DE), BoxRadius + 1f);
        }

        public static VersionRow VersionItem(Transform parent)
        {
            var rect = Node("VersionRow", parent);
            Size(rect, height: 62f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
            Row(rect, Pad(0), 10f);
            var copy = Node("Copy", rect);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var label = Label("Label", copy, "", TextStyle.Body, Theme.Label, wrap: false);
            label.fontSize = 16f;
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var check = Icon("Check", rect, Icons.CheckCircle, 22f, Theme.Accent);
            var row = rect.gameObject.AddComponent<VersionRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "labelText", label);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "check", check.gameObject);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 0f));
            return row;
        }

        public static ChatRow ChatItem(Transform parent)
        {
            var rect = Node("ChatRow", parent);
            Size(rect, height: 62f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
            Row(rect, Pad(0), 8f);
            var copy = Node("Copy", rect);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var title = Label("Title", copy, "", TextStyle.Body, Theme.Label, wrap: false);
            title.fontSize = 16f;
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var delete = IconButton("DeleteButton", rect, Icons.Delete, 40f, 20f, Theme.SecondaryLabel, Color.clear);
            var row = rect.gameObject.AddComponent<ChatRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "deleteButton", delete);
            SerializedWiring.Set(row, "titleText", title);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 0f));
            return row;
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
            var composer = Composer(row, ink);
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
