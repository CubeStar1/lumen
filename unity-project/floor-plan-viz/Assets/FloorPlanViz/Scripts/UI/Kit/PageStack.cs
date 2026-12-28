using System;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Opens one page over another, as iOS zooms into a photo: a <see cref="PageZoom"/> has the new page grow out of what was tapped, while the
    /// one beneath sinks back and dims. A drag from the left edge takes hold of the page, and letting go sends it back or leaves it open.
    /// </summary>
    public sealed class PageStack : MonoBehaviour
    {
        const float Response = 0.5f;
        const float DimAmount = 0.22f;
        const float SunkScale = 0.94f;
        const float FlickSpeed = 500f;

        /// <summary>How far a drag across the whole screen shrinks the page, and how much of the way it follows the finger.</summary>
        const float DragShrink = 0.6f;
        const float DragFollow = 0.35f;

        [SerializeField] AppScreen root;
        [SerializeField] AppScreen top;
        [SerializeField] CanvasGroup dim;

        float shown;
        float goal;
        float velocity;
        Vector2 nudgeSpeed;
        bool isHeld;

        /// <summary>The top page has been taken hold of, to be dragged away.</summary>
        public event Action Held;

        /// <summary>The top page has been dragged away by hand.</summary>
        public event Action Popped;

        /// <summary>Whether a page is still opening or closing.</summary>
        public bool IsMoving => isHeld || shown != goal;

        /// <summary>Whether the top page is on its way out, rather than being held or coming back.</summary>
        public bool IsClosing => !isHeld && goal == 0f;

        /// <summary>How far the top page has opened, from 0 to 1.</summary>
        public float Shown => shown;

        /// <summary>How far a finger has pulled the page out of its way.</summary>
        public Vector2 Nudge { get; private set; }

        /// <summary>Whether both pages are off the screen.</summary>
        public bool IsHidden { get; private set; }

        float Width => ((RectTransform)transform).rect.width;

        public void Push(bool animate = true) => Go(1f, animate);

        public void Pop(bool animate = true) => Go(0f, animate);

        /// <summary>Takes both pages off the screen, for the full-screen views.</summary>
        public void HideAll()
        {
            goal = shown;
            IsHidden = true;
            root.Cut(false);
            top.Cut(false);
            Place();
        }

        public void Hold()
        {
            isHeld = true;
            velocity = 0f;
            nudgeSpeed = Vector2.zero;
            root.Cut(true);
            Held?.Invoke();
        }

        /// <summary>Has the held page follow a finger that has moved this far, in points.</summary>
        public void Drag(Vector2 offset)
        {
            shown = 1f - Mathf.Clamp01(offset.x / Width) * DragShrink;
            Nudge = offset * DragFollow;
            Place();
        }

        /// <param name="speed">How fast the finger was going to the right, in points a second.</param>
        public void Release(float speed)
        {
            isHeld = false;
            velocity = -speed / Width * DragShrink;
            var leaves = speed > FlickSpeed || (speed > -FlickSpeed && 1f - shown > DragShrink / 3f);
            goal = leaves ? 0f : 1f;
            if (leaves)
                Popped?.Invoke();
        }

        void Go(float target, bool animate)
        {
            goal = target;
            IsHidden = false;
            root.Cut(true);
            top.Cut(true);
            if (animate)
            {
                Place();
                return;
            }
            (shown, Nudge) = (target, Vector2.zero);
            Settle();
        }

        void Update()
        {
            if (isHeld || shown == goal)
                return;
            var delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            shown = Motion.Spring(shown, goal, ref velocity, Response, delta);
            Nudge = new Vector2(Motion.Spring(Nudge.x, 0f, ref nudgeSpeed.x, Response, delta), Motion.Spring(Nudge.y, 0f, ref nudgeSpeed.y, Response, delta));
            if (Motion.IsSettled(shown, goal, velocity, 0.0012f))
                Settle();
            else
                Place();
        }

        /// <summary>Once at rest only the page in view stays on, so the hidden one costs nothing.</summary>
        void Settle()
        {
            shown = goal;
            velocity = 0f;
            Nudge = nudgeSpeed = Vector2.zero;
            root.Cut(goal == 0f);
            top.Cut(goal == 1f);
            Place();
        }

        void Place()
        {
            root.transform.localScale = Vector3.one * Mathf.Lerp(1f, SunkScale, shown);
            dim.alpha = shown * DimAmount;
            dim.gameObject.SetActive(!IsHidden && root.gameObject.activeSelf && shown > 0f);
        }
    }
}
