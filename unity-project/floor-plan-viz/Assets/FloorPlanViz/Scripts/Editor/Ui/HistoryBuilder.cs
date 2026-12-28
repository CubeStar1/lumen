using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the conversation's panel on a plan's page, and the lists of its chats and of the plan's versions.</summary>
    static class HistoryBuilder
    {
        const float DeleteWidth = 76f;
        const float SearchHeight = SmallButton;
        const int Side = (int)PanelFrames.Side;

        public static (ChatPanel panel, ChatLog log) Chat(PanelFrames frames)
        {
            var (panel, header) = frames.Blank<ChatPanel>("Chat");
            var body = Stretch(Node("Body", panel.transform), top: PanelFrames.HeaderHeight);
            var log = ChatBuilder.Log(body, ChatInk.OnPaper, Side + 6);
            frames.Add(body, body.GetComponentInChildren<MomentumScroll>());
            header.SetAsLastSibling();
            var (subject, buttons, _) = HeaderBuilder.Cover(header, Theme.AppName, hasBack: false);
            var chats = HeaderBuilder.CoverButton("ChatsButton", buttons, Icons.History);
            var start = HeaderBuilder.CoverButton("NewButton", buttons, Icons.AddComment);
            var close = HeaderBuilder.CoverButton("CloseButton", buttons, Icons.Close);

            SerializedWiring.Set(panel, "slidingPanel", body.GetChild(0) as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -36f));
            SerializedWiring.Set(panel, "chatsButton", chats);
            SerializedWiring.Set(panel, "newButton", start);
            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "subjectText", subject);
            return (panel, log);
        }

        public static ChatsPanel Chats(PanelFrames frames)
        {
            const float top = PanelFrames.HeaderHeight + SearchHeight + 12f;
            var (panel, header, content, scroll) = frames.Cover<ChatsPanel>("Chats", top);
            var (about, buttons, back) = HeaderBuilder.Cover(header, "Chats", hasBack: true);
            about.text = "About this plan";
            var start = TextButton("NewButton", buttons, "New chat", ButtonStyle.Primary, Icons.Add, SmallButton);
            Size(start, width: 118f, height: SmallButton);

            var search = TextField("Search", header, "Search chats", multiline: false, SearchHeight);
            search.GetComponent<Image>().color = Theme.Shade;
            Place((RectTransform)search.transform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-2f * Side, SearchHeight));
            Stretch(search.textViewport, 38f, 8f, 12f, 8f);
            search.pointSize = search.textComponent.fontSize = ((TMP_Text)search.placeholder).fontSize = 16f;
            var left = new Vector2(0f, 0.5f);
            Place(Icon("Icon", search.transform, Icons.Search, 20f, Theme.SecondaryLabel).rectTransform, left, left, left, new Vector2(11f, 0f), Vector2.one * 20f);

            var groups = Node("Groups", content);
            Column(groups, Pad(0), 0f);
            var empty = Label("Empty", Copy("EmptyCopy", content), "", TextStyle.Subhead, Theme.SecondaryLabel);
            empty.margin = new Vector4(0f, 14f, 0f, 0f);

            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "newButton", start);
            SerializedWiring.Set(panel, "searchField", search);
            SerializedWiring.Set(panel, "groupTemplate", Day(groups));
            SerializedWiring.Set(panel, "emptyText", empty);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static ChatGroup Day(Transform parent)
        {
            var list = Node("Day", parent);
            Column(list, Pad(0), 0f);
            var title = DetailBuilder.Heading(list, "Day").transform.parent.Find("Title").GetComponent<TMP_Text>();
            var group = list.gameObject.AddComponent<ChatGroup>();
            SerializedWiring.Set(group, "dayText", title);
            SerializedWiring.Set(group, "rowTemplate", ChatItem(ListCard("List", list)));
            return group;
        }

        /// <summary>A chat, with the button that deletes it behind its end. It reaches a little into the margins, for the open one's tint.</summary>
        static ChatRow ChatItem(Transform parent)
        {
            const float overlap = 10f;
            var rect = Node("ChatRow", parent);
            Size(rect, height: 60f);
            HitArea(rect);
            var end = new Vector2(1f, 0.5f);
            var delete = IconButton("DeleteButton", rect, Icons.Delete, 44f, 22f, Color.white, Theme.Red);
            Place((RectTransform)delete.transform, end, end, end, new Vector2(-10f, 0f), Vector2.one * 44f);

            var behind = delete.gameObject.AddComponent<CanvasGroup>();
            var face = Stretch(Node("Face", rect), -overlap, 3f, -overlap, 3f);
            var surface = Fill(face, Color.clear, Corner.Card - 3f);
            surface.GetComponent<CanvasRenderer>().cullTransparentMesh = false;
            var button = Pressable(face, surface, 0.95f);
            Row(face, Pad((int)overlap, (int)overlap, 0, 0), 10f);
            var copy = Node("Copy", face);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var title = Label("Title", copy, "", TextStyle.Body, Theme.Label, wrap: false);
            title.fontSize = 15.5f;
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var rooms = Node("Rooms", face);
            Row(rooms, Pad(0), 3f);
            var (badge, _) = HeaderBuilder.Badge(rooms, 26f, 15f);
            var time = Label("Time", face, "", TextStyle.Footnote, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            Size(time, width: 58f);

            var swipe = rect.gameObject.AddComponent<SwipeRow>();
            SerializedWiring.Set(swipe, "face", face);
            SerializedWiring.Set(swipe, "opening", DeleteWidth);
            SerializedWiring.Set(swipe, "behind", behind);
            var row = rect.gameObject.AddComponent<ChatRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "face", surface);
            SerializedWiring.Set(row, "swipe", swipe);
            SerializedWiring.Set(row, "deleteButton", delete);
            SerializedWiring.Set(row, "titleText", title);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "timeText", time);
            SerializedWiring.Set(row, "badgeTemplate", badge);
            return row;
        }

        public static VersionsPanel Versions(PanelFrames frames)
        {
            var (panel, header, content, scroll) = frames.Cover<VersionsPanel>("Versions");
            var (count, _, back) = HeaderBuilder.Cover(header, "Versions", hasBack: true);
            Spacer(content, 10f);
            var rows = Node("Rows", content);
            Column(rows, Pad(4, 0, 0, 0), 0f);

            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "countText", count);
            SerializedWiring.Set(panel, "rowTemplate", VersionItem(rows));
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static VersionRow VersionItem(Transform parent)
        {
            const float gap = 10f;
            const float dotSize = 13f;
            const float cardLeft = 25f;
            var rect = Node("VersionRow", parent);
            Size(rect, height: 90f + gap);

            var thread = Place(Node("Thread", rect), Vector2.zero, Vector2.up, new Vector2(0.5f, 0.5f), new Vector2(dotSize / 2f, -26f), new Vector2(1.5f, -16f));
            Fill(thread, Theme.Separator);
            var top = Vector2.up;
            var dot = Place(Node("Dot", rect), top, top, top, new Vector2(0f, -14f), Vector2.one * dotSize);
            var ring = Fill(dot, Theme.TertiaryLabel, dotSize / 2f);
            var core = Fill(Stretch(Node("Core", dot), 2.5f, 2.5f, 2.5f, 2.5f), Theme.Surface, dotSize / 2f - 2.5f);

            var card = Stretch(Node("Card", rect), cardLeft, gap, 1f, 0f);
            var edge = Fill(card, Color.clear, Corner.Card + 1.5f);
            var button = Pressable(card, edge, 0.92f);
            var face = Stretch(Node("Face", card), 1.5f, 1.5f, 1.5f, 1.5f);
            face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(face, Color.white.WithAlpha(0.72f), Corner.Card);
            Row(card, Pad(9, 11, 0, 0), 12f);
            var frame = Node("Frame", card);
            Size(frame, width: 86f, height: 72f);
            Fill(frame, Theme.Background, Corner.Tile);
            var picture = Picture("Picture", frame, PictureFit.Fill, Corner.Tile);

            var copy = Node("Copy", card);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 3f, TextAnchor.MiddleLeft);
            var head = Node("Head", copy);
            Size(head, height: 18f);
            Row(head, Pad(0), 6f);
            var when = Label("When", head, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            when.fontSize = 12.5f;
            Size(when, width: 0f, flexibleWidth: 1f);
            var current = Node("Current", head);
            Size(current, height: 18f);
            Fill(current, Theme.Accent, Corner.Round);
            Row(current, Pad(7, 7, 0, 0), 0f, TextAnchor.MiddleCenter);
            Label("Text", current, "Current", TextStyle.Caption, Color.white, wrap: false).fontWeight = FontWeight.SemiBold;
            var title = Label("Title", copy, "", TextStyle.Subhead, Theme.Label, wrap: false);
            title.fontWeight = FontWeight.SemiBold;
            var chips = Node("Chips", copy);
            Size(chips, height: 23f);
            Row(chips, Pad(0), 5f);
            var note = Label("Note", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);

            var row = rect.gameObject.AddComponent<VersionRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "edge", edge);
            SerializedWiring.Set(row, "dotRing", ring);
            SerializedWiring.Set(row, "dotCore", core);
            SerializedWiring.Set(row, "thread", thread.gameObject);
            SerializedWiring.Set(row, "picture", picture);
            SerializedWiring.Set(row, "whenText", when);
            SerializedWiring.Set(row, "currentTag", current.gameObject);
            SerializedWiring.Set(row, "titleText", title);
            SerializedWiring.Set(row, "chipLine", chips.gameObject);
            SerializedWiring.Set(row, "chipTemplate", ChatBuilder.Chip(chips, 23f, 12f, ChatInk.OnPaper));
            SerializedWiring.Set(row, "noteText", note);
            return row;
        }
    }
}
