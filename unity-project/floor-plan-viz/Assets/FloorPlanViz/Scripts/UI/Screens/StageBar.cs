using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The controls over the top of the picture: back, how the plan is drawn, and on to AR.</summary>
    public sealed class StageBar : MonoBehaviour
    {
        const float Narrow = 480f;
        const float WideButton = 136f;
        const float NarrowButton = 76f;
        const float BackButton = 44f;
        const float Picker = 234f;
        const float NarrowPicker = 218f;

        [SerializeField] Button backButton;
        [SerializeField] SegmentedControl viewPicker;
        [SerializeField] Button arButton;
        [SerializeField] TMP_Text arText;

        float width;

        public event Action BackRequested;
        public event Action ArRequested;

        public SegmentedControl ViewPicker => viewPicker;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            arButton.onClick.AddListener(() => ArRequested?.Invoke());
        }

        /// <summary>On a phone the AR button is short, and the picker sits in the middle of what is left.</summary>
        void Update()
        {
            var room = ((RectTransform)transform).rect.width;
            if (Mathf.Approximately(room, width))
                return;
            width = room;
            var isNarrow = room < Narrow;
            var button = isNarrow ? NarrowButton : WideButton;
            arText.text = isNarrow ? "AR" : "View in AR";
            ((RectTransform)arButton.transform).sizeDelta = new Vector2(button, BackButton);
            ((RectTransform)viewPicker.transform).sizeDelta = new Vector2(isNarrow ? NarrowPicker : Picker, BackButton);
            ((RectTransform)viewPicker.transform).anchoredPosition = new Vector2(isNarrow ? (BackButton - button) / 2f : 0f, 0f);
        }
    }
}
