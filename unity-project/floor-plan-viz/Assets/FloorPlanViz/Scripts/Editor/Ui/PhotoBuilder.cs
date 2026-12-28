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

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static PhotoPanel Panel(PanelFrames frames)
        {
            var (panel, content, scroll) = frames.Tab<PhotoPanel>("PhotoSetup");
            Heading(content, "Style");
            var styleCard = Card("StyleCard", content);
            Column(styleCard, Pad(12), 0f);
            var styles = Node("Styles", styleCard).gameObject.AddComponent<FlowLayout>();
            SerializedWiring.Set(styles, "spacing", 8f);
            var tiles = PhotoLook.Styles.Select(style => Tile(styles.transform, style)).ToArray();
            Heading(content, "Settings");
            var settings = ListCard("Settings", content);
            var light = Setting(settings, "Light");
            var quality = Setting(settings, "Quality");

            var wish = Node("Wish", settings);
            Size(wish, height: RowHeight);
            var open = RowButton(wish);
            Row(wish, Pad(0), 10f);
            SettingName(wish, "Your own touch");
            var value = Ending("Value", wish);
            value.text = "Add";
            value.color = Theme.Accent;
            var wishes = TextField("Wishes", settings, "Green velvet sofa, marble floor, darker walls…", multiline: true, height: 88f);
            Stretch(wishes.textViewport, 0f, 12f, 0f, 2f);
            wishes.lineType = TMP_InputField.LineType.MultiLineSubmit;
            wishes.GetComponent<Image>().color = Color.clear;
            var strip = Strip(content, "Made so far");

            SerializedWiring.Set(panel, "tiles", tiles);
            SerializedWiring.Set(panel, "lightPicker", light);
            SerializedWiring.Set(panel, "qualityPicker", quality);
            SerializedWiring.Set(panel, "wishesButton", open);
            SerializedWiring.Set(panel, "wishesValue", value);
            SerializedWiring.Set(panel, "wishesField", wishes);
            SerializedWiring.Set(panel, "strip", strip);
            SerializedWiring.Set(panel, "scroll", scroll);
            return panel;
        }

        /// <summary>A line with a name and a small switch between two choices.</summary>
        static SegmentedControl Setting(Transform parent, string name)
        {
            var row = Node(name, parent);
            Size(row, height: RowHeight);
            Row(row, Pad(0), 10f);
            SettingName(row, name);
            var picker = Segmented("Picker", row, Track.Panel);
            Size(picker, width: 176f, height: SmallButton, flexibleWidth: 0f);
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

        /// <summary>Where to look from and the button that renders it, at the foot of the picture.</summary>
        public static Shutter Shutter(Transform area)
        {
            var bar = FootBar("Shutter", area, 60f, Pad(2, 8, 0, 0), 8f);
            var modes = Segmented("Modes", bar, Track.Bar);
            Size(modes, width: 246f, height: 56f);
            var render = FootButton("RenderButton", bar, "Render", 124f, Icons.Camera);
            var (progress, mark, status) = Progress(bar);
            InkFollows(bar.GetComponent<GlassPanel>());
            var shutter = bar.gameObject.AddComponent<Shutter>();
            SerializedWiring.Set(shutter, "modePicker", modes);
            SerializedWiring.Set(shutter, "renderButton", render);
            SerializedWiring.Set(shutter, "progress", progress);
            SerializedWiring.Set(shutter, "progressBar", mark);
            SerializedWiring.Set(shutter, "progressText", status);
            return shutter;
        }

        public static PhotoDetailPanel Detail(PanelFrames frames)
        {
            var (panel, header, content, _) = frames.Cover<PhotoDetailPanel>("PhotoDetail");
            var (caption, _, close) = HeaderBuilder.Cover(header, "Photo", hasBack: true);
            Spacer(content, 2f);
            var again = TextButton("AgainButton", content, "Render another", ButtonStyle.Primary, Icons.Camera);

            content.GetComponent<VerticalLayoutGroup>().spacing = 10f;
            Note(content, "Made", Icons.Info, "Made by AI from your 3D model. Small details can differ from the plan.");
            var wishes = Note(content, "Wishes", Icons.Edit, "");
            var outdated = Note(content, "Outdated", Icons.History, "The plan has changed since this was made.");

            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "titleText", close.transform.parent.Find("Title").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "captionText", caption);
            SerializedWiring.Set(panel, "outdated", outdated);
            SerializedWiring.Set(panel, "wishes", wishes);
            SerializedWiring.Set(panel, "wishesText", wishes.transform.Find("Text").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "againButton", again);
            return panel;
        }

        /// <summary>The frame over the model, with its own switch and buttons. Returns the buttons' bar too.</summary>
        public static (PhotoFrame frame, RectTransform bar) Frame(Transform area)
        {
            var frame = Page<PhotoFrame>("PhotoFrame", area);
            // Past the picture's place, as the panel beside it is see-through.
            const float beyond = 2000f;
            Fill(Stretch(Node("Paper", frame.transform), -beyond, -beyond, -beyond, -beyond), Stage.PlanStage.Paper).raycastTarget = true;
            var source = Picture("Source", frame.transform, PictureFit.Contain, radius: 0f);
            var photo = Picture("Photo", frame.transform, PictureFit.Contain, radius: 0f);
            var spinner = ActivityIndicator("Spinner", frame.transform, 28f, Theme.SecondaryLabel);
            Place(spinner.rectTransform, Middle, Middle, Middle, Vector2.zero, Vector2.one * 28f);
            var sides = Picker("Sides", frame.transform);

            var bar = ToolbarBar("PhotoBar", frame.transform);
            SerializedWiring.Set(frame, "source", source);
            SerializedWiring.Set(frame, "photo", photo);
            SerializedWiring.Set(frame, "sides", sides);
            SerializedWiring.Set(frame, "spinner", spinner.gameObject);
            SerializedWiring.Set(frame, "saveButton", ToolbarItem(bar, "Save", onGlass: false));
            SerializedWiring.Set(frame, "shareButton", ToolbarItem(bar, "Share", onGlass: false));
            SerializedWiring.Set(frame, "enlargeButton", ToolbarItem(bar, "Enlarge", onGlass: false));
            SerializedWiring.Set(frame, "deleteButton", ToolbarItem(bar, "Delete", onGlass: false));
            frame.gameObject.SetActive(false);
            return (frame, bar);
        }

        /// <summary>A switch at the top of the picture, where the page's own is at other times.</summary>
        public static SegmentedControl Picker(string name, Transform parent)
        {
            var top = new Vector2(0.5f, 1f);
            var picker = Segmented(name, parent, Track.Glass);
            Place((RectTransform)picker.transform, top, top, top, new Vector2(0f, -(NavHeight - FloatingControl) / 2f), new Vector2(234f, FloatingControl));
            return picker;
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

        /// <summary>A style by its name and two of its colours.</summary>
        static StyleTile Tile(Transform parent, PhotoStyle style)
        {
            var rect = Node(style.ToString(), parent);
            Size(rect, height: SmallButton);
            var background = Fill(rect, Theme.Shade, Corner.Round);
            var button = Pressable(rect, background, 0.9f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(8, 14, 0, 0), 8f);

            var colours = PhotoLook.Swatches(style);
            var disc = Card("Swatches", rect, Corner.Round, colours[0], clip: true);
            Size(disc, width: 21f, height: 21f);
            var half = Place(Node("Accent", disc), new Vector2(0.5f, 0f), Vector2.one, Middle, Vector2.zero, Vector2.zero);
            Fill(half, colours[1]);
            var name = Label("Name", rect, PhotoLook.Name(style), TextStyle.Subhead, Theme.Label, wrap: false);

            var tile = rect.gameObject.AddComponent<StyleTile>();
            SerializedWiring.Set(tile, "style", (int)style);
            SerializedWiring.Set(tile, "button", button);
            SerializedWiring.Set(tile, "background", background);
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
