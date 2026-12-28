using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Something on the page beneath that a page can grow out of, such as a card.</summary>
    public interface IPageSource
    {
        /// <summary>Where its picture is, or null once it is gone.</summary>
        RectTransform Frame { get; }

        /// <summary>The picture, or null if there is none.</summary>
        Texture Still { get; }

        /// <summary>The plain colour the picture stands on.</summary>
        Color Paper { get; }

        float Radius { get; }

        /// <summary>Whether it is part of a larger picture, which the page fades out of rather than leaving a gap in.</summary>
        bool IsOpen { get; }

        /// <summary>Whether it has become the page, and isn't in its own place meanwhile.</summary>
        bool IsAway { set; }
    }

    /// <summary>
    /// Has a page grow out of what was tapped and shrink back into it, in step with a <see cref="PageStack"/>. The window that grows is also
    /// what lies behind the page once it is open, so nothing has to be swapped when it gets there.
    /// </summary>
    public sealed class PageZoom : MonoBehaviour
    {
        const float AppearSeconds = 0.1f;
        const float LandSeconds = 0.2f;
        const float FillSeconds = 0.22f;
        const float StillSeconds = 0.3f;

        /// <summary>How long the live picture takes to give way to the still that the page closes into.</summary>
        const float LiveSeconds = 0.16f;
        const float Shadow = 0.32f;

        /// <summary>The corners of a screen, which the window has until it fills it.</summary>
        const float ScreenRadius = 44f;

        /// <summary>The size a page without a place to grow out of starts at.</summary>
        const float PlacelessSize = 0.86f;
        const float PageScale = 0.95f;

        /// <summary>How much of the way a page takes to come out of an open picture.</summary>
        const float FadeShare = 0.2f;

        static readonly Vector3[] Corners = new Vector3[4];

        [SerializeField] PageStack stack;
        [SerializeField] PagePortal portal;
        [SerializeField] CanvasGroup page;

        [Tooltip("The part of the page that a still of the model is framed in.")]
        [SerializeField] RectTransform pictureArea;

        Canvas canvas;
        IPageSource source;
        Texture still;
        Color stillPaper = PlanStage.Paper;
        Texture live;
        Rect livePart;
        bool isLeaving;
        float filled;
        float presence;
        float stillStrength;
        float liveStrength;

        /// <summary>The page has what it is to show, so it can come up.</summary>
        public bool IsFilled { private get; set; }

        /// <summary>The still of the model that stands in for the live one, or null.</summary>
        public Texture Still => still;

        /// <summary>Whether the page has room for the still, rather than showing something else there.</summary>
        public bool ShowsStill { private get; set; } = true;

        /// <summary>What the page grew out of last, to go back to.</summary>
        public IPageSource Source => source;

        void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        /// <summary>Has the page come out of this, or out of nowhere in particular if it is null.</summary>
        /// <param name="picture">The model as it will first be seen on the page, or null.</param>
        public void Open(IPageSource from, Texture picture)
        {
            Settle(from);
            (still, stillPaper, live, isLeaving) = (picture, PlanStage.Paper, null, false);
            (IsFilled, filled, stillStrength) = (false, 0f, 1f);
            presence = from == null || stack.Shown > 0f ? 1f : 0f;
            enabled = true;
            Place();
        }

        /// <summary>Has the page go back into this.</summary>
        /// <param name="picture">What the page shows of the model now, over the whole screen, or null.</param>
        /// <param name="part">The part of that picture which is clear to see, as shares of its size.</param>
        public void Close(IPageSource into, Texture picture, Rect part)
        {
            Settle(into);
            if (into?.Still != null)
                (still, stillPaper) = (into.Still, into.Paper);
            (live, livePart, isLeaving, liveStrength) = (picture, part, true, 1f);
            enabled = true;
            Place();
        }

        /// <summary>Forgets the still, for when the model has changed since.</summary>
        public void DropStill() => still = null;

        void Settle(IPageSource next)
        {
            if (source != next && IsThere(source))
                source.IsAway = false;
            source = next;
        }

        static bool IsThere(IPageSource place) => place is Object thing && thing != null;

        void LateUpdate() => Place();

        void Place()
        {
            portal.enabled = !stack.IsHidden;
            if (stack.IsHidden)
                return;
            var shown = stack.Shown;
            var isMoving = stack.IsMoving;
            var step = Time.unscaledDeltaTime;
            if (shown >= 1f && !isMoving)
                (live, isLeaving) = (null, false);
            presence = Mathf.MoveTowards(presence, shown > 0f || isMoving ? 1f : 0f, step / (shown > 0f || isMoving ? AppearSeconds : LandSeconds));
            stillStrength = Mathf.MoveTowards(stillStrength, ShowsStill || !IsFilled ? 1f : 0f, step / StillSeconds);
            liveStrength = Mathf.MoveTowards(liveStrength, stack.IsClosing ? 0f : 1f, step / LiveSeconds);
            filled = Mathf.MoveTowards(filled, IsFilled ? 1f : 0f, step / FillSeconds);
            DrawWindow(shown);
            page.alpha = filled * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.985f, shown));
            page.blocksRaycasts = IsFilled && !isLeaving;
            page.transform.localScale = Vector3.one * Mathf.Lerp(PageScale, 1f, shown);
            if (IsThere(source))
                source.IsAway = presence >= 1f && (!source.IsOpen || shown > FadeShare);
            if (presence > 0f || shown > 0f || isMoving)
                return;
            portal.enabled = enabled = false;
        }

        void DrawWindow(float shown)
        {
            var screen = Bounds((RectTransform)canvas.transform);
            var isPlaced = IsThere(source) && source.Frame != null;
            var from = isPlaced ? Bounds(source.Frame) : new Rect(screen.center - screen.size * PlacelessSize / 2f, screen.size * PlacelessSize);
            var window = Mix(from, screen, shown);
            window.center += stack.Nudge;
            var fade = isPlaced ? source.IsOpen ? shown / FadeShare : 1f : shown * 1.6f;
            portal.color = Color.white.WithAlpha(presence * Mathf.SmoothStep(0f, 1f, fade));

            var radius = Mathf.Lerp(isPlaced ? source.Radius : ScreenRadius, ScreenRadius, Mathf.Clamp01(shown * 2f)) * (1f - Mathf.InverseLerp(0.94f, 1f, shown));
            var area = Bounds(pictureArea);
            Rect Along(Rect start, Rect end)
            {
                var place = Mix(start, end, shown);
                place.center += stack.Nudge;
                return place;
            }

            Rect Framed(Texture picture) => Along(Around(from, Aspect(picture), covers: true), Around(area, Aspect(picture), covers: false));

            var under = new PortalStill { Picture = still, Paper = stillPaper, Strength = stillStrength };
            if (still != null)
                under.Place = Framed(still);
            var over = new PortalStill();
            if (live != null)
            {
                under.Strength = 1f;
                var clear = Around(from, live.width * livePart.width / (live.height * livePart.height), covers: true);
                var size = clear.size / livePart.size;
                over = new PortalStill
                {
                    Picture = live, Place = Along(new Rect(clear.min - Vector2.Scale(livePart.min, size), size), screen),
                    Strength = still == null ? 1f : Mathf.SmoothStep(0f, 1f, liveStrength),
                };
            }
            else if (isLeaving)
                under.Strength = Mathf.Max(stillStrength, 1f - Mathf.InverseLerp(0.4f, 0.9f, shown));
            else if (isPlaced && source.Still != null && source.Still != still)
                over = new PortalStill
                {
                    Picture = source.Still, Paper = source.Paper, Place = Framed(source.Still),
                    Strength = still == null && shown < 1f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.75f, shown)),
                };
            portal.Draw(window, radius, Shadow * Mathf.Clamp01(shown * 4f) * Mathf.Clamp01((1f - shown) * 4f), screen, Mathf.SmoothStep(0f, 1f, shown * 1.25f), under, over);
        }

        static float Aspect(Texture picture) => picture.width / (float)picture.height;

        static Rect Mix(Rect from, Rect to, float amount)
        {
            var size = Vector2.LerpUnclamped(from.size, to.size, amount);
            return new Rect(Vector2.LerpUnclamped(from.center, to.center, amount) - size / 2f, size);
        }

        /// <summary>A picture's place in a frame: covering all of it, or as tall as it is.</summary>
        static Rect Around(Rect frame, float aspect, bool covers)
        {
            var height = covers ? Mathf.Max(frame.height, frame.width / aspect) : frame.height;
            var size = new Vector2(height * aspect, height);
            return new Rect(frame.center - size / 2f, size);
        }

        Rect Bounds(RectTransform target)
        {
            target.GetWorldCorners(Corners);
            Vector2 min = transform.InverseTransformPoint(Corners[0]);
            Vector2 max = transform.InverseTransformPoint(Corners[2]);
            return new Rect(min, max - min);
        }
    }
}
