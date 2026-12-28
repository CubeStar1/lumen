using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>An alert with two buttons: it asks for a line of text, such as a new name, or for a go-ahead, such as before deleting.</summary>
    public sealed class PromptDialog : AppScreen
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] TMP_InputField field;
        [SerializeField] Button cancelButton;
        [SerializeField] Button confirmButton;
        [SerializeField] TMP_Text confirmLabel;
        [SerializeField] Image confirmFill;

        Action<string> confirmed;

        bool WantsText => field.gameObject.activeSelf;

        string Value => field.text.Trim();

        void Awake()
        {
            field.shouldHideMobileInput = true;
            cancelButton.onClick.AddListener(() => SetVisible(false));
            confirmButton.onClick.AddListener(Confirm);
            field.onValueChanged.AddListener(_ => Refresh());
        }

        public void Ask(string title, string value, string confirm, Action<string> onConfirm)
        {
            Open(title, "", confirm, isWarning: false, onConfirm);
            field.gameObject.SetActive(true);
            field.text = value;
            Refresh();
            field.ActivateInputField();
        }

        public void Warn(string title, string message, string confirm, Action onConfirm)
        {
            Open(title, message, confirm, isWarning: true, _ => onConfirm());
            field.gameObject.SetActive(false);
            Refresh();
        }

        void Open(string title, string message, string confirm, bool isWarning, Action<string> onConfirm)
        {
            titleText.text = title;
            messageText.text = message;
            messageText.gameObject.SetActive(message.Length > 0);
            confirmLabel.text = confirm;
            confirmLabel.color = isWarning ? Theme.Red : Color.white;
            confirmFill.color = isWarning ? Theme.Shade : Theme.Accent;
            confirmed = onConfirm;
            SetVisible(true);
        }

        void Refresh() => confirmButton.interactable = !WantsText || Value.Length > 0;

        void Confirm()
        {
            if (!confirmButton.interactable)
                return;
            SetVisible(false);
            confirmed?.Invoke(Value);
        }
    }
}
