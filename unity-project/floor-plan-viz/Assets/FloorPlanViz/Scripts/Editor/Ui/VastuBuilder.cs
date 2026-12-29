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
        const float ScoreSize = 76f;
        const float CopyHeight = 172f;
        const float ReadingHeight = 104f;
        const float ActionsHeight = 116f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static VastuPanel Panel(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<VastuPanel>("Vastu");
            Spacer(content, 12f);
            var summary = Card("Summary", content);
            Row(summary, Pad(CardInset, CardInset, 13, 13), 16f);
            var score = Node("Score", summary);
            Size(score, width: ScoreSize, height: ScoreSize);
            var ring = Stretch(Node("Ring", score)).gameObject.AddComponent<VerdictRing>();
            ring.raycastTarget = false;
            var count = Label("Count", score, "", TextStyle.Headline, Theme.Label, TextAlignmentOptions.Center, wrap: false);
            count.fontSize = 18f;
            Stretch(count.rectTransform);
            var copy = Node("Copy", summary);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 8f, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            var headline = Label("Headline", copy, "", TextStyle.Headline, Theme.Label, wrap: false);
            var improve = TextButton("ImproveButton", copy, "Improve with Lumen", ButtonStyle.Secondary, Icons.AutoAwesome, SmallButton);
            Size(improve, width: 194f, height: SmallButton);

            var groups = Node("Groups", content);
            Column(groups, Pad(0), 0f);
            var group = Group(groups);
            Label("Note", Copy("NoteCopy", content, 14), "Traditional guidance. Sources differ on some rooms.", TextStyle.Footnote, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "ring", ring);
            SerializedWiring.Set(panel, "scoreText", count);
            SerializedWiring.Set(panel, "headlineText", headline);
            SerializedWiring.Set(panel, "improveButton", improve);
            SerializedWiring.Set(panel, "groupTemplate", group);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static FindingGroup Group(Transform parent)
        {
            var list = Node("Group", parent);
            Column(list, Pad(0), 0f);
            var title = Heading(list, "Verdict").transform.parent.Find("Title").GetComponent<TMP_Text>();
            var group = list.gameObject.AddComponent<FindingGroup>();
            SerializedWiring.Set(group, "titleText", title);
            SerializedWiring.Set(group, "rowTemplate", Finding(ListCard("List", list)));
            return group;
        }

        static FindingRow Finding(Transform parent)
        {
            var (rect, button, badge, icon, name, detail, separator) = TallItem("FindingRow", parent);
            var mark = Icon("Mark", rect, Icons.CheckCircle, 22f, Theme.Green);
            var row = rect.gameObject.AddComponent<FindingRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "badge", badge);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "markText", mark);
            SerializedWiring.Set(row, "separator", separator);
            return row;
        }

        public static FindingPanel FindingDetail(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<FindingPanel>("Finding");
            var said = Copy("Said", content, 14, 12);
            var line = Node("Verdict", said);
            Row(line, Pad(0), 9f, TextAnchor.UpperLeft);
            var mark = Icon("Mark", line, Icons.CheckCircle, 21f, Theme.Green);
            var verdict = Label("Text", line, "", TextStyle.Headline, Theme.Label);
            Size(verdict, width: 0f, flexibleWidth: 1f);
            Spacer(said, 5f);
            var reason = Label("Reason", said, "", TextStyle.Subhead, Theme.SecondaryLabel);
            var zones = ListCard("Zones", content);

            var good = Places(zones, "Best", Icons.Check, Theme.Green);
            var fair = Places(zones, "Fine", Icons.RemoveCircle, Theme.Orange);
            var poor = Places(zones, "Avoid", Icons.Close, Theme.Red, last: true);
            var near = Label("CloseCall", Copy("NearCopy", content, 12), "", TextStyle.Subhead, Theme.Label);
            var actions = Node("Actions", content);
            Column(actions, Pad(0, 0, 14, 0), 8f);
            var fix = TextButton("FixButton", actions, "Fix with Lumen", ButtonStyle.Primary, Icons.AutoAwesome);
            var direction = TextButton("DirectionButton", actions, "Check direction", ButtonStyle.Secondary);
            var bedroom = TextButton("BedroomButton", actions, "Make this the main bedroom", ButtonStyle.Secondary);

            SerializedWiring.Set(panel, "markText", mark);
            SerializedWiring.Set(panel, "verdictText", verdict);
            SerializedWiring.Set(panel, "reasonText", reason);
            SerializedWiring.Set(panel, "goodText", good);
            SerializedWiring.Set(panel, "fairText", fair);
            SerializedWiring.Set(panel, "poorText", poor);
            SerializedWiring.Set(panel, "closeCallText", near);
            SerializedWiring.Set(panel, "fixButton", fix);
            SerializedWiring.Set(panel, "directionButton", direction);
            SerializedWiring.Set(panel, "bedroomButton", bedroom);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        /// <summary>A line that lists the directions with one verdict. Returns the text for them.</summary>
        static TMP_Text Places(Transform parent, string title, string glyph, Color colour, bool last = false)
        {
            var rect = Node(title, parent);
            Row(rect, Pad(0, 0, 8, 8), 12f);
            var (badge, icon) = HeaderBuilder.Badge(rect, 34f, 19f);
            (badge.color, icon.text, icon.color) = (colour.WithAlpha(0.16f), glyph, Color.Lerp(colour, Color.black, 0.15f));
            var name = Label("Name", rect, title, TextStyle.Body, Theme.Label, wrap: false);
            name.fontSize = 16f;
            Size(name, width: 56f);
            var places = Label("Places", rect, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right);
            places.fontSize = 14.5f;
            Size(places, width: 0f, flexibleWidth: 1f);
            if (!last)
                BottomSeparator(rect, 46f);
            return places;
        }

        /// <summary>A bar at the foot of the picture with a bearing on it, and a button for what to do about that.</summary>
        static (RectTransform bar, TMP_Text bearing, Button button) BearingBar(string name, Transform area, string action, string words, float width)
        {
            var bar = FootBar(name, area, Pad(24, FootInset, 0, 0), 18f);
            var bearing = Label("Bearing", bar, "", TextStyle.Headline, Theme.Label, wrap: false);
            bearing.fontWeight = FontWeight.Regular;
            Size(bearing, width: 140f);
            return (bar, bearing, FootButton(action, bar, words, width));
        }

        /// <summary>The handle on the ring of the compass and the name of the main door. Where they go is up to the camera.</summary>
        static (RectTransform handle, RectTransform door) Marks(Transform area)
        {
            var handle = Place(Node("RingHandle", area), Middle, Middle, Middle, Vector2.zero, Vector2.one * FloatingControl);
            OwnCanvas(handle);
            Turning(Glass(handle, GlassLook.Control, Corner.Round));
            var arrows = Icon("Icon", handle, Icons.UnfoldMore, 26f, Theme.Accent);
            Stretch(arrows.rectTransform);
            arrows.rectTransform.localEulerAngles = Vector3.forward * 90f;
            var hint = Tag("Hint", handle, "Turn the ring to fine-tune", new Vector2(0f, FloatingControl / 2f + 8f), 0f);

            var door = Place(Node("DoorTag", area), Middle, Middle, Middle, Vector2.zero, Vector2.zero);
            OwnCanvas(door);
            Tag("Name", door, "Main door", new Vector2(0f, -14f), 1f);
            foreach (var mark in new[] { handle, door })
                mark.gameObject.SetActive(false);
            return (handle, door);
        }

        static RectTransform Tag(string name, Transform parent, string words, Vector2 offset, float pivot)
        {
            var tag = Place(Node(name, parent), Middle, Middle, new Vector2(0.5f, pivot), offset, new Vector2(0f, 30f));
            Turning(Glass(tag, GlassLook.Tag, Corner.Round));
            Row(tag, Pad(13, 13, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(tag, horizontal: true, vertical: false);
            var label = Label("Text", tag, words, TextStyle.Footnote, Theme.Label, wrap: false);
            label.fontWeight = FontWeight.Medium;
            return tag;
        }

        /// <summary>Which way the home is taken to lie, at the foot of the picture.</summary>
        public static DoorPill Pill(Transform area)
        {
            var (bar, text, change) = BearingBar("DoorPill", area, "ChangeButton", "Change", 100f);
            InkFollows(bar.GetComponent<GlassPanel>());
            var pill = bar.gameObject.AddComponent<DoorPill>();
            SerializedWiring.Set(pill, "directionText", text);
            SerializedWiring.Set(pill, "changeButton", change);
            bar.gameObject.SetActive(false);
            return pill;
        }

        /// <summary>What the compass is turned to, at the foot of the picture, with the button that settles it.</summary>
        public static GameObject DirectionBar(Transform area)
        {
            var pad = Stretch(Node("TurnPad", area), 0f, 0f, 0f, NavHeight);
            HitArea(pad);
            pad.gameObject.AddComponent<TurnPad>();
            var (bar, _, _) = BearingBar("DirectionBar", area, "SetButton", "Set direction", 128f);
            InkFollows(bar.GetComponent<GlassPanel>());
            return bar.gameObject;
        }

        /// <summary>The question of which way the home lies, which goes with the bar at the foot of the picture.</summary>
        public static DirectionView Question(PanelFrames frames, PlanDetailScreen screen, GameObject bar)
        {
            var (panel, content, _) = frames.Tab<DirectionPanel>("Direction");
            var copy = Copy("Copy", content, 18, 16);
            var title = Serif("Title", copy, 27f, Theme.Brand, TextAlignmentOptions.Left);
            Spacer(copy, 8f);
            var reason = Label("Reason", copy, "", TextStyle.Subhead, Theme.SecondaryLabel);
            var ways = Ways(content);
            Spacer(content, 14f);
            var choices = ListCard("Choices", content);
            var (door, doorName) = Choice(choices, "DoorButton", Icons.DoorFront, Theme.Fill, "Main door");
            var (compass, _) = Choice(choices, "CompassButton", Icons.Explore, TilePaint.Vastu, "Use this device’s compass");
            var (cancel, _) = Choice(choices, "CancelButton", Icons.Close, Theme.Fill, "Leave it as it was");
            Label("Once", Copy("OnceCopy", content, 12), "You only do this once. Sunlight and Vastu both use it.", TextStyle.Footnote, Theme.SecondaryLabel);

            SerializedWiring.Set(panel, "titleText", title);
            SerializedWiring.Set(panel, "reasonText", reason);
            SerializedWiring.Set(panel, "ways", ways);
            SerializedWiring.Set(panel, "doorButton", door);
            SerializedWiring.Set(panel, "doorText", doorName);
            SerializedWiring.Set(panel, "compassButton", compass);
            SerializedWiring.Set(panel, "cancelButton", cancel);

            var view = screen.gameObject.AddComponent<DirectionView>();
            SerializedWiring.Set(view, "panel", panel);
            SerializedWiring.Set(view, "pad", bar.transform.parent.GetComponentInChildren<TurnPad>(true));
            SerializedWiring.Set(view, "bar", bar);
            var (handle, doorTag) = Marks(bar.transform.parent);
            SerializedWiring.Set(view, "handle", handle);
            SerializedWiring.Set(view, "doorTag", doorTag);
            SerializedWiring.Set(view, "bearingText", bar.transform.Find("Bearing").GetComponent<TMP_Text>());
            SerializedWiring.Set(view, "setButton", bar.transform.Find("SetButton").GetComponent<Button>());
            return view;
        }

        /// <summary>The eight directions, laid out as on a compass around the home. They are returned clockwise from north.</summary>
        static Button[] Ways(Transform parent)
        {
            const float gap = 8f;
            var grid = Node("Ways", parent);
            Column(grid, Pad(0), gap);
            var ways = new Button[Bearing.Sectors];
            foreach (var sectors in new[] { new[] { 7, 0, 1 }, new[] { 6, -1, 2 }, new[] { 5, 4, 3 } })
            {
                var row = Node("Row", grid);
                Row(row, Pad(0), gap, TextAnchor.MiddleCenter);
                foreach (var sector in sectors)
                {
                    var cell = Node(sector < 0 ? "Home" : Bearing.Letter(sector), row);
                    Size(cell, width: 0f, height: FloatingControl, flexibleWidth: 1f);
                    if (sector < 0)
                    {
                        Stretch(Icon("Icon", cell, Icons.Home, 24f, Theme.SecondaryLabel).rectTransform);
                        continue;
                    }
                    ways[sector] = Pressable(cell, Fill(cell, Theme.Card, Corner.Round), 0.85f);
                    cell.gameObject.AddComponent<PressFeedback>();
                    var name = Label("Name", cell, Bearing.Name(sector * Bearing.Sector), TextStyle.Subhead, Theme.Label, TextAlignmentOptions.Center, wrap: false);
                    (name.fontSize, name.fontWeight) = (14f, FontWeight.Medium);
                    Stretch(name.rectTransform, 2f, 0f, 2f, 0f);
                }
            }
            return ways;
        }

        /// <summary>A line to tap, with room for the present choice at its end.</summary>
        static (Button button, TMP_Text value) Choice(Transform parent, string name, string glyph, Color colour, string words)
        {
            var (rect, button, badge, icon, label, _) = ListItem(name, parent);
            (badge.color, icon.text, label.text) = (colour, glyph, words);
            var value = Ending("Value", rect);
            value.color = Theme.Accent;
            return (button, value);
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
            var set = TextButton("SetButton", actions, "Set direction", ButtonStyle.Primary);
            var byHand = Link("ByHandButton", actions, "Not at home? Turn it by hand", height: 44f);
            byHand.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var byHandText = byHand.GetComponentInChildren<TMP_Text>();
            byHandText.color = Color.Lerp(Theme.Accent, Color.white, 0.6f);
            byHandText.fontSize = 15f;

            var corner = Vector2.up;
            var close = IconButton("CloseButton", safe, Icons.Close, FloatingControl, 24f, Color.white, Color.white.WithAlpha(0.14f));
            Place((RectTransform)close.transform, corner, corner, corner, new Vector2(16f, -8f), Vector2.one * FloatingControl);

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
            SerializedWiring.Set(screen, "bearingText", bearing);
            SerializedWiring.Set(screen, "signalText", signal);
            SerializedWiring.Set(screen, "doorButton", door);
            SerializedWiring.Set(screen, "doorText", door.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(screen, "setButton", set);
            SerializedWiring.Set(screen, "byHandButton", byHand);
            return screen;
        }

        /// <summary>Names the door that is taken for the main one, for homes with several.</summary>
        static Button DoorButton(Transform parent)
        {
            var line = Node("Door", parent);
            Row(line, Pad(0), 0f, TextAnchor.MiddleCenter);
            var rect = Node("DoorButton", line);
            Size(rect, height: SmallButton);
            var button = Pressable(rect, Fill(rect, Color.white.WithAlpha(0.14f), Corner.Round), 0.7f);
            Row(rect, Pad(14, 8, 0, 0), 4f, TextAnchor.MiddleCenter);
            var label = Label("Label", rect, "", TextStyle.Subhead, Color.white, wrap: false);
            label.fontWeight = FontWeight.Medium;
            label.transform.SetAsFirstSibling();
            Icon("Chevron", rect, Icons.ExpandMore, 20f, Color.white.WithAlpha(0.7f));
            return button;
        }
    }
}
