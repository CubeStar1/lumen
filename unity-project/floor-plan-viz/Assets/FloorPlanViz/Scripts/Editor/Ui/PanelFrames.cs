using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.UI;
using UnityEngine;
using UnityEngine.UI;
using static FloorPlanViz.Editor.UiKit;

namespace FloorPlanViz.Editor
{
    /// <summary>
    /// Makes the panels that lie over each other beside a plan's picture, and keeps the parts of each that <see cref="DetailLayout"/> arranges.
    /// A panel of a tab leaves the top to the page's own header; any other has a header of its own and covers that.
    /// </summary>
    sealed class PanelFrames
    {
        public const float Side = 20f;
        public const float HeaderHeight = 84f;
        const float SheetRadius = 22f;

        /// <summary>Wider than any panel, so its content always fills it.</summary>
        const float FullWidth = 4000f;

        /// <summary>How far backgrounds run past the safe area, to the screen's edges.</summary>
        const float Overhang = 200f;

        readonly DetailLayout layout;
        readonly Transform parent;
        readonly List<RectTransform> bodies = new();
        readonly List<RectTransform> backings = new();
        readonly List<GameObject> grabbers = new();

        public PanelFrames(DetailLayout layout, Transform parent) => (this.layout, this.parent) = (layout, parent);

        public Transform Parent => parent;

        /// <summary>A scrolling panel for one of the tabs.</summary>
        public (T panel, RectTransform content, MomentumScroll scroll) Tab<T>(string name) where T : AppScreen
        {
            var panel = Page<T>(name, parent);
            backings.Add(Backing(panel.transform));
            var (scroll, content) = Body(panel.transform, HeaderBuilder.Height);
            SerializedWiring.Set(panel, "slidingPanel", scroll.viewport);
            SerializedWiring.Set(panel, "slideFrom", new Vector2(0f, -20f));
            panel.gameObject.SetActive(false);
            return (panel, content, scroll);
        }

        /// <summary>A scrolling panel with a header of its own.</summary>
        public (T panel, RectTransform header, RectTransform content, MomentumScroll scroll) Cover<T>(string name, float height = HeaderHeight) where T : AppScreen
        {
            var (panel, header) = Blank<T>(name, height);
            var (scroll, content) = Body(panel.transform, height);
            header.SetAsLastSibling();
            return (panel, header, content, scroll);
        }

        /// <summary>A panel with a header of its own and nothing under it yet.</summary>
        public (T panel, RectTransform header) Blank<T>(string name, float height = HeaderHeight) where T : AppScreen
        {
            var panel = Page<T>(name, parent);
            backings.Add(Backing(panel.transform));
            var header = Handle(panel.transform, height);
            panel.gameObject.SetActive(false);
            return (panel, header);
        }

        /// <summary>The part a phone's sheet is pulled by.</summary>
        public RectTransform Handle(Transform host, float height)
        {
            var top = new Vector2(0.5f, 1f);
            var header = Place(Node("Header", host), Vector2.up, Vector2.one, top, Vector2.zero, new Vector2(0f, height));
            HitArea(header);
            SerializedWiring.Set(header.gameObject.AddComponent<SheetHandle>(), "layout", layout);
            var grabber = Place(Node("Grabber", header), top, top, top, new Vector2(0f, -7f), new Vector2(36f, 5f));
            Fill(grabber, Theme.TertiaryLabel, 2.5f);
            grabbers.Add(grabber.gameObject);
            return header;
        }

        /// <summary>A scrolling column that is cut off at the panel's edges.</summary>
        public (MomentumScroll scroll, RectTransform content) Body(Transform host, float top)
        {
            var body = Stretch(Node("Body", host), top: top);
            var (scroll, content) = Scroll("Scroll", body, Pad((int)Side, (int)Side, 0, 28), 0f, FullWidth);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            bodies.Add(body);
            return (scroll, content);
        }

        /// <summary>Has the list in an area of its own making end clear of the message box.</summary>
        public void Add(RectTransform body) => bodies.Add(body);

        /// <summary>A panel's white surface, on to the edges of the screen. Its rounded corners show only where it is a sheet.</summary>
        public static RectTransform Backing(Transform panel)
        {
            var back = Stretch(Node("Back", panel), bottom: -Overhang);
            Fill(back, Theme.Surface, SheetRadius).raycastTarget = true;
            return back;
        }

        public void Wire(RectTransform ownBacking)
        {
            backings.Add(ownBacking);
            SerializedWiring.Set(layout, "lists", bodies.Select(b => b.GetComponentInChildren<MomentumScroll>(true)).ToArray());
            SerializedWiring.Set(layout, "backings", backings.ToArray());
            SerializedWiring.Set(layout, "grabbers", grabbers.ToArray());
        }
    }
}
