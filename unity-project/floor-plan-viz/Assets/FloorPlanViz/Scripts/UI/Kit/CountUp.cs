using System;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Runs a figure up or down to its new value.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class CountUp : MonoBehaviour
    {
        const float Seconds = 0.7f;

        TMP_Text label;
        Func<float, string> format;
        float from;
        float to;
        float time = 1f;

        public void Show(float value, Func<float, string> text)
        {
            if (label == null)
                label = GetComponent<TMP_Text>();
            from = Mathf.Lerp(from, to, Motion.EaseOut(time));
            to = value;
            format = text;
            time = Mathf.Approximately(from, to) ? 1f : 0f;
            Apply();
        }

        void Update()
        {
            if (time >= 1f || format == null)
                return;
            time = Mathf.Min(1f, time + Time.unscaledDeltaTime / Seconds);
            Apply();
        }

        void Apply()
        {
            var text = format(Mathf.Lerp(from, to, Motion.EaseOut(time)));
            if (label.text != text)
                label.text = text;
        }
    }
}
