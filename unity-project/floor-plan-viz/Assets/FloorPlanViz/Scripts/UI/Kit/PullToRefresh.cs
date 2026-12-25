using System;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Pulling a page down past its top and letting go asks for fresh content. The page rests below a spinner until it arrives.</summary>
    [RequireComponent(typeof(MomentumScroll))]
    public sealed class PullToRefresh : MonoBehaviour
    {
        const float Threshold = 64f;
        const float RestingGap = 52f;

        /// <summary>The spinner stays at least this long, so a quick answer doesn't make it flicker.</summary>
        const float MinSeconds = 0.6f;

        [SerializeField] MomentumScroll scroll;
        [SerializeField] CanvasGroup spinner;

        float startedAt;
        bool isFinished = true;

        public event Action Requested;

        void Awake() => scroll.Released += OnReleased;

        void OnDisable() => scroll.TopInset = 0f;

        /// <summary>Lets the page back up now that its content has arrived.</summary>
        public void Finish() => isFinished = true;

        void OnReleased(float pulled)
        {
            if (pulled < Threshold || scroll.TopInset > 0f)
                return;
            startedAt = Time.unscaledTime;
            isFinished = false;
            scroll.TopInset = RestingGap;
            Requested?.Invoke();
        }

        void LateUpdate()
        {
            if (isFinished && scroll.TopInset > 0f && Time.unscaledTime - startedAt > MinSeconds)
                scroll.TopInset = 0f;
            var alpha = Mathf.Clamp01(-scroll.content.anchoredPosition.y / RestingGap);
            if (spinner.alpha != alpha)
                spinner.alpha = alpha;
        }
    }
}
