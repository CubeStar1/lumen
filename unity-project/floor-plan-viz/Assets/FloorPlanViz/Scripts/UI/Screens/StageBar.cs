using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The controls over the top of the picture: back, with the plan's name and what can be done with it, how the plan is drawn or a photo is
    /// taken, and on to AR.
    /// </summary>
    public sealed class StageBar : MonoBehaviour
    {
        const float Side = 16f;
        const float Narrow = 500f;
        const float WideButton = 136f;
        const float NarrowButton = 76f;
        const float Control = 44f;
        const float Picker = 234f;
        const float NarrowPicker = 218f;
        const float Gap = 8f;

        /// <summary>What there is in the pill beside the name, and the widest it gets.</summary>
        const float AroundName = 92f;
        const float WidestPill = 300f;

        [SerializeField] RectTransform pill;
        [SerializeField] Button backButton;
        [SerializeField] GameObject divider;
        [SerializeField] Button nameButton;
        [SerializeField] TMP_Text nameText;
        [SerializeField] GameObject nameArrow;
        [SerializeField] SegmentedControl viewPicker;
        [SerializeField] SegmentedControl modePicker;
        [SerializeField] Button arButton;
        [SerializeField] TMP_Text arText;

        [Tooltip("What takes the AR button's place while in AR, to go back to the picture of the model.")]
        [SerializeField] Button modelButton;
        [SerializeField] TMP_Text modelText;

        bool hasEye;
        bool isInAr;

        public event Action BackRequested;

        /// <summary>Into AR is wanted, or out of it.</summary>
        public event Action ArRequested;

        /// <summary>What can be done with the plan is wanted, beside its name.</summary>
        public event Action<RectTransform> MenuRequested;

        public SegmentedControl ViewPicker => viewPicker;

        /// <summary>How far in from the edge the space beside the AR button starts.</summary>
        public float Beside => Side + ((RectTransform)arButton.transform).sizeDelta.x + Gap;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            nameButton.onClick.AddListener(() => MenuRequested?.Invoke(pill));
            foreach (var button in new[] { arButton, modelButton })
                button.onClick.AddListener(() => ArRequested?.Invoke());
        }

        /// <summary>Whether the page is over the camera's view of the room.</summary>
        public bool IsInAr
        {
            set
            {
                isInAr = value;
                arButton.gameObject.SetActive(!isInAr);
                modelButton.gameObject.SetActive(isInAr);
                Arrange(hasEye);
            }
        }

        /// <param name="hasMenu">Whether there is anything to be done with the plan yet.</param>
        public void SetPlan(string name, bool hasMenu)
        {
            nameText.text = name;
            nameArrow.SetActive(hasMenu);
            nameButton.interactable = hasMenu;
            Arrange(hasEye);
        }

        /// <summary>
        /// Fits the controls to the width of the picture. A narrow one has a short AR button and no name, and the picker sits in the middle of
        /// what is left.
        /// </summary>
        /// <param name="eye">Whether the eye is up here too, beside the AR button.</param>
        public void Arrange(bool eye)
        {
            hasEye = eye;
            var width = ((RectTransform)transform).rect.width;
            var isNarrow = width < Narrow;
            var button = isNarrow ? NarrowButton : WideButton;
            arText.text = isNarrow ? "AR" : "View in AR";
            modelText.text = isNarrow ? "3D" : "View in 3D";
            foreach (var end in new[] { arButton, modelButton })
                ((RectTransform)end.transform).sizeDelta = new Vector2(button, Control);

            var size = new Vector2(isNarrow ? NarrowPicker : Picker, Control);
            var right = Side + button + (hasEye ? Control + Gap : 0f);
            divider.SetActive(!isNarrow);
            nameButton.gameObject.SetActive(!isNarrow);
            var room = Mathf.Min(WidestPill, width - right - size.x - Side - 2f * Gap);
            var left = isNarrow ? Control : Mathf.Clamp(nameText.preferredWidth + AroundName, Control, room);
            pill.sizeDelta = new Vector2(left, Control);
            foreach (var picker in new[] { viewPicker, modePicker })
            {
                var rect = (RectTransform)picker.transform;
                (rect.sizeDelta, rect.anchoredPosition) = (size, new Vector2((Side + left - right) / 2f, 0f));
            }
        }
    }
}
