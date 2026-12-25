using System;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Slides one page over another like UINavigationController: the new page comes in from the right while the one beneath drifts left and
    /// dims, and a drag from the left edge pulls it back.
    /// </summary>
    public sealed class PageStack : MonoBehaviour
    {
        const float Response = 0.42f;
        const float Parallax = 0.3f;
        const float DimAmount = 0.14f;
        const float FlickSpeed = 500f;

        [SerializeField] AppScreen root;
        [SerializeField] AppScreen top;
        [SerializeField] CanvasGroup dim;
        [SerializeField] RectTransform edgeShadow;

        float shown;
        float goal;
        float velocity;
        bool isHeld;

        /// <summary>The top page has been dragged off the screen by hand.</summary>
        public event Action Popped;

        /// <summary>Whether a page is still sliding.</summary>
        public bool IsMoving => isHeld || shown != goal;

        float Width => ((RectTransform)transform).rect.width;

        public void Push(bool animate = true) => Go(1f, animate);

        public void Pop(bool animate = true) => Go(0f, animate);

        /// <summary>Takes both pages off the screen, for the full-screen views.</summary>
        public void HideAll()
        {
            goal = shown;
            root.Cut(false);
            top.Cut(false);
            Dress();
        }

        public void Hold()
        {
            isHeld = true;
            velocity = 0f;
            root.Cut(true);
        }

        /// <summary>Moves the held page this far from its place, in points.</summary>
        public void Drag(float offset)
        {
            shown = 1f - Mathf.Clamp01(offset / Width);
            Place();
        }

        public void Release(float speed)
        {
            isHeld = false;
            velocity = -speed / Width;
            var leaves = speed > FlickSpeed || (speed > -FlickSpeed && shown < 0.5f);
            goal = leaves ? 0f : 1f;
            if (leaves)
                Popped?.Invoke();
        }

        void Go(float target, bool animate)
        {
            goal = target;
            root.Cut(true);
            top.Cut(true);
            if (!animate)
                shown = target;
            Place();
            if (!animate)
                Settle();
        }

        void Update()
        {
            if (isHeld || shown == goal)
                return;
            shown = Motion.Spring(shown, goal, ref velocity, Response, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(shown, goal, velocity, 0.0012f))
                Settle();
            Place();
        }

        /// <summary>Once at rest only the page in view stays on, so the hidden one costs nothing.</summary>
        void Settle()
        {
            shown = goal;
            velocity = 0f;
            root.Cut(goal == 0f);
            top.Cut(goal == 1f);
            Place();
        }

        void Place()
        {
            ((RectTransform)top.transform).anchoredPosition = new Vector2((1f - shown) * Width, 0f);
            ((RectTransform)root.transform).anchoredPosition = new Vector2(-shown * Width * Parallax, 0f);
            Dress();
        }

        void Dress()
        {
            dim.alpha = shown * DimAmount;
            dim.gameObject.SetActive(top.gameObject.activeSelf && shown is > 0f and < 1f);
            edgeShadow.gameObject.SetActive(dim.gameObject.activeSelf);
            edgeShadow.anchoredPosition = new Vector2((1f - shown) * Width, 0f);
        }
    }
}
