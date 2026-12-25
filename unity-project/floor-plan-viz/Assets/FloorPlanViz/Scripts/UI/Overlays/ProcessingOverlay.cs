using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A small centred card with a spinner for short waits. It stays out of sight if the work finishes almost at once.</summary>
    public sealed class ProcessingOverlay : AppScreen, IWorkDisplay
    {
        const float Patience = 0.35f;

        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text stageText;
        [SerializeField] Button cancelButton;
        [SerializeField] CanvasGroup content;

        float shownAt;

        public event Action Cancelled;

        void Awake() => cancelButton.onClick.AddListener(() => Cancelled?.Invoke());

        public void Begin(string title, string[] stages)
        {
            titleText.text = title;
            Report(new WorkProgress(stages is { Length: > 0 } ? stages[0] : ""));
            shownAt = Time.unscaledTime + Patience;
            content.alpha = 0f;
            SetVisible(true);
        }

        public void Report(WorkProgress progress)
        {
            stageText.text = progress.Stage;
            stageText.gameObject.SetActive(!string.IsNullOrEmpty(progress.Stage));
        }

        public void Close() => SetVisible(false);

        protected override void Update()
        {
            base.Update();
            content.alpha = Mathf.MoveTowards(content.alpha, Time.unscaledTime > shownAt ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        }
    }
}
