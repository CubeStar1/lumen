using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.DetailBuilder;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the parts of photos on a plan's page: the panels, the frame a photo is shown in, and the lists of them.</summary>
    static class PhotoBuilder
    {
        const float LargeThumb = 176f;
        const float ThumbWidth = 140f;
        const float ThumbCaption = 28f;
        const float ThumbAspect = 1.7f;
        const float RingGap = 2.5f;
        const float StyleDisc = 46f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static PhotoPanel Panel(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<PhotoPanel>("PhotoSetup");
            var actions = Node("Actions", content);
            Row(actions, Pad(0, 0, 14, 8), 0f, TextAnchor.UpperCenter, expand: true);
            foreach (var action in new[] { "Compare", "Save", "Share", "Enlarge", "Delete" })
                SerializedWiring.Set(panel, $"{action.ToLowerInvariant()}Button", ToolbarItem(actions, action, onGlass: false));
            var outdated = Note(content, "Outdated", Icons.History, "The plan has changed since this was made.");

            var title = Heading(content, "Style").transform.parent.Find("Title").GetComponent<TMP_Text>();
            var styles = Node("Styles", content);
            Row(styles, Pad(0), 0f, TextAnchor.UpperCenter, expand: true);
            var tiles = PhotoLook.Styles.Select(style => Tile(styles, style)).ToArray();
            Spacer(content, 14f);
            var settings = ListCard("Settings", content);
            var light = Setting(settings, "Light");
            var quality = Setting(settings, "Quality", last: true);

            Heading(content, "Your own touch");
            var wishes = TextField("Wishes", content, "Green velvet sofa, marble floor, darker walls…", multiline: true, height: 72f);
            foreach (var words in new[] { wishes.textComponent, (TMP_Text)wishes.placeholder })
                words.fontSize = 15f;
            wishes.pointSize = 15f;
            Stretch(wishes.textViewport, CardInset, 10f, CardInset, 10f);
            wishes.lineType = TMP_InputField.LineType.MultiLineSubmit;
            var ideas = Node("Ideas", content);
            Row(ideas, Pad(0, 0, 10, 0), 7f).childForceExpandWidth = false;
            var ideaButtons = PhotoLook.Ideas.Select(idea => Idea(ideas, idea)).ToArray();
            var made = Label("Made", Copy("MadeCopy", content, 12), "Made by AI from your 3D model. Small details can differ from the plan.", TextStyle.Footnote, Theme.SecondaryLabel);
            var strip = Strip(content, "All renders");

            SerializedWiring.Set(panel, "actions", actions.gameObject);
            SerializedWiring.Set(panel, "outdated", outdated);
            SerializedWiring.Set(panel, "madeNote", made.transform.parent.gameObject);
            SerializedWiring.Set(panel, "styleTitle", title);
            SerializedWiring.Set(panel, "tiles", tiles);
            SerializedWiring.Set(panel, "lightPicker", light);
            SerializedWiring.Set(panel, "qualityPicker", quality);
            SerializedWiring.Set(panel, "wishesField", wishes);
            SerializedWiring.Set(panel, "ideas", ideas.gameObject);
            SerializedWiring.Set(panel, "ideaButtons", ideaButtons);
            SerializedWiring.Set(panel, "strip", strip);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        /// <summary>Something to add to the wishes with a tap.</summary>
        static Button Idea(Transform parent, string words)
        {
            var rect = Node("Idea", parent);
            Size(rect, height: SmallButton);
            var button = Pressable(rect, Fill(rect, Theme.Shade, Corner.Round), 0.85f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(13, 13, 0, 0), 0f, TextAnchor.MiddleCenter);
            Label("Label", rect, words, TextStyle.Subhead, Theme.Label, wrap: false).fontSize = 14f;
            return button;
        }

        /// <summary>A line with a name and a small switch between two choices.</summary>
        static SegmentedControl Setting(Transform parent, string name, bool last = false)
        {
            var row = Node(name, parent);
            Size(row, height: RowHeight);
            Row(row, Pad(0), 10f);
            SettingName(row, name);
            var picker = Segmented("Picker", row, Track.Panel);
            Size(picker, width: 176f, height: SmallButton, flexibleWidth: 0f);
            if (!last)
                BottomSeparator(row, 0f);
            return picker;
        }

        static TMP_Text SettingName(Transform row, string name)
        {
            var label = Label("Name", row, name, TextStyle.Body, Theme.Label, wrap: false);
            label.fontSize = 16f;
            Size(label, width: 0f, flexibleWidth: 1f);
            return label;
        }

        /// <summary>The live view, the photos made so far and the button that has another made, at the foot of the picture.</summary>
        /// <param name="modes">The switch at the top of the picture for where the live view is seen from.</param>
        public static Shutter Shutter(Transform area, SegmentedControl modes)
        {
            var bar = FootBar("Shutter", area, Pad(FootInset, FootInset, 0, 0), 16f);
            var reel = Reel(bar);
            var render = FootButton("RenderButton", bar, "Render", 168f, Icons.Camera);
            var (progress, mark, status) = Progress(bar);
            InkFollows(bar.GetComponent<GlassPanel>());
            var shutter = bar.gameObject.AddComponent<Shutter>();
            SerializedWiring.Set(shutter, "modePicker", modes);
            SerializedWiring.Set(shutter, "reel", reel);
            SerializedWiring.Set(shutter, "renderButton", render);
            SerializedWiring.Set(shutter, "renderText", render.GetComponentsInChildren<TMP_Text>()[^1]);
            SerializedWiring.Set(shutter, "progress", progress);
            SerializedWiring.Set(shutter, "progressBar", mark);
            SerializedWiring.Set(shutter, "progressText", status);
            bar.gameObject.SetActive(false);
            return shutter;
        }

        static PhotoReel Reel(RectTransform bar)
        {
            var rect = Node("Reel", bar);
            Row(rect, Pad(0), 8f);
            var (live, liveButton, liveRing) = Disc("LiveButton", rect);
            Fill(live, Theme.Shade, Corner.Round);
            Stretch(Icon("Icon", live, Icons.ViewInAr, 23f, Theme.Brand).rectTransform);

            var (face, button, ring) = Disc("PhotoDisc", rect);
            Fill(Stretch(Node("Blank", face)), Theme.Shade, Corner.Round);
            var picture = Picture("Picture", face, PictureFit.Fill, FloatingControl / 2f);
            var disc = face.parent.gameObject.AddComponent<PhotoDisc>();
            SerializedWiring.Set(disc, "button", button);
            SerializedWiring.Set(disc, "picture", picture);
            SerializedWiring.Set(disc, "ring", ring);

            var reel = rect.gameObject.AddComponent<PhotoReel>();
            SerializedWiring.Set(reel, "sheet", bar.GetComponent<GlassPanel>());
            SerializedWiring.Set(reel, "liveButton", liveButton);
            SerializedWiring.Set(reel, "liveRing", liveRing);
            SerializedWiring.Set(reel, "template", disc);
            return reel;
        }

        /// <summary>Something round to tap, with a ring around it for when it is the chosen one.</summary>
        static (RectTransform face, Button button, Hoop ring) Disc(string name, Transform parent)
        {
            var rect = Node(name, parent);
            Size(rect, width: FloatingControl, height: FloatingControl);
            var button = Pressable(rect, HitArea(rect), 1f);
            rect.gameObject.AddComponent<PressFeedback>();
            var face = Stretch(Node("Face", rect));
            var ring = Stretch(Node("Ring", rect), -RingGap, -RingGap, -RingGap, -RingGap).gameObject.AddComponent<Hoop>();
            ring.raycastTarget = false;
            return (face, button, ring);
        }

        /// <summary>What lies over the picture while a photo fills it: the line to compare it by, which can be pulled from anywhere.</summary>
        public static PhotoFrame Frame(Transform area)
        {
            var frame = Page<PhotoFrame>("PhotoFrame", area);
            // Under the page's own controls.
            frame.transform.SetAsFirstSibling();
            HitArea(Stretch(Node("Touch", frame.transform)));
            var spinner = ActivityIndicator("Spinner", frame.transform, 28f, Theme.SecondaryLabel);
            Place(spinner.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.one * 28f);

            var comparison = Stretch(Node("Comparison", frame.transform));
            var line = Place(Node("Line", comparison), Vector2.zero, Vector2.up, Middle, Vector2.zero, new Vector2(2f, 0f));
            Fill(line, Color.white);
            var knob = Place(Node("Knob", line), Middle, Middle, Middle, Vector2.zero, Vector2.one * FloatingControl);
            Turning(Glass(knob, GlassLook.Control, Corner.Round));
            var arrows = Icon("Icon", knob, Icons.UnfoldMore, 26f, Theme.Brand);
            Stretch(arrows.rectTransform);
            arrows.rectTransform.localEulerAngles = Vector3.forward * 90f;
            Side("Model", line, "3D model", 1f, -12f);
            Side("Render", line, "Render", 0f, 12f);
            comparison.gameObject.SetActive(false);

            SerializedWiring.Set(frame, "spinner", spinner.gameObject);
            SerializedWiring.Set(frame, "comparison", comparison.gameObject);
            SerializedWiring.Set(frame, "line", line);
            frame.gameObject.SetActive(false);
            return frame;
        }

        /// <summary>Names what is on one side of the line.</summary>
        static void Side(string name, Transform line, string words, float pivot, float offset)
        {
            var top = new Vector2(0.5f, 1f);
            var tag = Place(Node(name, line), top, top, new Vector2(pivot, 1f), new Vector2(offset, -NavHeight - 10f), new Vector2(0f, 30f));
            Glass(tag, GlassLook.Smoke, Corner.Round);
            Row(tag, Pad(13, 13, 0, 0), 0f, TextAnchor.MiddleCenter);
            FitContent(tag, horizontal: true, vertical: false);
            Label("Text", tag, words, TextStyle.Footnote, Theme.OnGlass, wrap: false).fontWeight = FontWeight.Medium;
        }

        /// <param name="limit">The most photos to show. A single one is shown large.</param>
        /// <param name="link">What the link beside the title says, or null to offer the photos there was no room for.</param>
        public static PhotoStrip Strip(Transform parent, string title, int limit = int.MaxValue, string link = null)
        {
            var section = Node("Photos", parent);
            Column(section, Pad(0), 0f);
            var heading = Heading(section, title).transform.parent;
            var more = Link("LinkButton", heading, "", height: 20f);
            more.GetComponentInChildren<TMP_Text>().fontSize = 14f;
            var isSingle = limit == 1;
            var grid = Node("Grid", section);
            if (isSingle)
                Column(grid, Pad(0), 0f);
            else
            {
                var cards = grid.gameObject.AddComponent<CardGrid>();
                SerializedWiring.Set(cards, "minCardWidth", ThumbWidth);
                SerializedWiring.Set(cards, "aspect", ThumbAspect);
                SerializedWiring.Set(cards, "captionHeight", ThumbCaption);
                SerializedWiring.Set(cards, "compactCaptionHeight", ThumbCaption);
            }

            var rect = Node("PhotoThumb", grid);
            var caption = isSingle ? 0f : ThumbCaption;
            if (isSingle)
                Size(rect, height: LargeThumb);
            var button = Pressable(rect, HitArea(rect), 1f);
            rect.gameObject.AddComponent<PressFeedback>();
            var face = Stretch(Node("Face", rect), bottom: caption);
            Fill(face, Theme.Shade, Corner.Card);
            var picture = Picture("Picture", face, PictureFit.Fill, Corner.Card);
            var name = Label("Name", rect, "", TextStyle.Footnote, Theme.Label, wrap: false);
            Place(name.rectTransform, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(CardInset, 4f), new Vector2(-CardInset - 4f, 18f));
            name.gameObject.SetActive(!isSingle);

            var badge = Place(Node("Outdated", face), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(8f, 8f), Vector2.zero);
            Glass(badge, GlassLook.Smoke, Corner.Round);
            Row(badge, Pad(9, 9, 3, 3), 0f, TextAnchor.MiddleCenter);
            FitContent(badge, horizontal: true, vertical: true);
            Label("Text", badge, "Before last edit", TextStyle.Caption, Theme.OnGlass, wrap: false);

            var thumb = rect.gameObject.AddComponent<PhotoThumb>();
            SerializedWiring.Set(thumb, "button", button);
            SerializedWiring.Set(thumb, "picture", picture);
            SerializedWiring.Set(thumb, "nameText", name);
            SerializedWiring.Set(thumb, "outdated", badge.gameObject);

            var strip = section.gameObject.AddComponent<PhotoStrip>();
            SerializedWiring.Set(strip, "template", thumb);
            SerializedWiring.Set(strip, "grid", grid.gameObject);
            SerializedWiring.Set(strip, "linkButton", more);
            SerializedWiring.Set(strip, "linkText", more.GetComponentInChildren<TMP_Text>());
            SerializedWiring.Set(strip, "link", link ?? "");
            SerializedWiring.Set(strip, "limit", limit);
            section.gameObject.SetActive(false);
            return strip;
        }

        static (GameObject progress, RectTransform bar, TMP_Text status) Progress(Transform parent)
        {
            var progress = Node("Progress", parent);
            Size(progress, width: 116f, height: 42f);
            Column(progress, Pad(4, 10, 0, 0), 6f, TextAnchor.MiddleLeft);
            var status = Label("Status", progress, "", TextStyle.Footnote, Theme.Label, wrap: false);
            var track = Node("Track", progress);
            Size(track, height: 5f);
            Fill(track, Theme.Shade, 2.5f);
            var bar = Stretch(Node("Bar", track));
            Fill(bar, Theme.Accent, 2.5f);
            progress.gameObject.SetActive(false);
            return (progress.gameObject, bar, status);
        }

        /// <summary>A disc in two of a style's colours over its name.</summary>
        static StyleTile Tile(Transform parent, PhotoStyle style)
        {
            var rect = Node(style.ToString(), parent);
            Size(rect, width: 0f, height: StyleDisc + 28f, flexibleWidth: 1f);
            var button = Pressable(rect, HitArea(rect), 1f);
            rect.gameObject.AddComponent<PressFeedback>();

            var top = new Vector2(0.5f, 1f);
            var colours = PhotoLook.Swatches(style);
            var disc = Place(Node("Swatch", rect), top, top, top, new Vector2(0f, -RingGap - 1.5f), Vector2.one * StyleDisc).gameObject.AddComponent<Swatch>();
            disc.raycastTarget = false;
            SerializedWiring.Set(disc, "left", colours[0]);
            SerializedWiring.Set(disc, "right", colours[style == PhotoStyle.Modern ? 2 : 1]);
            var ring = Place(Node("Ring", rect), top, top, top, Vector2.zero, Vector2.one * (StyleDisc + 2f * RingGap + 3f)).gameObject.AddComponent<Hoop>();
            (ring.raycastTarget, ring.color) = (false, Theme.Brand);
            var name = Label("Name", rect, PhotoLook.Name(style), TextStyle.Caption, Theme.Label, TextAlignmentOptions.Center, wrap: false);
            Place(name.rectTransform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(6f, 16f));

            var tile = rect.gameObject.AddComponent<StyleTile>();
            SerializedWiring.Set(tile, "style", (int)style);
            SerializedWiring.Set(tile, "button", button);
            SerializedWiring.Set(tile, "ring", ring);
            SerializedWiring.Set(tile, "nameText", name);
            return tile;
        }

        static GameObject Note(Transform parent, string name, string glyph, string text)
        {
            var card = Card(name, parent);
            Row(card, Pad(14, 14, 12, 12), 10f, TextAnchor.UpperLeft);
            Icon("Icon", card, glyph, 20f, Theme.SecondaryLabel);
            var label = Label("Text", card, text, TextStyle.Subhead, Theme.Label);
            Size(label, width: 0f, flexibleWidth: 1f);
            return card.gameObject;
        }
    }
}
