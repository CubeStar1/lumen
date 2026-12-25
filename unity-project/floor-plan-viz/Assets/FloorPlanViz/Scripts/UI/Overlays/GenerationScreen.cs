using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The words over the 3D scene while a plan is made: what is happening, how far along it is, and the finished plan's name.</summary>
    public sealed class GenerationScreen : AppScreen, IWorkDisplay
    {
        const float SecondsPerStage = 9f;
        const float StageFade = 5f;
        const float CreepSeconds = 26f;
        const float CreepLimit = 0.88f;
        const float BarResponse = 0.9f;
        const float LineRise = 8f;

        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text stageText;
        [SerializeField] TMP_Text elapsedText;
        [SerializeField] RectTransform barFill;
        [SerializeField] CanvasGroup working;
        [SerializeField] CanvasGroup ready;
        [SerializeField] TMP_Text readyTitle;
        [SerializeField] TMP_Text readyDetail;
        [SerializeField] Button cancelButton;

        string[] stages = Array.Empty<string>();
        WorkProgress reported;
        string shownStage;
        float stageAlpha;
        float startedAt;
        float stepStartedAt;
        float bar;
        float barSpeed;
        bool isReady;

        public event Action Cancelled;

        void Awake() => cancelButton.onClick.AddListener(() => Cancelled?.Invoke());

        public void Begin(string title, string[] workStages)
        {
            titleText.text = title;
            stages = workStages ?? Array.Empty<string>();
            reported = default;
            shownStage = null;
            stageAlpha = 0f;
            startedAt = stepStartedAt = Time.unscaledTime;
            bar = barSpeed = 0f;
            isReady = false;
            working.alpha = 1f;
            ready.alpha = 0f;
            working.blocksRaycasts = true;
            SetVisible(true);
        }

        public void Report(WorkProgress progress)
        {
            if (progress.Share != reported.Share || progress.Stage != reported.Stage)
                stepStartedAt = Time.unscaledTime;
            reported = progress;
        }

        /// <summary>Swaps the progress for the finished plan's name as the model builds itself.</summary>
        public void ShowReady(string title, string detail)
        {
            readyTitle.text = title;
            readyDetail.text = detail;
            isReady = true;
            working.blocksRaycasts = false;
        }

        /// <summary>The screen stays up after the work is done, for the model's entrance; whoever shows that hides it.</summary>
        public void Close() => SetVisible(false);

        protected override void Update()
        {
            base.Update();
            var now = Time.unscaledTime;
            var elapsed = now - startedAt;
            var step = Mathf.Min((int)(elapsed / SecondsPerStage), stages.Length - 1);
            ShowStage(reported.Stage ?? (step >= 0 ? stages[step] : ""));

            var share = reported.Share ?? (stages.Length > 0 ? step / (float)stages.Length : 0f);
            var creep = (1f - share) * CreepLimit * (1f - Mathf.Exp(-(now - stepStartedAt) / CreepSeconds));
            bar = Motion.Spring(bar, isReady ? 1f : share + creep, ref barSpeed, BarResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            barFill.anchorMax = new Vector2(Mathf.Clamp01(bar), 1f);

            var seconds = elapsed < 3f ? "" : $"{elapsed:0} s";
            if (elapsedText.text != seconds)
                elapsedText.text = seconds;

            var fade = Time.unscaledDeltaTime * 2.2f;
            working.alpha = Mathf.MoveTowards(working.alpha, isReady ? 0f : 1f, fade * 1.6f);
            ready.alpha = Mathf.MoveTowards(ready.alpha, isReady && working.alpha < 0.3f ? 1f : 0f, fade);
        }

        /// <summary>Lifts the old line out and the new one in.</summary>
        void ShowStage(string stage)
        {
            if (stage != shownStage)
            {
                stageAlpha -= Time.unscaledDeltaTime * StageFade;
                if (stageAlpha <= 0f)
                    stageText.text = shownStage = stage;
            }
            else if (stageAlpha < 1f)
                stageAlpha += Time.unscaledDeltaTime * StageFade;
            else
                return;
            stageAlpha = Mathf.Clamp01(stageAlpha);
            stageText.alpha = stageAlpha;
            var isLeaving = stage != shownStage;
            stageText.rectTransform.anchoredPosition = new Vector2(0f, (1f - stageAlpha) * (isLeaving ? LineRise : -LineRise));
        }
    }
}
