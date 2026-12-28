using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The controls over the top of the picture: back, how the plan is drawn, and on to AR.</summary>
    public sealed class StageBar : MonoBehaviour
    {
        const float Side = 16f;
        const float Narrow = 500f;
        const float WideButton = 136f;
        const float NarrowButton = 76f;
        const float BackButton = 44f;
        const float Picker = 234f;
        const float NarrowPicker = 218f;
        const float Gap = 8f;

        [SerializeField] Button backButton;
        [SerializeField] SegmentedControl viewPicker;
        [SerializeField] Button arButton;
        [SerializeField] TMP_Text arText;

        public event Action BackRequested;
        public event Action ArRequested;

        public SegmentedControl ViewPicker => viewPicker;

        /// <summary>How far in from the edge the space beside the AR button starts.</summary>
        public float Beside => Side + ((RectTransform)arButton.transform).sizeDelta.x + Gap;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            arButton.onClick.AddListener(() => ArRequested?.Invoke());
        }

        /// <summary>Fits the controls to the width of the picture. In a narrow one the AR button is short, and the picker sits in the middle of what is left.</summary>
        /// <param name="hasEye">Whether the eye is up here too, beside the AR button.</param>
        public void Arrange(bool hasEye)
        {
            var isNarrow = ((RectTransform)transform).rect.width < Narrow;
            var button = isNarrow ? NarrowButton : WideButton;
            arText.text = isNarrow ? "AR" : "View in AR";
            ((RectTransform)arButton.transform).sizeDelta = new Vector2(button, BackButton);
            var picker = (RectTransform)viewPicker.transform;
            picker.sizeDelta = new Vector2(isNarrow ? NarrowPicker : Picker, BackButton);
            picker.anchoredPosition = new Vector2(isNarrow || hasEye ? (BackButton - button - (hasEye ? BackButton + Gap : 0f)) / 2f : 0f, 0f);
        }
    }
}
