using FloorPlanViz.Stage;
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
        const int PhoneSide = (int)LibraryLayout.PhoneSide;
        const int TabletSide = (int)LibraryLayout.TabletSide;
        const float CardRadius = 24f;
        const float StripInset = 7f;
        const float StripHeight = 50f;
        const int PlaceholderCards = 8;
        const float FadeBelow = 58f;
        const float FaintInk = 0.8f;

        /// <summary>How far colours run past the safe area, or past where the page can be pulled to.</summary>
        const float Overhang = 600f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static LibraryScreen Build(Transform root)
        {
            var screen = Page<LibraryScreen>("Library", root);
            var (scroll, content) = Scroll("Scroll", screen.transform, Pad(PhoneSide, PhoneSide, 0, 104), 16f, MaxWidth, TabletSide);
            var pull = AddPull(scroll);

            var (hero, portrait) = Hero(content);
            var (banner, bannerText, bannerButton) = Banner(content);
            var (heading, count) = Heading(content);
            var grid = Grid("Plans", content);
            var card = BuildCard(grid);
            var placeholders = Placeholders(content);
            var welcome = Welcome(screen.transform);
            var message = Message(screen.transform);

            TopShade(screen.transform, scroll);
            var (corner, settings, newPlan) = Corner(screen.transform, portrait);
            var foot = Place(Node("Foot", screen.transform), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(0f, 54f));
            OwnCanvas(foot);
            var floating = TextButton("NewPlanButton", foot, "New plan", ButtonStyle.GlassAccent, Icons.Add, 54f, Round);
            var right = new Vector2(1f, 0.5f);
            Place((RectTransform)floating.transform, right, right, right, Vector2.zero, new Vector2(148f, 54f));
            var views = Segmented("Views", heading, Track.Glass);
            views.GetComponent<LayoutElement>().ignoreLayout = true;

            var layout = screen.gameObject.AddComponent<LibraryLayout>();
            SerializedWiring.Set(layout, "corner", corner);
            SerializedWiring.Set(layout, "newPlan", newPlan.gameObject);
            SerializedWiring.Set(layout, "viewSwitch", (RectTransform)views.transform);
            SerializedWiring.Set(layout, "heading", heading);
            SerializedWiring.Set(layout, "foot", foot);

            SerializedWiring.Set(screen, "layout", layout);
            SerializedWiring.Set(screen, "hero", hero);
            SerializedWiring.Set(screen, "welcome", welcome);
            SerializedWiring.Set(screen, "countText", count);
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

        /// <summary>The plan worked on last, across the whole width, and the room it takes up in the list below.</summary>
        static (LibraryHero hero, RoundedPicture portrait) Hero(Transform content)
        {
            var top = new Vector2(0.5f, 1f);
            var rect = Place(Node("Hero", content), Vector2.up, Vector2.one, top, Vector2.zero, new Vector2(0f, 460f));
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var space = Size(Node("HeroSpace", content), height: 460f);

            var sky = Fill(Stretch(Node("Sky", rect), bottom: -FadeBelow, top: -Overhang), Theme.Background);
            var portrait = Portrait(rect, rect);
            portrait.rectTransform.pivot = top;
            // The model reaches down behind the list's title, so the page comes up over it from a little below.
            var fade = Place(Node("Fade", rect), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, -FadeBelow), new Vector2(0f, FadeBelow + 88f));
            Fade(fade, Theme.Background, 0.9f);

            var title = Wordmark(rect, 50f);
            Place(title.rectTransform, Vector2.up, Vector2.up, Vector2.up, Vector2.zero, new Vector2(260f, 76f));
            var copy = Node("Copy", rect);
            Column(copy, Pad(0), 4f);
            var name = Serif("Name", copy, 54f, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            var detail = Label("Detail", copy, "", TextStyle.Subhead, Theme.Brand.WithAlpha(FaintInk), wrap: false);
            var open = TextButton("OpenButton", rect, "Open", ButtonStyle.GlassAccent, height: 48f, radius: Round);
            var ar = TextButton("ArButton", rect, "View in AR", ButtonStyle.Glass, Icons.ViewInAr, 48f, Round);
            foreach (var button in new[] { open, ar })
                button.GetComponentsInChildren<TMP_Text>()[^1].fontSize = 15.5f;

            var hero = rect.gameObject.AddComponent<LibraryHero>();
            SerializedWiring.Set(hero, "sky", sky);
            SerializedWiring.Set(hero, "picture", portrait.GetComponent<HomePicture>());
            SerializedWiring.Set(hero, "fade", fade.gameObject);
            SerializedWiring.Set(hero, "space", space);
            SerializedWiring.Set(hero, "title", title);
            SerializedWiring.Set(hero, "copy", copy);
            SerializedWiring.Set(hero, "nameText", name);
            SerializedWiring.Set(hero, "detailText", detail);
            SerializedWiring.Set(hero, "openButton", open);
            SerializedWiring.Set(hero, "openText", open.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(hero, "arButton", ar);
            return (hero, portrait);
        }

        /// <summary>A model on plain sky, which runs on into the area around it.</summary>
        static RoundedPicture Portrait(Transform parent, RectTransform extent)
        {
            var portrait = Picture("Portrait", parent, PictureFit.Fill, radius: 0f);
            Place(portrait.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.one * 100f);
            portrait.gameObject.AddComponent<HomePicture>();
            return UnderGlass(portrait, extent);
        }

        static (RectTransform row, TMP_Text count) Heading(Transform content)
        {
            var row = Node("Heading", content);
            Size(row, height: 42f);
            Row(row, Pad(0), 9f);
            Label("Title", row, "All plans", TextStyle.Title3, Theme.Label, wrap: false);
            var count = Label("Count", row, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            Spacer(row, flexible: true);
            return (row, count);
        }

        static RectTransform Grid(string name, Transform content)
        {
            var rect = Node(name, content);
            var grid = rect.gameObject.AddComponent<CardGrid>();
            SerializedWiring.Set(grid, "gap", 16f);
            SerializedWiring.Set(grid, "captionHeight", 10f);
            SerializedWiring.Set(grid, "compactCaptionHeight", 42f);
            return rect;
        }

        /// <summary>Settings and New plan, which stay in the corner as the page scrolls.</summary>
        static (RectTransform corner, Button settings, Button newPlan) Corner(Transform screen, RoundedPicture portrait)
        {
            var corner = Place(Node("Corner", screen), Vector2.one, Vector2.one, Vector2.one, Vector2.zero, new Vector2(0f, 46f));
            OwnCanvas(corner);
            Row(corner, Pad(0), 12f, TextAnchor.MiddleRight);
            FitContent(corner, horizontal: true, vertical: false);
            var settings = GlassButton("SettingsButton", corner, Icons.Settings, 46f, 23f);
            var newPlan = TextButton("NewPlanButton", corner, "New plan", ButtonStyle.GlassAccent, Icons.Add, 46f, Round);
            Size(newPlan, width: 140f, height: 46f);
            newPlan.GetComponentsInChildren<TMP_Text>()[^1].fontSize = 15.5f;
            LayOver(corner, portrait);
            return (corner, settings, newPlan);
        }

        /// <summary>Keeps the clock and the corner's buttons readable once the cards have come up under them.</summary>
        static void TopShade(Transform screen, MomentumScroll scroll)
        {
            var shade = Place(Node("TopShade", screen), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 84f));
            shade.gameObject.AddComponent<Canvas>();
            var group = shade.gameObject.AddComponent<CanvasGroup>();
            (group.alpha, group.blocksRaycasts) = (0f, false);
            var slope = Stretch(Node("Slope", shade));
            slope.localEulerAngles = Vector3.forward * 180f;
            Fade(slope, Theme.Background);
            Fill(Place(Node("Above", shade), Vector2.up, Vector2.one, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 200f)), Theme.Background);
            var fadeIn = shade.gameObject.AddComponent<ScrollFadeIn>();
            SerializedWiring.Set(fadeIn, "scroll", scroll);
            SerializedWiring.Set(fadeIn, "target", group);
            SerializedWiring.Set(fadeIn, "threshold", 330f);
            SerializedWiring.Set(fadeIn, "range", 60f);
        }

        static WelcomePanel Welcome(Transform screen)
        {
            var rect = Stretch(Node("Welcome", screen));
            OwnCanvas(rect);
            Fill(Stretch(Node("Sky", rect), -Overhang, -Overhang, -Overhang, -Overhang), PlanStage.PortraitSky).raycastTarget = true;
            var portrait = Portrait(rect, rect);
            var copy = Node("Copy", rect);
            Column(copy, Pad(0), 12f);
            FitContent(copy, horizontal: false, vertical: true);
            var title = Serif("Title", copy, 46f, Theme.Brand, TextAlignmentOptions.Left);
            title.text = $"Welcome to {Theme.AppName}";
            Label("Detail", copy, "Choose a photo or scan of a floor plan, then walk around it in 3D.", TextStyle.Body, Theme.Brand.WithAlpha(FaintInk));
            Spacer(copy, 18f);
            var start = TextButton("NewPlanButton", copy, "New plan", ButtonStyle.GlassAccent, Icons.Add, 56f, Round);
            var sample = TextButton("SampleButton", copy, "Try the sample plan", ButtonStyle.Glass, height: 56f, radius: Round);

            var welcome = rect.gameObject.AddComponent<WelcomePanel>();
            SerializedWiring.Set(welcome, "picture", portrait.GetComponent<HomePicture>());
            SerializedWiring.Set(welcome, "copy", copy);
            SerializedWiring.Set(welcome, "newPlanButton", start);
            SerializedWiring.Set(welcome, "sampleButton", sample);
            rect.gameObject.SetActive(false);
            return welcome;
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
            var background = Fill(body, PlanStage.Paper, CardRadius);
            DropShadow(body, 12f, 0.08f);
            var button = Pressable(body, background, 1f);
            body.gameObject.AddComponent<PressFeedback>();
            var hold = body.gameObject.AddComponent<LongPress>();

            const float foot = StripInset + StripHeight;
            var drawing = Picture("Drawing", body, PictureFit.Contain, radius: 0f);
            Stretch(drawing.rectTransform, 12f, foot + 6f, 12f, 10f);
            var placeholder = Icon("Placeholder", body, Icons.Apartment, 40f, Theme.TertiaryLabel);
            Stretch(placeholder.rectTransform, bottom: foot);
            var cover = UnderGlass(Picture("Cover", body, PictureFit.Fill, CardRadius));
            var (badge, floors) = FloorsBadge(body);

            var strip = Place(Node("Strip", body), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, StripInset), new Vector2(-2f * StripInset, StripHeight));
            Glass(strip, GlassLook.Tag, CardRadius - StripInset);
            Row(strip, Pad(12, 2, 0, 0), 0f);
            var words = Node("Words", strip);
            Size(words, width: 0f, flexibleWidth: 1f);
            Column(words, Pad(0), 0f);
            var title = Label("Title", words, "Plan", TextStyle.Headline, Theme.Label, wrap: false);
            var detail = Label("Detail", words, "", TextStyle.Footnote, Theme.Label.WithAlpha(0.8f), wrap: false);
            var menu = IconButton("MenuButton", strip, Icons.MoreHoriz, 36f, 20f, Theme.Label.WithAlpha(0.8f), Color.clear);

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
            return card;
        }

        static (GameObject badge, TMP_Text text) FloorsBadge(Transform parent)
        {
            var badge = Place(Node("Floors", parent), Vector2.up, Vector2.up, Vector2.up, new Vector2(9f, -9f), new Vector2(0f, 26f));
            Glass(badge, GlassLook.Tag, Round);
            Row(badge, Pad(11, 11, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(badge, horizontal: true, vertical: false);
            var text = Label("Label", badge, "", TextStyle.Footnote, Theme.Label, TextAlignmentOptions.Center, wrap: false);
            (text.fontSize, text.fontWeight) = (12f, FontWeight.SemiBold);
            return (badge.gameObject, text);
        }

        /// <summary>Grey shapes where the cards will be, breathing while the plans load.</summary>
        static GameObject Placeholders(Transform parent)
        {
            var grid = Grid("Placeholders", parent);
            grid.gameObject.AddComponent<CanvasGroup>();
            grid.gameObject.AddComponent<Canvas>();
            grid.gameObject.AddComponent<Pulse>();
            for (var i = 0; i < PlaceholderCards; i++)
            {
                var card = Card("Card", grid, CardRadius, Theme.Fill);
                var strip = Place(Node("Strip", card), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, StripInset), new Vector2(-2f * StripInset, StripHeight));
                Fill(strip, Theme.Background, CardRadius - StripInset);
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
    }
}
