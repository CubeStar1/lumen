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
        public const float Height = 148f;
        const float Side = PanelFrames.TextSide;
        const float TabsHeight = 40f;

        /// <summary>From the foot of the names to that of the tabs.</summary>
        const float NamesFoot = TabsHeight + 12f;
        const float TitleSize = 32f;

        /// <summary>A badge's usual size. The corners of others are in proportion.</summary>
        const float BadgeSize = 34f;

        static readonly Vector2 Top = new(0.5f, 1f);

        public static PlanHeader Plan(PanelFrames frames)
        {
            var rect = frames.Header(Height);
            OwnCanvas(rect);
            var header = rect.gameObject.AddComponent<PlanHeader>();
            Home(rect, header);
            Room(rect, header);
            var tabs = Segmented("Tabs", rect, Track.Panel);
            Place((RectTransform)tabs.transform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(-2f * PanelFrames.Side, TabsHeight));
            SerializedWiring.Set(header, "tabs", tabs);
            return header;
        }

        static void Home(Transform parent, PlanHeader header)
        {
            var home = Stretch(Node("Home", parent), bottom: NamesFoot);
            var name = Line(home, 18f, 40f, 8f);
            var title = Serif("Name", name, TitleSize, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            Size(title, width: 0f, flexibleWidth: 1f);
            var more = IconButton("MoreButton", name, Icons.MoreHoriz, 40f, 24f, Theme.SecondaryLabel, Color.clear);

            var detail = Line(home, 60f, 24f, 8f);
            var size = Label("Size", detail, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            size.fontSize = 14f;
            Size(size, width: 0f, flexibleWidth: 1f);
            var version = Link("VersionButton", detail, "", height: 24f);
            var number = version.GetComponentInChildren<TMP_Text>();
            number.fontSize = 14f;
            Icon("Chevron", version.transform, Icons.ExpandMore, 18f, Theme.Accent);

            SerializedWiring.Set(header, "home", home.gameObject);
            SerializedWiring.Set(header, "homeName", title);
            SerializedWiring.Set(header, "homeSize", size);
            SerializedWiring.Set(header, "moreButton", more);
            SerializedWiring.Set(header, "versionButton", version);
            SerializedWiring.Set(header, "versionText", number);
        }

        static void Room(Transform parent, PlanHeader header)
        {
            var place = Stretch(Node("Place", parent), bottom: NamesFoot);
            var back = Link("BackButton", place, "", height: 26f);
            Place((RectTransform)back.transform, Vector2.up, Vector2.one, Top, new Vector2(-3f, -7f), new Vector2(-2f * Side, 26f));
            Icon("Chevron", back.transform, Icons.ChevronLeft, 20f, Theme.Accent).transform.SetAsFirstSibling();
            var plan = back.transform.Find("Label").GetComponent<TMP_Text>();
            plan.fontSize = 14f;

            var line = Line(place, 32f, 40f, 11f);
            var (badge, icon) = Badge(line, 34f, 21f);
            var name = Serif("Name", line, TitleSize, Theme.Brand, TextAlignmentOptions.Left, wrap: false);
            Size(name, width: 0f, flexibleWidth: 1f);
            var steps = Node("Steps", line);
            Row(steps, Pad(0), 2f);
            var previous = IconButton("PreviousButton", steps, Icons.ChevronLeft, 36f, 26f, Theme.Brand, Color.clear);
            var next = IconButton("NextButton", steps, Icons.ChevronRight, 36f, 26f, Theme.Brand, Color.clear);

            var detail = Line(place, 73f, 20f, 0f);
            var facts = Label("Detail", detail, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            facts.fontSize = 14f;
            Size(facts, width: 0f, flexibleWidth: 1f);

            SerializedWiring.Set(header, "place", place.gameObject);
            SerializedWiring.Set(header, "backButton", back);
            SerializedWiring.Set(header, "backText", plan);
            SerializedWiring.Set(header, "badge", badge);
            SerializedWiring.Set(header, "badgeIcon", icon);
            SerializedWiring.Set(header, "placeName", name);
            SerializedWiring.Set(header, "placeDetail", facts);
            SerializedWiring.Set(header, "steps", steps.gameObject);
            SerializedWiring.Set(header, "previousButton", previous);
            SerializedWiring.Set(header, "nextButton", next);
            place.gameObject.SetActive(false);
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
