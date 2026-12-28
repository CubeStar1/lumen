using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the top of a plan's page and the headers of the panels that cover it.</summary>
    static class HeaderBuilder
    {
        /// <summary>How much of a panel the name of a place takes up, with the way back over it and the facts under it.</summary>
        public const float PlaceHeight = 130f;
        const float FactsHeight = 40f;
        const float Side = PanelFrames.TextSide;
        const float TitleSize = 32f;

        /// <summary>A badge's usual size. The corners of others are in proportion.</summary>
        const float BadgeSize = 34f;

        static readonly Vector2 Top = new(0.5f, 1f);

        /// <param name="tabs">The page's tabs, which have a sheet of glass of their own.</param>
        public static PlanHeader Plan(PanelFrames frames, SegmentedControl tabs)
        {
            var rect = frames.Header(PlaceHeight);
            OwnCanvas(rect);
            var header = rect.gameObject.AddComponent<PlanHeader>();
            Home(rect, header);
            Room(rect, header);
            SerializedWiring.Set(header, "tabs", tabs);
            return header;
        }

        static void Home(Transform parent, PlanHeader header)
        {
            var home = Stretch(Node("Home", parent));
            var line = Line(home, 0f, 44f, 0f);
            var button = Pressable(line, HitArea(line), 1f);
            line.GetComponent<HorizontalLayoutGroup>().spacing = 9f;
            var title = Serif("Title", line, TitleSize, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            var arrow = Node("Arrow", line);
            Size(arrow, width: 26f, height: 26f);
            Fill(arrow, Theme.Shade, Corner.Round);
            Stretch(Icon("Icon", arrow, Icons.ExpandMore, 20f, Theme.Brand).rectTransform);
            var facts = Facts(home, 0f);

            var corner = Vector2.one;
            var cover = TextButton("CoverButton", home, "Renders", ButtonStyle.Smoke, null, SmallButton);
            Place((RectTransform)cover.transform, corner, corner, corner, new Vector2(-14f, -14f), new Vector2(134f, SmallButton));
            var words = cover.GetComponentInChildren<TMP_Text>();
            Icon("Chevron", words.transform.parent, Icons.ChevronRight, 18f, Color.white);

            SerializedWiring.Set(header, "home", home.gameObject);
            SerializedWiring.Set(header, "titleLine", line);
            SerializedWiring.Set(header, "titleButton", button);
            SerializedWiring.Set(header, "titleText", title);
            SerializedWiring.Set(header, "titleArrow", arrow.gameObject);
            SerializedWiring.Set(header, "homeFacts", facts);
            SerializedWiring.Set(header, "coverButton", cover);
            SerializedWiring.Set(header, "coverText", words);
        }

        static void Room(Transform parent, PlanHeader header)
        {
            var place = Stretch(Node("Place", parent));
            var back = Link("BackButton", place, "", height: 26f);
            Place((RectTransform)back.transform, Vector2.up, Vector2.one, Top, new Vector2(-3f, -7f), new Vector2(-2f * Side, 26f));
            Icon("Chevron", back.transform, Icons.ChevronLeft, 20f, Theme.Accent).transform.SetAsFirstSibling();
            var tab = back.transform.Find("Label").GetComponent<TMP_Text>();
            tab.fontSize = 14f;

            var line = Line(place, 32f, 42f, 11f);
            var (badge, icon) = Badge(line, BadgeSize, 21f);
            var name = Serif("Name", line, TitleSize, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            Size(name, width: 0f, flexibleWidth: 1f);
            var steps = Node("Steps", line);
            Row(steps, Pad(0), 8f);
            var previous = IconButton("PreviousButton", steps, Icons.ChevronLeft, SmallButton, 24f, Theme.Brand, Theme.Shade);
            var next = IconButton("NextButton", steps, Icons.ChevronRight, SmallButton, 24f, Theme.Brand, Theme.Shade);
            var facts = Facts(place, 82f);

            SerializedWiring.Set(header, "place", place.gameObject);
            SerializedWiring.Set(header, "backButton", back);
            SerializedWiring.Set(header, "backText", tab);
            SerializedWiring.Set(header, "badge", badge);
            SerializedWiring.Set(header, "badgeIcon", icon);
            SerializedWiring.Set(header, "placeName", name);
            SerializedWiring.Set(header, "placeFacts", facts);
            SerializedWiring.Set(header, "steps", steps.gameObject);
            SerializedWiring.Set(header, "previousButton", previous);
            SerializedWiring.Set(header, "nextButton", next);
            place.gameObject.SetActive(false);
        }

        /// <summary>A row of facts, each a value under a few quiet words, with hairlines between them.</summary>
        static FactStrip Facts(Transform parent, float top)
        {
            var strip = Place(Node("Facts", parent), Vector2.up, Vector2.one, Top, new Vector2(0f, -top), new Vector2(-2f * Side, FactsHeight));
            Row(strip, Pad(0), 0f, TextAnchor.UpperLeft, expand: true);

            var cell = Node("Fact", strip);
            var button = Pressable(cell, HitArea(cell), 0.6f);
            cell.gameObject.AddComponent<PressFeedback>();
            var layout = Column(cell, Pad(0), 1f);
            var divider = Node("Divider", cell);
            divider.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(divider, Vector2.zero, Vector2.up, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(Hairline, 0f));
            Fill(divider, Theme.Separator);
            var caption = Label("Caption", cell, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            caption.fontSize = 12f;
            var line = Node("Line", cell);
            Row(line, Pad(0), 0f);
            var dot = Node("Dot", line);
            Size(dot, width: 16f, height: 9f);
            var mark = Fill(Place(Node("Mark", dot), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.one * 9f), Color.clear, 4.5f);
            var value = Label("Value", line, "", TextStyle.Headline, Theme.Label, wrap: false);
            value.fontSize = 16f;
            var arrows = Icon("Arrows", line, Icons.UnfoldMore, 17f, Theme.Accent);

            var fact = cell.gameObject.AddComponent<FactCell>();
            SerializedWiring.Set(fact, "button", button);
            SerializedWiring.Set(fact, "layout", layout);
            SerializedWiring.Set(fact, "divider", divider.gameObject);
            SerializedWiring.Set(fact, "captionText", caption);
            SerializedWiring.Set(fact, "dotSpace", dot.gameObject);
            SerializedWiring.Set(fact, "dot", mark);
            SerializedWiring.Set(fact, "valueText", value);
            SerializedWiring.Set(fact, "arrows", arrows.gameObject);
            var facts = strip.gameObject.AddComponent<FactStrip>();
            SerializedWiring.Set(facts, "template", fact);
            return facts;
        }

        static RectTransform Line(Transform parent, float top, float height, float spacing)
        {
            var line = Place(Node("Line", parent), Vector2.up, Vector2.one, Top, new Vector2(0f, -top), new Vector2(-2f * Side, height));
            Row(line, Pad(0), spacing);
            return line;
        }

        /// <summary>The tinted square with an icon that stands for a room.</summary>
        public static (Image badge, TMP_Text icon) Badge(Transform parent, float size, float iconSize)
        {
            var badge = Node("Badge", parent);
            Size(badge, width: size, height: size);
            badge.sizeDelta = Vector2.one * size;
            var fill = Fill(badge, Theme.Fill, size * Corner.Tile / BadgeSize);
            var icon = Icon("Icon", badge, Icons.Category, iconSize, new Color(0f, 0f, 0f, 0.55f));
            Stretch(icon.rectTransform);
            return (fill, icon);
        }

        /// <summary>The header of a panel that covers the page's own: a title with a line under it, and room for buttons on its right.</summary>
        /// <returns>The line under the title, and where the buttons go.</returns>
        public static (TMP_Text detail, RectTransform buttons, Button back) Cover(Transform header, string title, bool hasBack)
        {
            var line = Line(header, 16f, 40f, 4f);
            Button back = null;
            if (hasBack)
            {
                back = IconButton("BackButton", line, Icons.ChevronLeft, 32f, 28f, Theme.Accent, Color.clear);
                line.offsetMin += Vector2.left * 8f;
            }
            var name = Serif("Title", line, TitleSize, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            name.text = title;
            Size(name, width: 0f, flexibleWidth: 1f);
            var buttons = Node("Buttons", line);
            Row(buttons, Pad(0), 2f);

            var under = Line(header, 57f, 20f, 0f);
            if (hasBack)
                under.offsetMin += Vector2.right * 28f;
            var detail = Label("Detail", under, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            detail.fontSize = 14f;
            Size(detail, width: 0f, flexibleWidth: 1f);
            return (detail, buttons, back);
        }

        public static Button CoverButton(string name, Transform buttons, string glyph) =>
            IconButton(name, buttons, glyph, 38f, 23f, Theme.Brand, Color.clear);
    }
}
