using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    static class LibraryBuilder
    {
        const float MaxWidth = 1500f;
        const int PhoneSide = 20;
        const int TabletSide = 32;
        const float BarHeight = 76f;
        const float CardRadius = 16f;
        const int PlaceholderCards = 8;

        public static LibraryScreen Build(Transform root)
        {
            var screen = Page<LibraryScreen>("Library", root);
            var (scroll, content) = Scroll("Scroll", screen.transform, Pad(PhoneSide, PhoneSide, 12, 104), 16f, MaxWidth, TabletSide);
            var pull = AddPull(scroll);

            var (banner, bannerText, bannerButton) = Banner(content);
            var grid = Node("Plans", content);
            grid.gameObject.AddComponent<CardGrid>();
            var card = BuildCard(grid);
            var placeholders = Placeholders(content);
            var message = Message(screen.transform);
            var floating = FloatingNewPlan(screen.transform);

            var (bar, _) = NavigationBar(screen.transform, scroll, BarHeight, 0f);
            var title = Wordmark(bar, 46f);
            Place(title.rectTransform, Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            var views = Segmented("Views", bar, vertical: false, onGlass: false);
            var settings = IconButton("SettingsButton", bar, Icons.Settings, 44f, 24f, Theme.Accent, Color.clear);
            var newPlan = TextButton("NewPlanButton", bar, "New plan", ButtonStyle.Filled, Icons.Add, 44f, 22f);

            var layout = screen.gameObject.AddComponent<LibraryLayout>();
            SerializedWiring.Set(layout, "bar", bar);
            SerializedWiring.Set(layout, "scroll", (RectTransform)scroll.transform);
            SerializedWiring.Set(layout, "title", title);
            SerializedWiring.Set(layout, "viewSwitch", (RectTransform)views.transform);
            SerializedWiring.Set(layout, "settings", (RectTransform)settings.transform);
            SerializedWiring.Set(layout, "newPlan", (RectTransform)newPlan.transform);
            SerializedWiring.Set(layout, "floatingNewPlan", floating.gameObject);

            SerializedWiring.Set(screen, "layout", layout);
            SerializedWiring.Set(screen, "settingsButton", settings);
            SerializedWiring.Set(screen, "newPlanButtons", new[] { newPlan, floating });
            SerializedWiring.Set(screen, "viewSwitch", views);
            SerializedWiring.Set(screen, "scroll", scroll);
            SerializedWiring.Set(screen, "pull", pull);
            SerializedWiring.Set(screen, "grid", grid);
            SerializedWiring.Set(screen, "cardTemplate", card);
            SerializedWiring.Set(screen, "placeholders", placeholders);
            SerializedWiring.Set(screen, "banner", banner);
            SerializedWiring.Set(screen, "bannerText", bannerText);
            SerializedWiring.Set(screen, "bannerButton", bannerButton);
            SerializedWiring.Set(screen, "message", message);
            return screen;
        }

        static PullToRefresh AddPull(MomentumScroll scroll)
        {
            var top = new Vector2(0.5f, 1f);
            var holder = Place(Node("RefreshSpinner", scroll.viewport), top, top, top, new Vector2(0f, -14f), Vector2.one * 26f);
            holder.SetAsFirstSibling();
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Stretch(ActivityIndicator("Spinner", holder, 26f, Theme.SecondaryLabel).rectTransform);
            var pull = scroll.gameObject.AddComponent<PullToRefresh>();
            SerializedWiring.Set(pull, "scroll", scroll);
            SerializedWiring.Set(pull, "spinner", group);
            return pull;
        }

        /// <summary>Says that the server can't be reached, above plans that were loaded while it could.</summary>
        static (GameObject banner, TMP_Text detail, Button settings) Banner(Transform parent)
        {
            var card = Card("OfflineBanner", parent);
            Row(card, Pad(16, 8, 10, 10), 12f);
            Icon("Icon", card, Icons.CloudOff, 24f, Theme.Orange);
            var copy = Node("Copy", card);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f);
            Label("Title", copy, "Server offline", TextStyle.Headline, Theme.Label, wrap: false);
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel);
            var settings = TextButton("SettingsButton", card, "Settings", ButtonStyle.Plain, height: 44f, radius: 10f);
            Size(settings, width: 104f, height: 44f);
            card.gameObject.SetActive(false);
            return (card.gameObject, detail, settings);
        }

        static PlanCard BuildCard(Transform parent)
        {
            var root = Node("PlanCard", parent);
            root.gameObject.AddComponent<CanvasGroup>();
            var body = Stretch(Node("Body", root));
            var background = Fill(body, Theme.Surface, CardRadius);
            DropShadow(body, 12f, 0.1f);
            var button = Pressable(body, background, 1f);
            body.gameObject.AddComponent<PressFeedback>();
            var hold = body.gameObject.AddComponent<LongPress>();

            var frame = Node("Frame", body);
            var drawing = Picture("Drawing", frame, PictureFit.Contain, radius: 0f);
            Stretch(drawing.rectTransform, 12f, 10f, 12f, 10f);
            var placeholder = Icon("Placeholder", frame, Icons.Apartment, 40f, Theme.TertiaryLabel);
            Stretch(placeholder.rectTransform);
            BottomSeparator(frame, 0f);
            var cover = Picture("Cover", frame, PictureFit.Fill, CardRadius);
            SerializedWiring.Set(cover, "squareBottom", true);
            var (badge, floors) = FloorsBadge(frame);

            var caption = Node("Caption", body);
            Stretch(caption, 14f, 0f, 14f, 0f);
            Column(caption, Pad(0, 0, 10, 0), 1f);
            var title = Label("Title", caption, "Plan", TextStyle.Headline, Theme.Label, wrap: false);
            var detail = Label("Detail", caption, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            var date = Label("Date", caption, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);

            var menu = IconButton("MenuButton", caption, Icons.MoreHoriz, 44f, 22f, Theme.SecondaryLabel, Color.clear);
            menu.GetComponent<LayoutElement>().ignoreLayout = true;
            Place((RectTransform)menu.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(12f, 0f), Vector2.one * 44f);

            var split = body.gameObject.AddComponent<PictureSplit>();
            SerializedWiring.Set(split, "picture", frame);
            SerializedWiring.Set(split, "caption", caption);

            var card = root.gameObject.AddComponent<PlanCard>();
            SerializedWiring.Set(card, "button", button);
            SerializedWiring.Set(card, "hold", hold);
            SerializedWiring.Set(card, "menuButton", menu);
            SerializedWiring.Set(card, "drawing", drawing);
            SerializedWiring.Set(card, "cover", cover);
            SerializedWiring.Set(card, "placeholder", placeholder.gameObject);
            SerializedWiring.Set(card, "floorsBadge", badge);
            SerializedWiring.Set(card, "floorsText", floors);
            SerializedWiring.Set(card, "titleText", title);
            SerializedWiring.Set(card, "detailText", detail);
            SerializedWiring.Set(card, "dateText", date);
            return card;
        }

        static (GameObject badge, TMP_Text text) FloorsBadge(Transform parent)
        {
            var badge = Place(Node("Floors", parent), Vector2.up, Vector2.up, Vector2.up, new Vector2(10f, -10f), new Vector2(0f, 24f));
            Fill(badge, Theme.Glass, 12f);
            Row(badge, Pad(10, 10, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(badge, horizontal: true, vertical: false);
            var text = Label("Label", badge, "", TextStyle.Footnote, Theme.OnGlass, TextAlignmentOptions.Center, wrap: false);
            text.fontWeight = FontWeight.SemiBold;
            return (badge.gameObject, text);
        }

        /// <summary>Grey shapes where the cards will be, breathing while the plans load.</summary>
        static GameObject Placeholders(Transform parent)
        {
            var grid = Node("Placeholders", parent);
            grid.gameObject.AddComponent<CardGrid>();
            grid.gameObject.AddComponent<CanvasGroup>();
            grid.gameObject.AddComponent<Canvas>();
            grid.gameObject.AddComponent<Pulse>();
            for (var i = 0; i < PlaceholderCards; i++)
            {
                var body = Card("Card", grid, CardRadius);
                var frame = Node("Frame", body);
                Fill(frame, Theme.Fill, CardRadius);
                var caption = Stretch(Node("Caption", body), 14f, 0f, 14f, 0f);
                void Bar(float top, float share, float height) =>
                    Fill(Place(Node("Bar", caption), Vector2.up, new Vector2(share, 1f), Vector2.up, new Vector2(0f, -top), new Vector2(0f, height)), Theme.Fill, height / 2f);
                Bar(16f, 0.7f, 14f);
                Bar(42f, 0.5f, 11f);
                var split = body.gameObject.AddComponent<PictureSplit>();
                SerializedWiring.Set(split, "picture", frame);
                SerializedWiring.Set(split, "caption", caption);
            }
            grid.gameObject.SetActive(false);
            return grid.gameObject;
        }

        static MessagePanel Message(Transform parent)
        {
            var middle = Vector2.one * 0.5f;
            var column = Place(Node("Message", parent), middle, middle, middle, new Vector2(0f, -10f), new Vector2(340f, 0f));
            Column(column, Pad(0), 8f, TextAnchor.MiddleCenter);
            FitContent(column, horizontal: false, vertical: true);

            var badgeRow = Node("BadgeRow", column);
            Row(badgeRow, Pad(0, 0, 0, 12), 0f, TextAnchor.MiddleCenter);
            var badge = Node("Badge", badgeRow);
            Size(badge, width: 88f, height: 88f);
            Fill(badge, Theme.AccentTint, 24f);
            var icon = Icon("Icon", badge, Icons.ViewInAr, 46f, Theme.Accent);
            Stretch(icon.rectTransform);

            var title = Label("Title", column, "", TextStyle.Title1, Theme.Label, TextAlignmentOptions.Center);
            var detail = Label("Detail", column, "", TextStyle.Body, Theme.SecondaryLabel, TextAlignmentOptions.Center);
            Spacer(column, 14f);
            var primary = TextButton("PrimaryButton", column, "", ButtonStyle.Filled);
            var secondary = TextButton("SecondaryButton", column, "", ButtonStyle.Tinted);

            var panel = column.gameObject.AddComponent<MessagePanel>();
            SerializedWiring.Set(panel, "iconText", icon);
            SerializedWiring.Set(panel, "titleText", title);
            SerializedWiring.Set(panel, "detailText", detail);
            SerializedWiring.Set(panel, "primaryButton", primary);
            SerializedWiring.Set(panel, "primaryLabel", primary.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(panel, "secondaryButton", secondary);
            SerializedWiring.Set(panel, "secondaryLabel", secondary.GetComponentInChildren<TMP_Text>());
            column.gameObject.SetActive(false);
            return panel;
        }

        static Button FloatingNewPlan(Transform parent)
        {
            var bottom = new Vector2(0.5f, 0f);
            var button = TextButton("FloatingNewPlan", parent, "New plan", ButtonStyle.Filled, Icons.Add, 52f, 26f);
            var rect = Place((RectTransform)button.transform, bottom, bottom, bottom, new Vector2(0f, 14f), new Vector2(164f, 52f));
            DropShadow(rect, 14f, 0.28f);
            OwnCanvas(rect);
            return button;
        }
    }
}
