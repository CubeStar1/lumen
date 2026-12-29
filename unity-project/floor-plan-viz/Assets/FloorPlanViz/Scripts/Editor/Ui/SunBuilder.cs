using System.Linq;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.DetailBuilder;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the parts of sunlight on a plan's page: the clock under the model and the panels beside it.</summary>
    static class SunBuilder
    {
        const float KnobSize = 40f;
        const float TrackHeight = 22f;
        const float BarWidth = 116f;
        const float PictureHeight = 116f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static SunClock Clock(Transform parent)
        {
            var card = FootBar("SunClock", parent, Pad(12, FootInset, 0, 0), 12f);
            Object.DestroyImmediate(card.GetComponent<ContentSizeFitter>());
            var start = Node("Start", card);
            Row(start, Pad(0), 4f);
            var play = IconButton("PlayButton", start, Icons.PlayArrow, 36f, 30f, Theme.Brand, Color.clear);
            var time = Label("Time", start, "", TextStyle.Title3, Theme.Label, wrap: false);
            time.fontSize = 19f;
            Size(time, width: 76f);

            var line = Node("Line", card);
            Size(line, width: 0f, height: KnobSize, flexibleWidth: 1f);
            var sky = Place(Node("Sky", line), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Middle, Vector2.zero, new Vector2(0f, TrackHeight)).gameObject.AddComponent<DaySky>();
            sky.raycastTarget = false;
            var track = Stretch(Node("Track", line), KnobSize / 2f, 0f, KnobSize / 2f, 0f);
            HitArea(track).raycastPadding = new Vector4(-KnobSize / 2f, -6f, -KnobSize / 2f, -6f);
            var slider = track.gameObject.AddComponent<DayTrack>();
            var knob = Place(Node("Knob", track), Middle, Middle, Middle, Vector2.zero, Vector2.one * KnobSize);
            var lens = Glass(knob, GlassLook.Lens, Corner.Round);
            Stretch(Icon("Icon", knob, Icons.Sun, 24f, SunStyle.Bright).rectTransform);

            var day = Node("DayButton", card);
            Size(day, height: FloatingControl);
            var face = Glass(day, GlassLook.Thumb, Corner.Round);
            var dayButton = Pressable(day, face, 0.9f);
            day.gameObject.AddComponent<PressFeedback>();
            Row(day, Pad(14, 14, 0, 0), 5f, TextAnchor.MiddleCenter);
            var calendar = Icon("Icon", day, Icons.Calendar, 19f, Theme.Brand);
            var dayText = Label("Label", day, "", TextStyle.Subhead, Theme.Brand, wrap: false);
            dayText.fontWeight = FontWeight.SemiBold;
            var arrows = Icon("Arrows", day, Icons.UnfoldMore, 17f, Theme.Brand);

            InkFollows(face);
            InkFollows(card.GetComponent<GlassPanel>());

            SerializedWiring.Set(slider, "sky", sky);
            var clock = card.gameObject.AddComponent<SunClock>();
            SerializedWiring.Set(clock, "playButton", play);
            SerializedWiring.Set(clock, "playIcon", play.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(clock, "timeText", time);
            SerializedWiring.Set(clock, "dayButton", dayButton);
            SerializedWiring.Set(clock, "dayText", dayText);
            SerializedWiring.Set(clock, "dayIcons", new[] { calendar.gameObject, arrows.gameObject });
            SerializedWiring.Set(clock, "track", slider);
            SerializedWiring.Set(clock, "knob", knob);
            SerializedWiring.Set(clock, "lens", lens);
            card.gameObject.SetActive(false);
            return clock;
        }

        public static SunPanel Panel(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<SunPanel>("Sunlight");
            var groups = Node("Groups", content);
            Column(groups, Pad(0), 0f);
            var group = Group(groups);
            Label("Note", Copy("NoteCopy", content, 14, 12), "Direct sun only. Nearby buildings, trees and balconies overhead are not counted.", TextStyle.Footnote, Theme.SecondaryLabel);
            var direction = TextButton("DirectionButton", content, "Change direction", ButtonStyle.Secondary, Icons.Explore);

            SerializedWiring.Set(panel, "groupTemplate", group);
            SerializedWiring.Set(panel, "directionButton", direction);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static SunGroup Group(Transform parent)
        {
            var list = Node("Group", parent);
            Column(list, Pad(0), 0f);
            var heading = Heading(list, "When").transform.parent;
            var hours = Node("Hours", heading);
            Size(hours, width: BarWidth, height: 17f);
            var sunrise = Hour("Sunrise", hours, TextAlignmentOptions.Left);
            Hour("Noon", hours, TextAlignmentOptions.Center).text = "noon";
            var sunset = Hour("Sunset", hours, TextAlignmentOptions.Right);
            var group = list.gameObject.AddComponent<SunGroup>();
            SerializedWiring.Set(group, "titleText", heading.Find("Title").GetComponent<TMP_Text>());
            SerializedWiring.Set(group, "hours", hours.gameObject);
            SerializedWiring.Set(group, "sunriseText", sunrise);
            SerializedWiring.Set(group, "sunsetText", sunset);
            SerializedWiring.Set(group, "rowTemplate", Room(ListCard("List", list)));
            return group;
        }

        static TMP_Text Hour(string name, Transform parent, TextAlignmentOptions alignment)
        {
            var hour = Label(name, parent, "", TextStyle.Caption, Theme.SecondaryLabel, alignment, wrap: false);
            hour.fontWeight = FontWeight.Regular;
            Stretch(hour.rectTransform);
            return hour;
        }

        static SunRow Room(Transform parent)
        {
            var (rect, button, badge, icon, name, detail, separator) = TallItem("SunRow", parent);
            var bar = Bar(rect);
            Size(bar, width: BarWidth, height: 14f);

            var row = rect.gameObject.AddComponent<SunRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "badge", badge);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "bar", bar);
            SerializedWiring.Set(row, "separator", separator);
            return row;
        }

        static SpanBar Bar(Transform parent)
        {
            var rect = Node("Bar", parent);
            Size(rect, height: 14f);
            var bar = rect.gameObject.AddComponent<SpanBar>();
            bar.raycastTarget = false;
            return bar;
        }

        public static SunRoomPanel RoomDetail(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<SunRoomPanel>("SunRoom");
            var (when, headline) = Summary(content);
            var story = Copy("Story", content, 12, 14);
            var bar = Bar(story);
            Spacer(story, 12f);
            var reason = Label("Reason", story, "", TextStyle.Subhead, Theme.SecondaryLabel);
            var seasons = Node("Seasons", content);
            Row(seasons, Pad(0), 10f, TextAnchor.UpperLeft, expand: true);
            var december = Season(seasons, "December");
            var june = Season(seasons, "June");

            Spacer(content, 14f);
            var yearCard = Card("YearCard", content);
            Column(yearCard, Pad(CardInset, CardInset, 13, 12), 0f);
            Label("YearTitle", yearCard, "Direct sun through the year", TextStyle.Headline, Theme.Label, wrap: false);
            var hours = Label("Hours", yearCard, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            Spacer(yearCard, 10f);
            var bars = Node("Year", yearCard);
            Size(bars, height: 84f);
            var year = bars.gameObject.AddComponent<YearBars>();
            var letters = Node("Months", yearCard);
            Row(letters, Pad(0, 0, 4, 0), 0f, TextAnchor.MiddleCenter, expand: true);
            foreach (var month in Enumerable.Range(1, SunClock.MonthCount))
            {
                var letter = Label("Month", letters, SunClock.MonthName(month)[..1], TextStyle.Caption, Theme.SecondaryLabel, TextAlignmentOptions.Center, wrap: false);
                Size(letter, width: 0f, flexibleWidth: 1f);
            }

            SerializedWiring.Set(panel, "whenText", when);
            SerializedWiring.Set(panel, "bar", bar);
            SerializedWiring.Set(panel, "headlineText", headline);
            SerializedWiring.Set(panel, "reasonText", reason);
            SerializedWiring.Set(panel, "december", december);
            SerializedWiring.Set(panel, "june", june);
            SerializedWiring.Set(panel, "hoursText", hours);
            SerializedWiring.Set(panel, "year", year);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        static SeasonCard Season(Transform parent, string month)
        {
            var card = Card(month, parent, clip: true);
            Size(card, width: 0f, flexibleWidth: 1f);
            var button = Pressable(card, card.GetComponent<Image>(), 0.94f);
            Column(card, Pad(0), 0f);
            var frame = Node("Frame", card);
            Size(frame, height: PictureHeight);
            var picture = Stretch(Node("Picture", frame)).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = SeasonCard.Aspect;
            var copy = Node("Copy", card);
            Column(copy, Pad(12, 8, 8, 10), 0f);
            var name = Label("Month", copy, month, TextStyle.Subhead, Theme.Label, wrap: false);
            name.fontWeight = FontWeight.SemiBold;
            var hours = Label("Hours", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var season = card.gameObject.AddComponent<SeasonCard>();
            SerializedWiring.Set(season, "button", button);
            SerializedWiring.Set(season, "picture", picture);
            SerializedWiring.Set(season, "hoursText", hours);
            return season;
        }

        public static ChoicePanel Choices(PanelFrames frames)
        {
            var (panel, header, content, scroll) = frames.Cover<ChoicePanel>("Choices");
            var (hint, _, back) = HeaderBuilder.Cover(header, "", hasBack: true);

            var rect = Node("ChoiceRow", ListCard("List", content));
            Size(rect, height: 50f);
            var button = RowButton(rect);
            Row(rect, Pad(0), 10f);
            var label = Label("Label", rect, "", TextStyle.Body, Theme.Label, wrap: false);
            Size(label, width: 0f, flexibleWidth: 1f);
            var check = Icon("Check", rect, Icons.CheckCircle, 22f, Theme.Accent);
            var row = rect.gameObject.AddComponent<ChoiceRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "labelText", label);
            SerializedWiring.Set(row, "check", check.gameObject);
            SerializedWiring.Set(row, "separator", BottomSeparator(rect, 0f));

            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "titleText", back.transform.parent.Find("Title").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "hintText", hint);
            SerializedWiring.Set(panel, "rowTemplate", row);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }
    }
}
