using System.Collections.Generic;
using FloorPlanViz.UI;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>
    /// Makes the panels that lie over each other on the sheet of glass beside a plan's picture, and keeps the parts of each that
    /// <see cref="DetailLayout"/> arranges. A panel of a tab leaves the top to the page's own header; any other has a header of its own and
    /// covers that.
    /// </summary>
    sealed class PanelFrames
    {
        /// <summary>Between the edge of the glass and the cards on it.</summary>
        public const float Side = 12f;

        /// <summary>Between the edge of the glass and words, in line with those on the cards.</summary>
        public const float TextSide = Side + CardInset;

        public const float HeaderHeight = 86f;

        /// <summary>Wider than any panel, so its content always fills it.</summary>
        const float FullWidth = 4000f;

        /// <summary>How far lists fade out at their ends.</summary>
        const int Softness = 18;

        /// <summary>How far above the foot of the glass lists end, where its sides are straight enough for the cards on them.</summary>
        const float Foot = 12f;

        readonly DetailLayout layout;
        readonly Transform parent;
        readonly List<GameObject> grabbers = new();
        readonly List<CanvasGroup> layers = new();
        CanvasGroup header;
        int coversFrom;

        public PanelFrames(DetailLayout layout, Transform parent) => (this.layout, this.parent) = (layout, parent);

        /// <summary>A layer of its own for the next panel, over those before it.</summary>
        public Transform Layer(string name)
        {
            var layer = Stretch(Node(name + "Layer", parent));
            layers.Add(layer.gameObject.AddComponent<CanvasGroup>());
            return layer;
        }

        /// <summary>What lies over all of the panels.</summary>
        public Transform Front => parent;

        /// <summary>A scrolling panel for one of the tabs.</summary>
        /// <param name="top">How much room to leave for the page's header, which is taller over a place than over the whole home.</param>
        public (T panel, RectTransform content, MomentumScroll scroll) Tab<T>(string name, float top = PlanHeader.Height) where T : AppScreen
        {
            var panel = Page<T>(name, Layer(name));
            var (scroll, content) = Body(panel.transform, top);
            SerializedWiring.Set(panel, "slidingPanel", scroll.viewport);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -20f));
            panel.gameObject.SetActive(false);
            return (panel, content, scroll);
        }

        /// <summary>The page's own header. Every panel made after it covers it.</summary>
        public RectTransform Header(float height)
        {
            coversFrom = layers.Count;
            var rect = Handle(parent, height);
            header = rect.gameObject.AddComponent<CanvasGroup>();
            return rect;
        }

        /// <summary>A scrolling panel with a header of its own.</summary>
        public (T panel, RectTransform header, RectTransform content, MomentumScroll scroll) Cover<T>(string name, float height = HeaderHeight) where T : AppScreen
        {
            var (panel, top) = Blank<T>(name, height);
            var (scroll, content) = Body(panel.transform, height);
            top.SetAsLastSibling();
            return (panel, top, content, scroll);
        }

        /// <summary>A panel with a header of its own and nothing under it yet.</summary>
        public (T panel, RectTransform header) Blank<T>(string name, float height = HeaderHeight) where T : AppScreen
        {
            var panel = Page<T>(name, Layer(name));
            var top = Handle(panel.transform, height);
            panel.gameObject.SetActive(false);
            return (panel, top);
        }

        /// <summary>The part a phone's sheet is pulled by.</summary>
        RectTransform Handle(Transform host, float height)
        {
            var top = new Vector2(0.5f, 1f);
            var rect = Place(Node("Header", host), Vector2.up, Vector2.one, top, Vector2.zero, new Vector2(0f, height));
            HitArea(rect);
            SerializedWiring.Set(rect.gameObject.AddComponent<SheetHandle>(), "layout", layout);
            Grabber(rect);
            return rect;
        }

        void Grabber(Transform host)
        {
            var top = new Vector2(0.5f, 1f);
            var grabber = Place(Node("Grabber", host), top, top, top, new Vector2(0f, -6f), new Vector2(36f, 5f));
            Fill(grabber, Theme.Brand.WithAlpha(0.3f), 2.5f);
            grabbers.Add(grabber.gameObject);
        }

        /// <summary>A scrolling column that fades out at the panel's ends.</summary>
        public (MomentumScroll scroll, RectTransform content) Body(Transform host, float top)
        {
            var body = Stretch(Node("Body", host), top: top);
            var (scroll, content) = Scroll("Scroll", body, Pad((int)Side, (int)Side, 0, 24), 0f, FullWidth);
            Soften(scroll);
            return (scroll, content);
        }

        /// <summary>Has a list fade out at the panel's ends, clear of its round corners.</summary>
        public void Soften(MomentumScroll scroll)
        {
            if (!scroll.viewport.TryGetComponent<RectMask2D>(out var mask))
                mask = scroll.viewport.gameObject.AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(0, Softness);
            mask.padding = new Vector4(0f, Foot, 0f, 0f);
        }

        public void Wire()
        {
            var deck = parent.gameObject.AddComponent<PanelDeck>();
            SerializedWiring.Set(deck, "layers", layers.ToArray());
            SerializedWiring.Set(deck, "coversFrom", coversFrom);
            SerializedWiring.Set(deck, "header", header);
            SerializedWiring.Set(layout, "grabbers", grabbers.ToArray());
        }
    }
}
