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
        const float KnobSize = 38f;
        const float TrackHeight = 28f;
        const float PictureHeight = 116f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static SunClock Clock(Transform parent)
        {
            var bottom = new Vector2(0.5f, 0f);
            var card = Place(Node("SunClock", parent), bottom, bottom, bottom, new Vector2(0f, 34f), new Vector2(400f, 132f));
            OwnCanvas(card);
            Fill(card, Theme.Surface, 26f).raycastTarget = true;
            DropShadow(card, 16f, 0.14f);
            Column(card, Pad(14, 14, 12, 12), 10f, TextAnchor.MiddleCenter);

            var top = Node("Top", card);
            Row(top, Pad(0), 8f);
            Size(top, height: 40f);
            var play = IconButton("PlayButton", top, Icons.PlayArrow, 40f, 26f, Color.white, Theme.Brand);
            var time = Label("Time", top, "", TextStyle.Title3, Theme.Label, wrap: false);
            time.fontSize = 21f;
            Size(time, width: 0f, flexibleWidth: 1f);
            var days = Segmented("Days", top, vertical: false, onGlass: false);
            Size(days, width: 146f, height: 34f, flexibleWidth: 0f);
            foreach (var label in days.GetComponentsInChildren<TMP_Text>(true))
            {
                label.fontSize = 13f;
                Stretch(label.rectTransform, 1f, 0f, 1f, 0f);
            }
            var months = IconButton("MonthsButton", top, Icons.Calendar, 34f, 19f, Theme.Accent, Theme.AccentTint);

            var line = Node("Line", card);
            Size(line, height: KnobSize);
            var sky = Place(Node("Sky", line), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Middle, Vector2.zero, new Vector2(0f, TrackHeight)).gameObject.AddComponent<DaySky>();
            sky.raycastTarget = false;
            var track = Stretch(Node("Track", line), KnobSize / 2f, 0f, KnobSize / 2f, 0f);
            HitArea(track).raycastPadding = new Vector4(-KnobSize / 2f, -6f, -KnobSize / 2f, -6f);
            var slider = track.gameObject.AddComponent<DayTrack>();
            var knob = Place(Node("Knob", track), Middle, Middle, Middle, Vector2.zero, Vector2.one * KnobSize);
            Fill(knob, Color.white, KnobSize / 2f);
            DropShadow(knob, 8f, 0.22f);
            Stretch(Icon("Icon", knob, Icons.Sun, 24f, SunStyle.Bright).rectTransform);

            var ends = Node("Ends", card);
            Row(ends, Pad(0), 0f);
            var sunrise = Label("Sunrise", ends, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            Size(sunrise, width: 0f, flexibleWidth: 1f);
            var sunset = Label("Sunset", ends, "", TextStyle.Footnote, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            Size(sunset, width: 0f, flexibleWidth: 1f);

            SerializedWiring.Set(slider, "sky", sky);
            var clock = card.gameObject.AddComponent<SunClock>();
            SerializedWiring.Set(clock, "playButton", play);
            SerializedWiring.Set(clock, "playIcon", play.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(clock, "timeText", time);
            SerializedWiring.Set(clock, "days", days);
            SerializedWiring.Set(clock, "monthsButton", months);
            SerializedWiring.Set(clock, "track", slider);
            SerializedWiring.Set(clock, "knob", knob);
            SerializedWiring.Set(clock, "ends", ends.gameObject);
            SerializedWiring.Set(clock, "sunriseText", sunrise);
            SerializedWiring.Set(clock, "sunsetText", sunset);
            card.gameObject.SetActive(false);
            return clock;
        }

        public static (SunPanel panel, RectTransform body, RectTransform backing) Panel(Transform parent, DetailLayout layout)
        {
            var panel = Page<SunPanel>("Sunlight", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var close = HeaderButton("CloseButton", header, Icons.Close, 22f, isLeft: true);
            var city = HeaderButton("CityButton", header, Icons.Place, 22f, isLeft: false);
            var place = HeaderTitle(header, "Sunlight");

            var summary = Card("Summary", content, 14f, SunStyle.Tint);
            Column(summary, Pad(14, 14, 11, 11), 0f);
            var words = Label("Text", summary, "", TextStyle.Subhead, Theme.Label);
            Spacer(content, 6f);

            var rows = Node("Rooms", content);
            Column(rows, Pad(0), 0f);
            var row = Room(rows);
            Spacer(content, 14f);
            Label("Note", content, "Direct sun only. Nearby buildings, trees and balconies overhead are not counted.", TextStyle.Footnote, Theme.SecondaryLabel);
            Spacer(content, 12f);
            var direction = TextButton("DirectionButton", content, "Change direction", ButtonStyle.Gray, Icons.Explore, 44f);

            SerializedWiring.Set(panel, "slidingPanel", content.parent as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -36f));
            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "cityButton", city);
            SerializedWiring.Set(panel, "placeText", place);
            SerializedWiring.Set(panel, "summaryText", words);
            SerializedWiring.Set(panel, "rowTemplate", row);
            SerializedWiring.Set(panel, "directionButton", direction);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static SunRow Room(Transform parent)
        {
            var rect = Node("SunRow", parent);
            Size(rect, height: 78f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
            Column(rect, Pad(0, 0, 10, 10), 6f, TextAnchor.MiddleLeft);
            var line = Node("Line", rect);
            Row(line, Pad(0), 12f);
            var (badge, icon) = RoomBadge(line, 36f, 20f, 10f);
            var copy = Node("Copy", line);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 0f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "", TextStyle.Body, Theme.Label, wrap: false);
            var detail = Label("Detail", copy, "", TextStyle.Footnote, Theme.SecondaryLabel, wrap: false);
            var now = Label("Now", line, "In the sun", TextStyle.Footnote, SunStyle.Ink, TextAlignmentOptions.Right, wrap: false);
            now.fontWeight = FontWeight.SemiBold;

            var row = rect.gameObject.AddComponent<SunRow>();
            SerializedWiring.Set(row, "button", button);
            SerializedWiring.Set(row, "iconBackground", badge);
            SerializedWiring.Set(row, "iconText", icon);
            SerializedWiring.Set(row, "nameText", name);
            SerializedWiring.Set(row, "detailText", detail);
            SerializedWiring.Set(row, "nowText", now.gameObject);
            SerializedWiring.Set(row, "bar", Bar(rect));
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

        public static (SunRoomPanel panel, RectTransform body, RectTransform backing) RoomDetail(Transform parent, DetailLayout layout)
        {
            var panel = Page<SunRoomPanel>("SunRoom", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var back = HeaderButton("BackButton", header, Icons.ChevronLeft, 26f, isLeft: true);
            HeaderTitle(header, "Sunlight").text = "All rooms";

            var title = Node("Title", content);
            Row(title, Pad(0, 0, 0, 12), 14f);
            var (badge, icon) = RoomBadge(title, 52f, 28f, 14f);
            badge.color = SunStyle.Tint;
            icon.color = SunStyle.Ink;
            var copy = Node("Copy", title);
            Size(copy, width: 0f, flexibleWidth: 1f);
            Column(copy, Pad(0), 1f, TextAnchor.MiddleLeft);
            var name = Label("Name", copy, "", TextStyle.Title1, Theme.Label, wrap: false);
            name.fontSize = 24f;
            var when = Label("When", copy, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            var bar = Bar(content);

            Spacer(content, 20f);
            var headline = Label("Headline", content, "", TextStyle.Headline, Theme.Label);
            Spacer(content, 4f);
            var reason = Label("Reason", content, "", TextStyle.Subhead, Theme.SecondaryLabel);
            Spacer(content, 14f);
            var seasons = Node("Seasons", content);
            Row(seasons, Pad(0), 10f, TextAnchor.UpperLeft, expand: true);
            var december = Season(seasons, "December");
            var june = Season(seasons, "June");

            Spacer(content, 22f);
            Label("YearTitle", content, "Direct sun through the year", TextStyle.Headline, Theme.Label, wrap: false);
            var hours = Label("Hours", content, "", TextStyle.Subhead, Theme.SecondaryLabel, wrap: false);
            Spacer(content, 10f);
            var bars = Node("Year", content);
            Size(bars, height: 84f);
            var year = bars.gameObject.AddComponent<YearBars>();
            var letters = Node("Months", content);
            Row(letters, Pad(0, 0, 4, 0), 0f, TextAnchor.MiddleCenter, expand: true);
            foreach (var month in Enumerable.Range(1, SunClock.MonthCount))
            {
                var letter = Label("Month", letters, SunClock.MonthName(month)[..1], TextStyle.Caption, Theme.SecondaryLabel, TextAlignmentOptions.Center, wrap: false);
                Size(letter, width: 0f, flexibleWidth: 1f);
            }

            SerializedWiring.Set(panel, "slidingPanel", content.parent as RectTransform);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(36f, 0f));
            SerializedWiring.Set(panel, "backButton", back);
            SerializedWiring.Set(panel, "iconText", icon);
            SerializedWiring.Set(panel, "nameText", name);
            SerializedWiring.Set(panel, "whenText", when);
            SerializedWiring.Set(panel, "bar", bar);
            SerializedWiring.Set(panel, "headlineText", headline);
            SerializedWiring.Set(panel, "reasonText", reason);
            SerializedWiring.Set(panel, "december", december);
            SerializedWiring.Set(panel, "june", june);
            SerializedWiring.Set(panel, "hoursText", hours);
            SerializedWiring.Set(panel, "year", year);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        static SeasonCard Season(Transform parent, string month)
        {
            var card = Card(month, parent, 14f, Theme.Background, clip: true);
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

        public static (ChoicePanel panel, RectTransform body, RectTransform backing) Choices(Transform parent, DetailLayout layout)
        {
            var panel = Page<ChoicePanel>("Choices", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            var header = Header(panel.transform, layout);
            var back = HeaderButton("BackButton", header, Icons.ChevronLeft, 26f, isLeft: true);
            var hint = HeaderTitle(header, "");

            var rect = Node("ChoiceRow", content);
            Size(rect, height: 50f);
            var button = Pressable(rect, Fill(rect, Theme.Surface), 0.94f);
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
            SerializedWiring.Set(panel, "titleText", hint.transform.parent.Find("Title").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "hintText", hint);
            SerializedWiring.Set(panel, "rowTemplate", row);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }
    }
}
