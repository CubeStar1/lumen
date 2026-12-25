using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>An alert that asks a question with two answers.</summary>
    public sealed class ConfirmDialog : AppScreen
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] Button cancelButton;
        [SerializeField] TMP_Text cancelLabel;
        [SerializeField] Button confirmButton;
        [SerializeField] TMP_Text confirmLabel;

        Action confirmed;

        void Awake()
        {
            cancelButton.onClick.AddListener(() => SetVisible(false));
            confirmButton.onClick.AddListener(() =>
            {
                SetVisible(false);
                confirmed?.Invoke();
            });
        }

        public void Show(string title, string detail, string cancel, string confirm, Action onConfirm)
        {
            titleText.text = title;
            detailText.text = detail;
            cancelLabel.text = cancel;
            confirmLabel.text = confirm;
            confirmed = onConfirm;
            SetVisible(true);
        }
    }
}
