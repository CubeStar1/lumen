using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Fades a navigation bar title in once the page's large title has scrolled away.</summary>
    public sealed class ScrollFadeIn : MonoBehaviour
    {
        [SerializeField] MomentumScroll scroll;
        [SerializeField] CanvasGroup target;
        [SerializeField] float threshold = 36f;
        [SerializeField] float range = 16f;

        void LateUpdate()
        {
            var alpha = Mathf.Clamp01((scroll.content.anchoredPosition.y - threshold) / range);
            if (target.alpha != alpha)
                target.alpha = alpha;
        }
    }
}
