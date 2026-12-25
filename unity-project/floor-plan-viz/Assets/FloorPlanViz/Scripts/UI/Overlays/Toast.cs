using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public enum ToastKind
    {
        Success,
        Error,
    }

    /// <summary>A short message banner at the top of the screen that hides itself. It can offer one thing to do about the message.</summary>
    public sealed class Toast : AppScreen
    {
        const float SecondsPerCharacter = 0.05f;
        const float MinSeconds = 2.5f;
        const float MaxSeconds = 7f;
        const float ActionSeconds = 6f;

        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] Button actionButton;
        [SerializeField] TMP_Text actionLabel;

        Action run;
        float hideAt;

        void Awake() => actionButton.onClick.AddListener(() =>
        {
            SetVisible(false);
            run?.Invoke();
        });

        public void Show(string message, ToastKind kind) => Show(message, kind, null, null);

        public void Show(string message, ToastKind kind, string action, Action onAction)
        {
            iconText.text = kind == ToastKind.Error ? Icons.Error : Icons.CheckCircle;
            iconText.color = kind == ToastKind.Error ? Theme.Red : Theme.Green;
            messageText.text = message;
            run = onAction;
            actionButton.gameObject.SetActive(onAction != null);
            actionLabel.text = action;
            var seconds = Mathf.Clamp(message.Length * SecondsPerCharacter, MinSeconds, MaxSeconds);
            hideAt = Time.unscaledTime + (onAction != null ? ActionSeconds : seconds);
            Replay();
        }

        protected override void Update()
        {
            base.Update();
            if (IsVisible && Time.unscaledTime > hideAt)
                SetVisible(false);
        }
    }
}
