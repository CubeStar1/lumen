using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A page or overlay that fades in and out, optionally sliding a panel as it does.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class AppScreen : MonoBehaviour
    {
        const float ShowSeconds = 0.38f;
        const float HideSeconds = 0.2f;
        const float FadeShare = 0.55f;

        [SerializeField] RectTransform slidingPanel;
        [SerializeField] Vector2 slideFrom;
        [SerializeField] float scaleFrom = 1f;

        [Tooltip("What the screen's glass shows, if that is the screen it comes up over.")]
        [SerializeField] ScreenSnapshot behind;

        CanvasGroup group;
        Vector2 restingPosition;
        bool hasRestingPosition;
        float progress;

        public bool IsVisible { get; private set; }

        CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        public void SetVisible(bool visible)
        {
            if (visible == IsVisible && visible == gameObject.activeSelf)
                return;
            IsVisible = visible;
            Group.blocksRaycasts = visible && BlocksTouches;
            if (visible)
            {
                gameObject.SetActive(true);
                LookBehind();
            }
            Animate();
        }

        /// <summary>Shows or hides with no animation, for screens that something else moves.</summary>
        public void Cut(bool visible)
        {
            IsVisible = visible;
            progress = visible ? 1f : 0f;
            Group.blocksRaycasts = visible && BlocksTouches;
            gameObject.SetActive(visible);
            Animate();
        }

        /// <summary>Plays the entrance again on a screen that is already up.</summary>
        protected void Replay()
        {
            progress = 0f;
            SetVisible(true);
            LookBehind();
            Animate();
        }

        /// <summary>Has the screen beneath pictured, while there is nothing of this one to see yet.</summary>
        void LookBehind()
        {
            if (behind != null && progress == 0f)
                behind.Take();
        }

        protected virtual bool BlocksTouches => true;

        protected virtual void Update()
        {
            var goal = IsVisible ? 1f : 0f;
            if (progress == goal || IsVisible && behind != null && behind.IsTaking)
                return;
            progress = Mathf.MoveTowards(progress, goal, Time.unscaledDeltaTime / (IsVisible ? ShowSeconds : HideSeconds));
            Animate();
            if (progress == 0f)
                gameObject.SetActive(false);
        }

        void Animate()
        {
            var amount = IsVisible ? Motion.EaseOut(progress) : 1f - Motion.EaseIn(1f - progress);
            Group.alpha = Mathf.Clamp01((IsVisible ? Motion.EaseOut(progress / FadeShare) : progress));
            if (slidingPanel == null)
                return;
            if (!hasRestingPosition)
            {
                restingPosition = slidingPanel.anchoredPosition;
                hasRestingPosition = true;
            }
            slidingPanel.anchoredPosition = restingPosition + slideFrom * (1f - amount);
            slidingPanel.localScale = Vector3.one * Mathf.Lerp(scaleFrom, 1f, amount);
        }
    }
}
