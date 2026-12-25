using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What a page says in the middle when it has nothing to list, with two things to do about it.</summary>
    public sealed class MessagePanel : MonoBehaviour
    {
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] Button primaryButton;
        [SerializeField] TMP_Text primaryLabel;
        [SerializeField] Button secondaryButton;
        [SerializeField] TMP_Text secondaryLabel;

        Action primary;
        Action secondary;

        public bool IsShown => gameObject.activeSelf;

        void Awake()
        {
            primaryButton.onClick.AddListener(() => primary());
            secondaryButton.onClick.AddListener(() => secondary());
        }

        public RectTransform PrimaryButton => (RectTransform)primaryButton.transform;

        public void Show(string icon, string title, string detail, (string label, Action run) first, (string label, Action run) second)
        {
            iconText.text = icon;
            titleText.text = title;
            detailText.text = detail;
            (primaryLabel.text, primary) = first;
            (secondaryLabel.text, secondary) = second;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
