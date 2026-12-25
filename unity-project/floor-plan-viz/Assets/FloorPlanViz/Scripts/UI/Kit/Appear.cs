using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Fades an element in with a slight rise in size, each one in a list a beat after the last.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class Appear : MonoBehaviour
    {
        const float Seconds = 0.4f;
        const float Stagger = 0.035f;
        const int MaxStagger = 10;
        const float StartScale = 0.965f;

        CanvasGroup group;
        float time;

        public static void Play(GameObject target, int index = 0)
        {
            var appear = target.TryGetComponent<Appear>(out var existing) ? existing : target.AddComponent<Appear>();
            appear.group = target.GetComponent<CanvasGroup>();
            appear.time = -Mathf.Min(index, MaxStagger) * Stagger;
            appear.enabled = true;
            appear.Apply();
        }

        void Update()
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            Apply();
            enabled = time < Seconds;
        }

        void Apply()
        {
            var amount = Motion.EaseOut(time / Seconds);
            group.alpha = amount;
            transform.localScale = Vector3.one * Mathf.Lerp(StartScale, 1f, amount);
        }
    }
}
