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
        const float ActionsHeight = 62f;
        const float ThumbWidth = 140f;
        const float ThumbCaption = 30f;

        static readonly Vector2 Middle = Vector2.one * 0.5f;

        public static (PhotoPanel panel, RectTransform body, RectTransform backing) Panel(Transform parent, DetailLayout layout)
        {
            var panel = Page<PhotoPanel>("PhotoSetup", parent);
            var backing = Backing(panel.transform);
            var (body, scroll, content) = Body(panel.transform);
            body.offsetMax += Vector2.down * ActionsHeight;
            var header = Header(panel.transform, layout);
            var close = HeaderButton("CloseButton", header, Icons.Close, 22f, isLeft: true);
            var place = HeaderTitle(header, "Render");

            var actions = Actions(panel.transform);
            var render = TextButton("RenderButton", actions, "Render", ButtonStyle.Filled, Icons.Camera, 48f);
            Place((RectTransform)render.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Middle, Vector2.zero, new Vector2(-2f * PanelSide, 48f));
            var (progress, bar, status) = Progress(actions);

            var tiles = Heading(content, "Style").transform.parent;
            tiles.GetComponent<HorizontalLayoutGroup>().padding.top = 4;
            var styles = PhotoLook.Styles.ToList();
            var cards = Enumerable.Range(0, (styles.Count + 1) / 2).SelectMany(line =>
            {
                if (line > 0)
                    Spacer(content, 10f);
                var row = Node("Styles", content);
                Row(row, Pad(0), 10f, TextAnchor.UpperLeft, expand: true);
                var pair = styles.Skip(line * 2).Take(2).Select(style => Tile(row, style)).ToList();
                if (pair.Count == 1)
                    Size(Node("Gap", row), width: 0f, flexibleWidth: 1f);
                return pair;
            }).ToArray();
            Heading(content, "Your own touch");
            var wishes = TextField("Wishes", content, "Green velvet sofa, marble floor, darker walls…", multiline: true, height: 88f, radius: 14f);
            wishes.lineType = TMP_InputField.LineType.MultiLineSubmit;
            wishes.GetComponent<Image>().color = Theme.Background;
            Heading(content, "Light");
            var light = Segmented("Light", content, vertical: false, onGlass: false);
            Heading(content, "Quality").text = "Best costs more";
            var quality = Segmented("Quality", content, vertical: false, onGlass: false);
            var strip = Strip(content);

            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "placeText", place);
            SerializedWiring.Set(panel, "tiles", cards);
            SerializedWiring.Set(panel, "wishesField", wishes);
            SerializedWiring.Set(panel, "lightPicker", light);
            SerializedWiring.Set(panel, "qualityPicker", quality);
            SerializedWiring.Set(panel, "renderButton", render);
            SerializedWiring.Set(panel, "progress", progress);
            SerializedWiring.Set(panel, "progressBar", bar);
            SerializedWiring.Set(panel, "progressText", status);
            SerializedWiring.Set(panel, "strip", strip);
            SerializedWiring.Set(panel, "scroll", scroll);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        public static (PhotoDetailPanel panel, RectTransform body, RectTransform backing) Detail(Transform parent, DetailLayout layout)
        {
            var panel = Page<PhotoDetailPanel>("PhotoDetail", parent);
            var backing = Backing(panel.transform);
            var (body, _, content) = Body(panel.transform);
            body.offsetMax += Vector2.down * ActionsHeight;
            var header = Header(panel.transform, layout);
            var close = HeaderButton("CloseButton", header, Icons.Close, 22f, isLeft: true);
            var caption = HeaderTitle(header, "Photo");
            var again = TextButton("AgainButton", Actions(panel.transform), "Render another", ButtonStyle.Tinted, Icons.Camera, 48f);
            Place((RectTransform)again.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Middle, Vector2.zero, new Vector2(-2f * PanelSide, 48f));

            content.GetComponent<VerticalLayoutGroup>().spacing = 10f;
            Note(content, "Made", Icons.Info, "Made by AI from your 3D model. Small details can differ from the plan.");
            var wishes = Note(content, "Wishes", Icons.Edit, "");
            var outdated = Note(content, "Outdated", Icons.History, "The plan has changed since this was made.");

            SerializedWiring.Set(panel, "closeButton", close);
            SerializedWiring.Set(panel, "titleText", caption.transform.parent.Find("Title").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "captionText", caption);
            SerializedWiring.Set(panel, "outdated", outdated);
            SerializedWiring.Set(panel, "wishes", wishes);
            SerializedWiring.Set(panel, "wishesText", wishes.transform.Find("Text").GetComponent<TMP_Text>());
            SerializedWiring.Set(panel, "againButton", again);
            panel.gameObject.SetActive(false);
            return (panel, body, backing);
        }

        /// <summary>The frame over the model, with its own switch and buttons. Returns the buttons' bar too.</summary>
        public static (PhotoFrame frame, RectTransform bar) Frame(Transform area)
        {
            var frame = Page<PhotoFrame>("PhotoFrame", area);
            Fill(frame, Stage.PlanStage.Paper).raycastTarget = true;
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
            var picker = Segmented(name, parent, vertical: false, onGlass: false);
            Place((RectTransform)picker.transform, top, top, top, new Vector2(0f, -(NavHeight - 34f) / 2f), new Vector2(228f, 34f));
            return picker;
        }

        public static PhotoStrip Strip(Transform parent)
        {
            var section = Node("Photos", parent);
            Column(section, Pad(0), 0f);
            var count = Heading(section, "Photos");
            var grid = Node("Grid", section).gameObject.AddComponent<CardGrid>();
            SerializedWiring.Set(grid, "minCardWidth", ThumbWidth);
            SerializedWiring.Set(grid, "captionHeight", ThumbCaption);
            SerializedWiring.Set(grid, "compactCaptionHeight", ThumbCaption);

            var rect = Node("PhotoThumb", grid.transform);
            var button = Pressable(rect, HitArea(rect), 1f);
            rect.gameObject.AddComponent<PressFeedback>();
            var face = Stretch(Node("Face", rect), bottom: ThumbCaption);
            Fill(face, Theme.Fill, 12f);
            var picture = Picture("Picture", face, PictureFit.Fill, radius: 12f);
            var name = Label("Name", rect, "", TextStyle.Footnote, Theme.Label, wrap: false);
            Place(name.rectTransform, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(2f, 4f), new Vector2(-4f, 18f));

            var badge = Place(Node("Outdated", face), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(6f, 6f), Vector2.zero);
            Fill(badge, Theme.Glass, 9f);
            Row(badge, Pad(8, 8, 2, 2), 0f, TextAnchor.MiddleCenter);
            FitContent(badge, horizontal: true, vertical: true);
            Label("Text", badge, "Before last edit", TextStyle.Caption, Theme.OnGlass, wrap: false);

            var thumb = rect.gameObject.AddComponent<PhotoThumb>();
            SerializedWiring.Set(thumb, "button", button);
            SerializedWiring.Set(thumb, "picture", picture);
            SerializedWiring.Set(thumb, "nameText", name);
            SerializedWiring.Set(thumb, "outdated", badge.gameObject);

            var strip = section.gameObject.AddComponent<PhotoStrip>();
            SerializedWiring.Set(strip, "template", thumb);
            SerializedWiring.Set(strip, "countText", count);
            section.gameObject.SetActive(false);
            return strip;
        }

        /// <summary>The place under a panel's header for what it is there to do.</summary>
        static RectTransform Actions(Transform panel) =>
            Place(Node("Actions", panel), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -HeaderHeight), new Vector2(0f, ActionsHeight));

        static (GameObject progress, RectTransform bar, TMP_Text status) Progress(Transform parent)
        {
            var progress = Stretch(Node("Progress", parent), PanelSide, 6f, PanelSide, 8f);
            Column(progress, Pad(0), 9f, TextAnchor.MiddleLeft);
            var line = Node("Line", progress);
            Row(line, Pad(0), 8f);
            var title = Label("Title", line, "Rendering", TextStyle.Headline, Theme.Label, wrap: false);
            Size(title, width: 0f, flexibleWidth: 1f);
            var status = Label("Status", line, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Right, wrap: false);
            var track = Node("Track", progress);
            Size(track, height: 6f);
            Fill(track, Theme.Fill, 3f);
            var bar = Stretch(Node("Bar", track));
            Fill(bar, Theme.Accent, 3f);
            progress.gameObject.SetActive(false);
            return (progress.gameObject, bar, status);
        }

        static StyleTile Tile(Transform row, PhotoStyle style)
        {
            var rect = Node(style.ToString(), row);
            Size(rect, width: 0f, height: 88f, flexibleWidth: 1f);
            var ring = Fill(rect, Theme.Background, 14f);
            var button = Pressable(rect, ring, 0.9f);
            rect.gameObject.AddComponent<PressFeedback>();
            Fill(Stretch(Node("Face", rect), 2f, 2f, 2f, 2f), Theme.Background, 12f);

            var swatches = Card("Swatches", rect, 8f, Theme.Fill, clip: true);
            Stretch(swatches, 10f, 40f, 10f, 10f);
            var share = 0f;
            foreach (var (colour, width) in PhotoLook.Swatches(style).Zip(new[] { 0.5f, 0.33f, 0.17f }, (colour, width) => (colour, width)))
            {
                var swatch = Place(Node("Swatch", swatches), new Vector2(share, 0f), new Vector2(share += width, 1f), Middle, Vector2.zero, Vector2.zero);
                Fill(swatch, colour);
            }
            var name = Label("Name", rect, PhotoLook.Name(style), TextStyle.Subhead, Theme.Label, wrap: false);
            Place(name.rectTransform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(0f, 11f), new Vector2(-24f, 20f));

            var tile = rect.gameObject.AddComponent<StyleTile>();
            SerializedWiring.Set(tile, "style", (int)style);
            SerializedWiring.Set(tile, "button", button);
            SerializedWiring.Set(tile, "ring", ring);
            SerializedWiring.Set(tile, "nameText", name);
            return tile;
        }

        static GameObject Note(Transform parent, string name, string glyph, string text)
        {
            var card = Card(name, parent, 14f, Theme.Background);
            Row(card, Pad(14, 14, 12, 12), 10f, TextAnchor.UpperLeft);
            Icon("Icon", card, glyph, 20f, Theme.SecondaryLabel);
            var label = Label("Text", card, text, TextStyle.Subhead, Theme.Label);
            Size(label, width: 0f, flexibleWidth: 1f);
            return card.gameObject;
        }
    }
}
