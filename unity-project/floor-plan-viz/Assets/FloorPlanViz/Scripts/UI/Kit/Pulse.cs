using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Breathes a placeholder in and out while the real content loads.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Pulse : MonoBehaviour
    {
        const float Seconds = 1.3f;
        const float Faintest = 0.45f;

        CanvasGroup group;

        void Awake() => group = GetComponent<CanvasGroup>();

        void Update() => group.alpha = Mathf.Lerp(1f, Faintest, 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Seconds * 2f * Mathf.PI));
    }
}
