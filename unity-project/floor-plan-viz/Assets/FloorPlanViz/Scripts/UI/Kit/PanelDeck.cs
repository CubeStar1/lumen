using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Panels that lie on one sheet of glass. As they are see-through, those that others have come up over fade out, and back in as the others
    /// leave.
    /// </summary>
    public sealed class PanelDeck : MonoBehaviour
    {
        [Tooltip("From the lowest to the highest. Each holds one panel.")]
        [SerializeField] CanvasGroup[] layers;

        [Tooltip("The first layer that covers the page's header too.")]
        [SerializeField] int coversFrom;

        [SerializeField] CanvasGroup header;

        CanvasGroup[] panels;

        void Awake()
        {
            panels = new CanvasGroup[layers.Length];
            for (var i = 0; i < layers.Length; i++)
                panels[i] = layers[i].transform.GetChild(0).GetComponent<CanvasGroup>();
        }

        void LateUpdate()
        {
            var above = 0f;
            for (var i = layers.Length - 1; i >= 0; i--)
            {
                Show(layers[i], above);
                if (panels[i] != null && panels[i].gameObject.activeSelf)
                    above = Mathf.Max(above, panels[i].alpha);
                if (i == coversFrom)
                    Show(header, above);
            }
        }

        /// <summary>What is below is gone by the time that what is above is half there, so their words don't mix.</summary>
        static void Show(CanvasGroup group, float above)
        {
            var alpha = 1f - Mathf.Clamp01(above * 2f);
            if (group.alpha == alpha)
                return;
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
        }
    }
}
