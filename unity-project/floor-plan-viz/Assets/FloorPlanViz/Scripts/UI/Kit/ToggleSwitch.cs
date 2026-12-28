using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>An iOS switch.</summary>
    public sealed class ToggleSwitch : MonoBehaviour
    {
        const float SlideSeconds = 0.18f;

        [SerializeField] Button button;
        [SerializeField] Image track;
        [SerializeField] RectTransform knob;
        [SerializeField] float travel;

        bool isOn;
        float place;

        public event Action<bool> Changed;

        /// <summary>Which way the switch is. Setting it tells nobody.</summary>
        public bool IsOn
        {
            get => isOn;
            set
            {
                isOn = value;
                if (!isActiveAndEnabled)
                    Slide(value ? 1f : 0f);
            }
        }

        void Awake() => button.onClick.AddListener(() =>
        {
            IsOn = !isOn;
            Changed?.Invoke(isOn);
        });

        void OnEnable() => Slide(isOn ? 1f : 0f);

        void Update()
        {
            var goal = isOn ? 1f : 0f;
            if (place != goal)
                Slide(Mathf.MoveTowards(place, goal, Time.unscaledDeltaTime / SlideSeconds));
        }

        void Slide(float to)
        {
            place = to;
            var eased = Mathf.SmoothStep(0f, 1f, to);
            knob.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, eased), 0f);
            track.color = Color.Lerp(Theme.Shade, Theme.Green, eased);
        }
    }
}
