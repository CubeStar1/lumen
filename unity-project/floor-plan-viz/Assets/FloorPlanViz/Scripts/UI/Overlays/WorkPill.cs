using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A line over the model that says a change to it is being worked out, with a way to stop. The page stays in view.</summary>
    public sealed class WorkPill : AppScreen, IWorkDisplay
    {
        const float SecondsPerStage = 9f;

        [SerializeField] TMP_Text stageText;
        [SerializeField] Button cancelButton;

        string[] stages;
        float startedAt;

        public event Action Cancelled;

        void Awake() => cancelButton.onClick.AddListener(() => Cancelled?.Invoke());

        public void Begin(string title, string[] workStages)
        {
            stages = workStages is { Length: > 0 } ? workStages : new[] { title };
            startedAt = Time.unscaledTime;
            stageText.text = stages[0];
            SetVisible(true);
        }

        public void Report(WorkProgress progress)
        {
        }

        public void Close() => SetVisible(false);

        protected override void Update()
        {
            base.Update();
            var stage = stages[Mathf.Min((int)((Time.unscaledTime - startedAt) / SecondsPerStage), stages.Length - 1)];
            if (stageText.text != stage)
                stageText.text = stage;
        }
    }
}
