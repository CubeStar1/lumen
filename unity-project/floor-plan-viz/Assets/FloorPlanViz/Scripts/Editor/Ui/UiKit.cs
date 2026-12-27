using FloorPlanViz.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.Editor
{
    enum TextStyle
    {
        LargeTitle,
        Title1,
        Title3,
        Headline,
        Body,
        Subhead,
        Footnote,
        Caption,
    }

    enum ButtonStyle
    {
        Filled,
        Tinted,
        Gray,
        Plain,
        Light,
        Glass,
        GlassAccent,
    }

    /// <summary>What a segmented control lies on.</summary>
    enum Track
    {
        Paper,
        DarkGlass,

        /// <summary>A sheet of glass of its own.</summary>
        Glass,

        /// <summary>The glass of the bar it is part of.</summary>
        Bar,
    }

    /// <summary>Builds uGUI elements in iOS style. Sizes are in points; the canvas scales them per device.</summary>
    static class UiKit
    {
        public const float Hairline = 0.66f;

        /// <summary>A corner radius for glass whose ends are to be half circles, whatever its height.</summary>
        public const float Round = 1000f;

        /// <summary>Inter's line height as a multiple of font size. Ellipsis text renders nothing if its box is shorter.</summary>
        const float LineHeight = 1.22f;

        /// <summary>Narrow enough for all seven of the AR toolbar's buttons to fit across a 390 pt phone.</summary>
        const float ToolbarItemWidth = 50f;

        static UiAssets assets;

        public static void Use(UiAssets value) => assets = value;

        public static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Anchors to a point (or a span when min and max differ) with a pivot, offset and size.</summary>
        public static RectTransform Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectOffset Pad(int left, int right, int top, int bottom) => new(left, right, top, bottom);

        public static RectOffset Pad(int all) => new(all, all, all, all);

        public static VerticalLayoutGroup Column(Component host, RectOffset padding, float spacing, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var layout = host.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup Row(Component host, RectOffset padding, float spacing, TextAnchor alignment = TextAnchor.MiddleLeft, bool expand = false)
        {
            var layout = host.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = expand;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /// <summary>Sets the layout sizes that are given (non-negative) and leaves the rest unchanged.</summary>
        public static LayoutElement Size(Component target, float width = -1f, float height = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            if (!target.TryGetComponent<LayoutElement>(out var element))
                element = target.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f)
                element.preferredWidth = element.minWidth = width;
            if (height >= 0f)
                element.preferredHeight = element.minHeight = height;
            if (flexibleWidth >= 0f)
                element.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f)
                element.flexibleHeight = flexibleHeight;
            return element;
        }

        public static void FitContent(Component target, bool horizontal, bool vertical)
        {
            var fitter = target.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        public static RectTransform Spacer(Transform parent, float height = -1f, bool flexible = false)
        {
            var rect = Node("Spacer", parent);
            Size(rect, height: height, flexibleWidth: flexible ? 1f : -1f, flexibleHeight: flexible ? 1f : -1f);
            return rect;
        }

        public static Image Fill(Component target, Color colour, float radius = 0f)
        {
            var image = target.gameObject.AddComponent<ShapeImage>();
            image.color = colour;
            image.raycastTarget = false;
            image.GetComponent<CanvasRenderer>().cullTransparentMesh = true;
            if (radius > 0f)
            {
                image.sprite = assets.Rounded;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = UiAssets.RoundedBorder / radius;
            }
            return image;
        }

        /// <summary>A background of glass, with its own rim and shadow, over the nearest picture that has been laid out for it.</summary>
        public static GlassPanel Glass(Component target, GlassLook look, float radius)
        {
            var sheet = target.gameObject.AddComponent<GlassPanel>();
            sheet.material = assets.Glass;
            sheet.raycastTarget = false;
            SerializedWiring.Set(sheet, "look", (int)look);
            SerializedWiring.Set(sheet, "radius", radius);
            if (Behind(target.transform) is { } backdrop)
                SerializedWiring.Set(sheet, "backdrop", backdrop);
            return sheet;
        }

        /// <summary>The picture that a control lies over: the closest one beside it, or beside what it is in.</summary>
        static GlassBackdrop Behind(Transform control)
        {
            for (var level = control.parent; level != null; level = level.parent)
                foreach (Transform sibling in level)
                    if (sibling.TryGetComponent<GlassBackdrop>(out var backdrop))
                        return backdrop;
            return null;
        }

        /// <summary>Has the glass that is laid over a picture show it.</summary>
        /// <param name="extent">A larger area that the picture's edges run on into, if it stands on plain colour.</param>
        public static RoundedPicture UnderGlass(RoundedPicture picture, RectTransform extent = null)
        {
            var backdrop = picture.gameObject.AddComponent<GlassBackdrop>();
            SerializedWiring.Set(backdrop, "picture", picture);
            SerializedWiring.Set(backdrop, "extent", extent);
            return picture;
        }

        /// <summary>Lays controls over a picture that isn't beside them.</summary>
        public static void LayOver(Component controls, RoundedPicture picture)
        {
            foreach (var sheet in controls.GetComponentsInChildren<GlassPanel>(true))
                SerializedWiring.Set(sheet, "backdrop", picture.GetComponent<GlassBackdrop>());
        }

        public static VerticalFade Fade(RectTransform target, Color colour, float solidFrom = 1f)
        {
            var fade = target.gameObject.AddComponent<VerticalFade>();
            fade.color = colour;
            fade.raycastTarget = false;
            SerializedWiring.Set(fade, "solidFrom", solidFrom);
            return fade;
        }

        public static RectTransform Card(string name, Transform parent, float radius = 14f, Color? colour = null, bool clip = false)
        {
            var rect = Node(name, parent);
            Fill(rect, colour ?? Theme.Surface, radius);
            if (clip)
                rect.gameObject.AddComponent<Mask>();
            return rect;
        }

        public static void DropShadow(RectTransform target, float spread = 14f, float opacity = 0.16f)
        {
            var shadow = Node("Shadow", target);
            shadow.SetAsFirstSibling();
            Stretch(shadow, -spread, -spread - 4f, -spread, -spread + 4f);
            shadow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = shadow.gameObject.AddComponent<Image>();
            image.sprite = assets.Shadow;
            image.type = Image.Type.Sliced;
            image.color = new Color(0f, 0f, 0f, opacity);
            image.raycastTarget = false;
            CoverShadow(target);
        }

        /// <summary>Draws the element's own shape again over the middle of its shadow, which as a child would otherwise darken it.</summary>
        static void CoverShadow(RectTransform target)
        {
            var own = target.GetComponent<ShapeImage>();
            var face = Stretch(Node("Face", target));
            face.SetSiblingIndex(1);
            face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var cover = Fill(face, own.color);
            cover.sprite = own.sprite;
            cover.type = own.type;
            cover.pixelsPerUnitMultiplier = own.pixelsPerUnitMultiplier;
        }

        /// <summary>The soft shadow a page casts on the one beneath as it slides over it.</summary>
        public static RectTransform EdgeShadow(Transform parent)
        {
            var edge = Stretch(Node("EdgeShadow", parent), bottom: -200f, top: -200f);
            edge.gameObject.AddComponent<Canvas>();
            var shade = Place(Node("Shade", edge), Vector2.zero, Vector2.up, new Vector2(1f, 0.5f), new Vector2(26f, 0f), new Vector2(52f, 0f));
            var image = shade.gameObject.AddComponent<Image>();
            image.sprite = assets.Shadow;
            image.type = Image.Type.Sliced;
            image.color = new Color(0f, 0f, 0f, 0.3f);
            image.raycastTarget = false;
            return edge;
        }

        public static RoundedPicture Picture(string name, Transform parent, PictureFit fit, float radius)
        {
            var picture = Stretch(Node(name, parent)).gameObject.AddComponent<RoundedPicture>();
            picture.raycastTarget = false;
            SerializedWiring.Set(picture, "fit", (int)fit);
            SerializedWiring.Set(picture, "radius", radius);
            return picture;
        }

        public static TMP_Text Label(string name, Transform parent, string content, TextStyle style, Color colour,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool wrap = true)
        {
            var text = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = assets.Font;
            text.text = content;
            text.color = colour;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            (text.fontSize, text.fontWeight, text.characterSpacing) = style switch
            {
                TextStyle.LargeTitle => (34f, FontWeight.Bold, -1.6f),
                TextStyle.Title1 => (28f, FontWeight.Bold, -1.2f),
                TextStyle.Title3 => (20f, FontWeight.SemiBold, -0.8f),
                TextStyle.Headline => (17f, FontWeight.SemiBold, -0.6f),
                TextStyle.Body => (17f, FontWeight.Regular, -0.6f),
                TextStyle.Subhead => (15f, FontWeight.Regular, -0.4f),
                TextStyle.Footnote => (13f, FontWeight.Regular, -0.2f),
                _ => (11f, FontWeight.Medium, 0f),
            };
            if (!wrap)
                text.gameObject.AddComponent<LayoutElement>().minHeight = Mathf.Ceil(text.fontSize * LineHeight);
            return text;
        }

        /// <summary>A line or two in the typeface of the app's name.</summary>
        public static TMP_Text Serif(string name, Transform parent, float size, Color colour,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool wrap = true)
        {
            var text = Label(name, parent, "", TextStyle.LargeTitle, colour, alignment, wrap);
            text.font = assets.BrandFont;
            (text.fontSize, text.fontWeight, text.characterSpacing) = (size, FontWeight.Regular, -1f);
            return text;
        }

        /// <summary>A few words to tap, without a shape of their own.</summary>
        public static Button Link(string name, Transform parent, string words, TextStyle style = TextStyle.Subhead, float height = 28f)
        {
            var rect = Node(name, parent);
            Size(rect, height: height);
            var button = Pressable(rect, HitArea(rect), 0.6f);
            rect.gameObject.AddComponent<PressFeedback>();
            Row(rect, Pad(0), 0f);
            var label = Label("Label", rect, words, style, Theme.Accent, wrap: false);
            label.fontWeight = FontWeight.Medium;
            return button;
        }

        /// <summary>The app's name in its own typeface.</summary>
        public static TMP_Text Wordmark(Transform parent, float size)
        {
            var text = Label("Wordmark", parent, Theme.AppName, TextStyle.LargeTitle, Theme.Brand, wrap: false);
            text.font = assets.BrandFont;
            text.fontSize = size;
            text.fontWeight = FontWeight.Regular;
            text.characterSpacing = -1f;
            return text;
        }

        public static TMP_Text Icon(string name, Transform parent, string glyph, float size, Color colour)
        {
            var text = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = assets.IconFont;
            text.text = glyph;
            text.fontSize = size;
            text.color = colour;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            Size(text, width: size, height: size);
            return text;
        }

        public static TMP_Text SectionHeader(Transform parent, string title)
        {
            var text = Label("Header", parent, title.ToUpperInvariant(), TextStyle.Footnote, Theme.SecondaryLabel);
            text.margin = new Vector4(16f, 22f, 16f, 6f);
            return text;
        }

        public static Image Separator(Transform parent, float inset = 0f)
        {
            var rect = Node("Separator", parent);
            Size(rect, height: Hairline);
            var line = Node("Line", rect);
            Stretch(line, left: inset);
            return Fill(line, Theme.Separator);
        }

        /// <summary>A hairline along the bottom edge that takes no part in layout.</summary>
        public static GameObject BottomSeparator(RectTransform parent, float inset)
        {
            var rect = Node("Separator", parent);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(rect, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), new Vector2(inset / 2f, 0f), new Vector2(-inset, Hairline));
            Fill(rect, Theme.Separator);
            return rect.gameObject;
        }

        public static Button Pressable(Component target, Graphic graphic, float pressed = 0.88f)
        {
            graphic.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colours = button.colors;
            colours.normalColor = colours.highlightedColor = colours.selectedColor = Color.white;
            colours.pressedColor = new Color(pressed, pressed, pressed, 1f);
            colours.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colours.fadeDuration = 0.08f;
            button.colors = colours;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        public static Button TextButton(string name, Transform parent, string label, ButtonStyle style, string icon = null,
            float height = 50f, float radius = 14f)
        {
            var rect = Node(name, parent);
            Size(rect, height: height);
            var (background, foreground, weight) = style switch
            {
                ButtonStyle.Filled => (Theme.Accent, Color.white, FontWeight.SemiBold),
                ButtonStyle.Tinted => (Theme.AccentTint, Theme.Accent, FontWeight.SemiBold),
                ButtonStyle.Gray => (Theme.Fill, Theme.Label, FontWeight.SemiBold),
                ButtonStyle.Light => (Theme.GlassActive, Theme.Label, FontWeight.SemiBold),
                ButtonStyle.Glass => (Color.white, Theme.Brand, FontWeight.SemiBold),
                ButtonStyle.GlassAccent => (Theme.Accent, Color.white, FontWeight.SemiBold),
                _ => (Color.clear, Theme.Accent, FontWeight.Regular),
            };
            Graphic shape = style switch
            {
                ButtonStyle.Glass => Glass(rect, GlassLook.Control, radius),
                ButtonStyle.GlassAccent => Glass(rect, GlassLook.Accent, radius),
                _ => Fill(rect, background, radius),
            };
            var button = Pressable(rect, shape, 0.85f);
            if (style == ButtonStyle.Plain)
                HighlightOnPress(button, shape);
            else
                rect.gameObject.AddComponent<PressFeedback>();

            var content = Node("Content", rect);
            Stretch(content);
            Row(content, Pad(16, 16, 0, 0), 8f, TextAnchor.MiddleCenter);
            if (icon != null)
                Icon("Icon", content, icon, 21f, foreground);
            var text = Label("Label", content, label, TextStyle.Headline, foreground, TextAlignmentOptions.Center, wrap: false);
            text.fontWeight = weight;
            return button;
        }

        /// <summary>An invisible background that shows a light grey wash while pressed, like a table cell.</summary>
        static void HighlightOnPress(Button button, Graphic background)
        {
            background.color = new Color(0f, 0f, 0f, 0.08f);
            var colours = button.colors;
            colours.normalColor = colours.highlightedColor = colours.selectedColor = colours.disabledColor = new Color(1f, 1f, 1f, 0f);
            colours.pressedColor = Color.white;
            button.colors = colours;
        }

        public static Button IconButton(string name, Transform parent, string glyph, float size, float iconSize, Color iconColour, Color background)
        {
            var rect = Node(name, parent);
            return IconButton(rect, Fill(rect, background, size / 2f), glyph, size, iconSize, iconColour, 0.6f);
        }

        /// <summary>A round glass button for a control that floats on a picture.</summary>
        public static Button GlassButton(string name, Transform parent, string glyph, float size, float iconSize)
        {
            var rect = Node(name, parent);
            return IconButton(rect, Glass(rect, GlassLook.Control, size / 2f), glyph, size, iconSize, Theme.Brand, 0.85f);
        }

        static Button IconButton(RectTransform rect, Graphic shape, string glyph, float size, float iconSize, Color iconColour, float pressed)
        {
            Size(rect, width: size, height: size);
            rect.sizeDelta = Vector2.one * size;
            var button = Pressable(rect, shape, pressed);
            rect.gameObject.AddComponent<PressFeedback>();
            var icon = Icon("Icon", rect, glyph, iconSize, iconColour);
            Stretch(icon.rectTransform);
            return button;
        }

        /// <summary>A text field without a background of its own, which grows with what is typed. Return sends; the caller listens to onSubmit.</summary>
        public static TMP_InputField GrowingTextField(string name, Transform parent, Color ink, Color faint)
        {
            const float line = 22f;
            var field = TextField(name, parent, "", multiline: true, height: line);
            field.GetComponent<Image>().color = Color.clear;
            field.lineType = TMP_InputField.LineType.MultiLineSubmit;
            Stretch(field.textViewport);
            field.textComponent.color = ink;
            field.placeholder.color = faint;
            field.gameObject.AddComponent<GrowingField>();
            return field;
        }

        public static TMP_InputField TextField(string name, Transform parent, string placeholder, bool multiline, float height, float radius = 10f)
        {
            var rect = Node(name, parent);
            Size(rect, height: height);
            var image = Fill(rect, Theme.Fill, radius);
            image.raycastTarget = true;

            var viewport = Stretch(Node("Text Area", rect), 12f, 8f, 12f, 8f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var alignment = multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left;
            var hint = Label("Placeholder", viewport, placeholder, TextStyle.Body, Theme.SecondaryLabel, alignment, wrap: multiline);
            var value = Label("Text", viewport, "", TextStyle.Body, Theme.Label, alignment, wrap: multiline);
            Stretch(hint.rectTransform);
            Stretch(value.rectTransform);

            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = value;
            field.placeholder = hint;
            field.targetGraphic = image;
            field.fontAsset = assets.Font;
            field.pointSize = 17f;
            field.caretColor = Theme.Accent;
            field.customCaretColor = true;
            field.caretWidth = 2;
            field.selectionColor = Theme.AccentTint;
            field.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            return field;
        }

        /// <summary>
        /// A vertical scroll view whose content column is padded to stay readable on wide screens. The content has a canvas of its own, so
        /// scrolling moves it without redrawing it, and it isn't clipped: pages fill the screen, and their bars cover what runs under them.
        /// </summary>
        public static (MomentumScroll scroll, RectTransform content) Scroll(string name, Transform parent, RectOffset padding, float spacing, float maxWidth,
            int tabletSide = 0)
        {
            var root = Stretch(Node(name, parent));
            var scroll = root.gameObject.AddComponent<MomentumScroll>();
            var viewport = Stretch(Node("Viewport", root));
            HitArea(viewport);

            var content = Place(Node("Content", viewport), Vector2.up, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            OwnCanvas(content);
            Column(content, padding, spacing);
            Responsive(content, maxWidth, padding.left, tabletSide);
            FitContent(content, horizontal: false, vertical: true);

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            return (scroll, content);
        }

        /// <summary>Redraws an element on its own, so its movement doesn't disturb its surroundings and theirs doesn't disturb it.</summary>
        public static void OwnCanvas(Component target)
        {
            target.gameObject.AddComponent<Canvas>();
            target.gameObject.AddComponent<GraphicRaycaster>();
        }

        /// <summary>Catches touches without drawing anything.</summary>
        public static Image HitArea(Component target)
        {
            var image = target.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            image.GetComponent<CanvasRenderer>().cullTransparentMesh = true;
            return image;
        }

        public static void Responsive(Component layoutHost, float maxWidth, int minSide, int tabletSide = 0)
        {
            var padding = layoutHost.gameObject.AddComponent<ResponsivePadding>();
            SerializedWiring.Set(padding, "maxWidth", maxWidth);
            SerializedWiring.Set(padding, "minSide", minSide);
            SerializedWiring.Set(padding, "tabletSide", Mathf.Max(minSide, tabletSide));
        }

        public static T Page<T>(string name, Transform parent) where T : AppScreen
        {
            var rect = Stretch(Node(name, parent));
            rect.gameObject.AddComponent<CanvasGroup>();
            OwnCanvas(rect);
            return rect.gameObject.AddComponent<T>();
        }

        /// <summary>A segmented control whose segments are made at runtime from a hidden template.</summary>
        public static SegmentedControl Segmented(string name, Transform parent, Track track = Track.Paper, bool vertical = false)
        {
            var isGlass = track is Track.Glass or Track.Bar;
            var onDark = track == Track.DarkGlass;
            var rect = Node(name, parent);
            if (track == Track.Glass)
                Glass(rect, GlassLook.Control, vertical ? 24f : Round).raycastTarget = true;
            else if (track != Track.Bar)
                Fill(rect, onDark ? Theme.Glass : Theme.Fill, vertical ? 24f : 9f).raycastTarget = true;
            if (vertical)
            {
                Column(rect, Pad(4), 2f, TextAnchor.UpperCenter);
                FitContent(rect, horizontal: true, vertical: true);
            }
            else
            {
                Row(rect, Pad(isGlass ? 4 : 2), isGlass ? 0f : 2f, TextAnchor.MiddleCenter, expand: true).childForceExpandHeight = isGlass;
                Size(rect, height: isGlass ? 44f : 34f, flexibleHeight: 0f);
            }

            var thumb = Place(Node("Thumb", rect), Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            thumb.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (isGlass)
                Glass(thumb, GlassLook.Thumb, Round);
            else
                Fill(thumb, onDark ? Theme.GlassActive : Theme.Surface, vertical ? 20f : 7f);

            var segment = Node("Segment", rect);
            Size(segment, width: vertical ? 76f : 0f, height: vertical ? 40f : 30f, flexibleWidth: vertical ? 0f : 1f);
            var fill = Fill(segment, Color.clear, vertical ? 20f : 7f);
            var button = Pressable(segment, fill, 0.8f);
            var label = Label("Label", segment, "", TextStyle.Subhead, Theme.Label, TextAlignmentOptions.Center, wrap: false);
            Stretch(label.rectTransform, 6f, 0f, 6f, 0f);
            segment.gameObject.SetActive(false);

            var control = rect.gameObject.AddComponent<SegmentedControl>();
            SerializedWiring.Set(control, "track", rect);
            SerializedWiring.Set(control, "segmentTemplate", button);
            SerializedWiring.Set(control, "thumb", thumb);
            SerializedWiring.Set(control, "idleInk", onDark ? Theme.OnGlass : Theme.Label);
            return control;
        }

        /// <summary>Tabs side by side over a hairline, with a mark that slides under the open one. They are made at runtime from a hidden template.</summary>
        public static SegmentedControl Tabs(string name, Transform parent)
        {
            const float markHeight = 2.5f;
            var rect = Node(name, parent);
            Row(rect, Pad(0), 22f);
            BottomSeparator(rect, 0f);

            var thumb = Place(Node("Thumb", rect), Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            thumb.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var mark = Place(Node("Mark", thumb), Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, markHeight));
            Fill(mark, Theme.Accent, markHeight / 2f);

            var segment = Node("Tab", rect);
            Size(segment, height: 40f);
            var button = Pressable(segment, HitArea(segment), 0.6f);
            Row(segment, Pad(0), 0f, TextAnchor.MiddleCenter);
            Label("Label", segment, "", TextStyle.Subhead, Theme.SecondaryLabel, TextAlignmentOptions.Center, wrap: false);
            segment.gameObject.SetActive(false);

            var control = rect.gameObject.AddComponent<SegmentedControl>();
            SerializedWiring.Set(control, "track", rect);
            SerializedWiring.Set(control, "segmentTemplate", button);
            SerializedWiring.Set(control, "thumb", thumb);
            SerializedWiring.Set(control, "idleInk", Theme.SecondaryLabel);
            return control;
        }

        public static ToggleSwitch Switch(string name, Transform parent)
        {
            const float width = 48f;
            const float height = 29f;
            const float knobSize = 25f;
            var rect = Node(name, parent);
            Size(rect, width: width, height: height);
            var track = Fill(rect, Theme.Fill, height / 2f);
            var middle = Vector2.one * 0.5f;
            var knob = Place(Node("Knob", rect), middle, middle, middle, Vector2.zero, Vector2.one * knobSize);
            Fill(knob, Color.white, knobSize / 2f);
            DropShadow(knob, 5f, 0.2f);
            var control = rect.gameObject.AddComponent<ToggleSwitch>();
            SerializedWiring.Set(control, "button", Pressable(rect, track, 0.95f));
            SerializedWiring.Set(control, "track", track);
            SerializedWiring.Set(control, "knob", knob);
            SerializedWiring.Set(control, "travel", (width - height) / 2f);
            return control;
        }

        /// <summary>A round icon button over a caption, for a toolbar on glass or on a light surface.</summary>
        public static ToolbarButton ToolbarItem(Transform parent, string name, bool onGlass = true)
        {
            var ink = onGlass ? Theme.OnGlass : Theme.SecondaryLabel;
            var rect = Node(name, parent);
            Size(rect, width: ToolbarItemWidth, height: 64f);
            var top = new Vector2(0.5f, 1f);
            var disc = Place(Node("Disc", rect), top, top, top, Vector2.zero, Vector2.one * 44f);
            var discImage = Fill(disc, onGlass ? Color.white.WithAlpha(0.18f) : Theme.Fill, 22f);
            var button = Pressable(rect, discImage, 0.7f);
            rect.gameObject.AddComponent<PressFeedback>();
            var icon = Icon("Icon", disc, Icons.Label, 23f, ink);
            Stretch(icon.rectTransform);
            var caption = Label("Caption", rect, name, TextStyle.Caption, ink, TextAlignmentOptions.Center, wrap: false);
            Place(caption.rectTransform, Vector2.zero, Vector2.right, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 16f));

            var item = rect.gameObject.AddComponent<ToolbarButton>();
            SerializedWiring.Set(item, "button", button);
            SerializedWiring.Set(item, "disc", discImage);
            SerializedWiring.Set(item, "iconText", icon);
            SerializedWiring.Set(item, "captionText", caption);
            SerializedWiring.Set(item, "onGlass", onGlass);
            return item;
        }

        public static Image Circle(string name, Transform parent, float size, Color colour)
        {
            var rect = Node(name, parent);
            Size(rect, width: size, height: size);
            rect.sizeDelta = Vector2.one * size;
            return Fill(rect, colour, size / 2f);
        }

        public static Image ActivityIndicator(string name, Transform parent, float size, Color colour)
        {
            var rect = Node(name, parent);
            Size(rect, width: size, height: size);
            rect.sizeDelta = Vector2.one * size;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = assets.Spinner;
            image.color = colour;
            image.raycastTarget = false;
            rect.gameObject.AddComponent<Canvas>();
            rect.gameObject.AddComponent<Spinner>();
            return image;
        }
    }
}
