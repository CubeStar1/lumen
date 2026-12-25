using System.Linq;
using FloorPlanViz.Geometry;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.DetailBuilder;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the parts of Vastu: its panels on a plan's page, the compass around the floor plan and the screen that sets the direction.</summary>
    static class VastuBuilder
    {
        const float ScoreSize = 72f;
        const float CopyHeight = 172f;
        const float ReadingHeight = 104f;
        const float ActionsHeight = 116f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static (VastuPanel panel, RectTransform body, RectTransform backing) Panel(Transform parent, DetailLayout layout)
        {
            var panel = Page<VastuPanel>("Vastu", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var close = HeaderButton("CloseButton", header, Icons.Close, 22f, isLeft: true);
            var direction = HeaderButton("DirectionButton", header, Icons.Explore, 22f, isLeft: false);
            var detail = HeaderTitle(header, "Vastu");

            var summary = Node("Summary", content);
            Row(summary, Pad(0, 0, 2, 14), 16f);
            var score = Node("Score", summary);
            Size(score, width: ScoreSize, height: ScoreSize);
            var ring = Stretch(Node("Ring", score)).gameObject.AddComponent<VerdictRing>();
            ring.raycastTarget = false;
            var count = Label("Count", score, "", TextStyle.Title3, Theme.Label, TextAlignmentOptions.Center, wrap: false);
            Stretch(count.rectTransform);
            var copy = Node("Copy", summary);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 2f, TextAnchor.MiddleLeft);
            var headline = Label("Headline", copy, "", TextStyle.Headline, Theme.Label, wrap: false);
            var tally = Label("Tally", copy, "", TextStyle.Subhead, Theme.SecondaryLabel);

            var row = Finding(content);
            Spacer(content, 12f);
            Label("Note", content, "Traditional guidance. Sources differ on some rooms.", TextStyle.Footnote, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "slidingPanel", content.parent as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -36f));
            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "directionButton", direction);
            SerializedWiring.Set(panel, "directionText", detail);
            SerializedWiring.Set(panel, "ring", ring);
            SerializedWiring.Set(panel, "scoreText", count);
            SerializedWiring.Set(panel, "headlineText", headline);
            SerializedWiring.Set(panel, "tallyText", tally);
            SerializedWiring.Set(panel, "rowTemplate", row);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static FindingRow Finding(Transform parent)
        {
            var list = Node("Findings", parent);
            Column(list, Pad(0), 0f);
            var rect = Node("FindingRow", list);
            Size(rect, height: 58f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
            Row(rect, Pad(0), 12f);
            var (_, icon) = RoomBadge(rect, 36f, 20f, 10f);
            var copy = Node("Copy", rect);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "", TextStyle.Body, Theme.Label, wrap: false);
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var mark = Icon("Mark", rect, Icons.CheckCircle, 22f, Theme.Green);

            var row = rect.gameObject.AddComponent<FindingRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "markText", mark);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 48f));
            return row;
        }

        public static (FindingPanel panel, RectTransform body, RectTransform backing) FindingDetail(Transform parent, DetailLayout layout)
        {
            var panel = Page<FindingPanel>("Finding", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var back = HeaderButton("BackButton", header, Icons.ChevronLeft, 26f, isLeft: true);
            HeaderTitle(header, "Vastu").text = "All rooms";

            var title = Node("Title", content);
            Row(title, Pad(0, 0, 0, 16), 14f);
            var (badge, icon) = RoomBadge(title, 52f, 28f, 14f);
            var copy = Node("Copy", title);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "", TextStyle.Title1, Theme.Label, wrap: false);
            name.fontSize = 24f;
            var zone = Label("Zone", copy, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);

            var verdict = Label("Verdict", content, "", TextStyle.Body, Theme.Label);
            Spacer(content, 8f);
            var reason = Label("Reason", content, "", TextStyle.Subhead, Theme.SecondaryLabel);
            Spacer(content, 16f);

            var actions = Node("Actions", content);
            Column(actions, Pad(0), 10f);
            var closeCall = Card("CloseCall", actions, 14f, Color.Lerp(Color.white, Theme.Orange, 0.12f));
            Row(closeCall, Pad(14, 14, 12, 12), 12f, TextAnchor.UpperLeft);
            Icon("Icon", closeCall, Icons.Explore, 22f, Theme.Orange);
            var near = Label("Text", closeCall, "", TextStyle.Subhead, Theme.Label);
            Size(near, width: 0f, flexibleWidth: 1f);
            var fix = TextButton("FixButton", actions, "Fix with Lumen", ButtonStyle.Filled, Icons.AutoAwesome, 48f);
            var direction = TextButton("DirectionButton", actions, "Check direction", ButtonStyle.Tinted, height: 48f);
            var bedroom = TextButton("BedroomButton", actions, "Make this the main bedroom", ButtonStyle.Tinted, height: 48f);

            Spacer(content, 24f);
            var places = Label("PlacesTitle", content, "", TextStyle.Headline, Theme.Label);
            Spacer(content, 10f);
            var chips = Node("Places", content).gameObject.AddComponent<FlowLayout>();

            SerializedWiring.Set(panel, "slidingPanel", content.parent as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(36f, 0f));
            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "iconBackground", badge);
            SerializedWiring.Set(panel, "iconText", icon);
            SerializedWiring.Set(panel, "nameText", name);
            SerializedWiring.Set(panel, "zoneText", zone);
            SerializedWiring.Set(panel, "verdictText", verdict);
            SerializedWiring.Set(panel, "reasonText", reason);
            SerializedWiring.Set(panel, "closeCall", closeCall.gameObject);
            SerializedWiring.Set(panel, "closeCallText", near);
            SerializedWiring.Set(panel, "fixButton", fix);
            SerializedWiring.Set(panel, "directionButton", direction);
            SerializedWiring.Set(panel, "bedroomButton", bedroom);
            SerializedWiring.Set(panel, "placesTitle", places);
            SerializedWiring.Set(panel, "chipTemplate", Chip(chips.transform));
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static PlaceChip Chip(Transform parent)
        {
            var rect = Node("Chip", parent);
            Size(rect, height: 30f);
            var background = Fill(rect, Theme.Fill, 9f);
            Row(rect, Pad(11, 11, 0, 0), 0f, TextAnchor.MiddleCenter);
            var label = Label("Label", rect, "", TextStyle.Footnote, Theme.Label, wrap: false);
            label.fontWeight = FontWeight.Medium;
            var chip = rect.gameObject.AddComponent<PlaceChip>();
            SerializedWiring.Set(chip, "background", background);
            SerializedWiring.Set(chip, "labelText", label);
            return chip;
        }

        /// <summary>The compass around a floor plan, which it is a child of to fade with it.</summary>
        public static CompassWheel Wheel(PlanOutlineGraphic outline)
        {
            var wheel = Stretch(Node("Compass", outline.transform)).gameObject.AddComponent<CompassWheel>();
            wheel.raycastTarget = false;
            SerializedWiring.Set(wheel, "outline", outline);
            SerializedWiring.Set(wheel, "letters", Letters(wheel.transform, _ => TextStyle.Headline));
            wheel.gameObject.SetActive(false);
            return wheel;
        }

        static TMP_Text[] Letters(Transform parent, System.Func<int, TextStyle> style) => Enumerable.Range(0, Bearing.Sectors).Select(i =>
        {
            var letter = Label(Bearing.Letter(i), parent, Bearing.Letter(i), style(i), Color.white, TextAlignmentOptions.Center);
            letter.textWrappingMode = TextWrappingModes.NoWrap;
            Place(letter.rectTransform, Middle, Middle, Middle, Vector2.zero, new Vector2(60f, 30f));
            return letter;
        }).ToArray();

        public static CompassScreen Direction(Transform root)
        {
            var screen = Page<CompassScreen>("Direction", root);
            Fill(Stretch(Node("Back", screen.transform)), Theme.Brand).raycastTarget = true;
            var safe = Stretch(Node("Safe", screen.transform));
            safe.gameObject.AddComponent<SafeAreaPanel>();

            var dialArea = Place(Node("Dial", safe), Middle, Middle, Middle, Vector2.zero, Vector2.one * 360f);
            HitArea(dialArea);
            var pad = dialArea.gameObject.AddComponent<TurnPad>();
            var dial = Stretch(Node("Marks", dialArea)).gameObject.AddComponent<CompassDial>();
            dial.raycastTarget = false;
            var letters = Letters(dial.transform, i => i % 2 == 0 ? TextStyle.Title3 : TextStyle.Footnote);
            for (var i = 0; i < letters.Length; i++)
            {
                var at = Middle + Bearing.Towards(i * Bearing.Sector) * 0.37f;
                Place(letters[i].rectTransform, at, at, Middle, Vector2.zero, new Vector2(60f, 30f));
                letters[i].rectTransform.localEulerAngles = Vector3.back * (i * Bearing.Sector);
            }
            letters[0].color = Theme.Hex(0xFF7A70);
            var sketch = Place(Node("Plan", dialArea), Vector2.one * 0.27f, Vector2.one * 0.73f, Middle, Vector2.zero, Vector2.zero).gameObject.AddComponent<PlanSketch>();
            sketch.raycastTarget = false;
            sketch.color = Color.white.WithAlpha(0.8f);
            var top = new Vector2(0.5f, 1f);
            var pointer = Icon("Pointer", dialArea, Icons.Navigation, 24f, Theme.Hologram);
            Place(pointer.rectTransform, top, top, new Vector2(0.5f, 0.35f), Vector2.zero, Vector2.one * 28f);

            var copy = Place(Node("Copy", safe), Vector2.up, Vector2.one, top, new Vector2(0f, -56f), new Vector2(-48f, CopyHeight));
            Column(copy, Pad(0), 10f, TextAnchor.UpperCenter);
            var title = Serif("Title", copy, 38f, Color.white);
            var hint = Label("Hint", copy, "", TextStyle.Body, Color.white.WithAlpha(0.7f), TextAlignmentOptions.Center);
            var door = DoorButton(copy);

            var bottom = new Vector2(0.5f, 0f);
            var reading = Place(Node("Reading", safe), Vector2.zero, Vector2.right, bottom, new Vector2(0f, ActionsHeight + 24f), new Vector2(-48f, ReadingHeight));
            Column(reading, Pad(0), 4f, TextAnchor.MiddleCenter);
            var bearing = Label("Bearing", reading, "", TextStyle.LargeTitle, Color.white, TextAlignmentOptions.Center, wrap: false);
            var signal = Label("Signal", reading, "", TextStyle.Subhead, Color.white, TextAlignmentOptions.Center, wrap: false);

            var actions = Place(Node("Actions", safe), Vector2.zero, Vector2.right, bottom, new Vector2(0f, 12f), new Vector2(-40f, ActionsHeight));
            Column(actions, Pad(0), 6f, TextAnchor.UpperCenter);
            var set = TextButton("SetButton", actions, "Set direction", ButtonStyle.Filled);
            var mode = TextButton("ModeButton", actions, "", ButtonStyle.Plain, height: 44f);
            var modeText = mode.GetComponentInChildren<TMP_Text>();
            modeText.color = Color.Lerp(Theme.Accent, Color.white, 0.6f);
            modeText.fontSize = 15f;

            var corner = Vector2.up;
            var close = IconButton("CloseButton", safe, Icons.Close, 40f, 22f, Color.white, Color.white.WithAlpha(0.14f));
            Place((RectTransform)close.transform, corner, corner, corner, new Vector2(16f, -8f), Vector2.one * 40f);

            SerializedWiring.Set(screen, "area", safe);
            SerializedWiring.Set(screen, "copy", copy);
            SerializedWiring.Set(screen, "dialArea", dialArea);
            SerializedWiring.Set(screen, "reading", reading);
            SerializedWiring.Set(screen, "actions", actions);
            SerializedWiring.Set(screen, "closeButton", close);
            SerializedWiring.Set(screen, "titleText", title);
            SerializedWiring.Set(screen, "hintText", hint);
            SerializedWiring.Set(screen, "dial", dial);
            SerializedWiring.Set(screen, "sketch", sketch);
            SerializedWiring.Set(screen, "pad", pad);
            SerializedWiring.Set(screen, "bearingText", bearing);
            SerializedWiring.Set(screen, "signalText", signal);
            SerializedWiring.Set(screen, "doorButton", door);
            SerializedWiring.Set(screen, "doorText", door.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(screen, "setButton", set);
            SerializedWiring.Set(screen, "modeButton", mode);
            SerializedWiring.Set(screen, "modeText", modeText);
            return screen;
        }

        /// <summary>Names the door that is taken for the main one, for homes with several.</summary>
        static Button DoorButton(Transform parent)
        {
            var line = Node("Door", parent);
            Row(line, Pad(0), 0f, TextAnchor.MiddleCenter);
            var rect = Node("DoorButton", line);
            Size(rect, height: 34f);
            var button = Pressable(rect, Fill(rect, Color.white.WithAlpha(0.14f), 17f), 0.7f);
            Row(rect, Pad(14, 8, 0, 0), 4f, TextAnchor.MiddleCenter);
            var label = Label("Label", rect, "", TextStyle.Subhead, Color.white, wrap: false);
            label.fontWeight = FontWeight.Medium;
            label.transform.SetAsFirstSibling();
            Icon("Chevron", rect, Icons.ExpandMore, 20f, Color.white.WithAlpha(0.7f));
            return button;
        }
    }
}
