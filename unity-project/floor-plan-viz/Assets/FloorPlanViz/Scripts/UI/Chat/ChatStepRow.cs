using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>One thing the assistant did, or is doing, on the way to its answer.</summary>
    public sealed class ChatStepRow : MonoBehaviour
    {
        const float Faded = 0.7f;

        [SerializeField] GameObject spinner;
        [SerializeField] TMP_Text mark;
        [SerializeField] TMP_Text titleText;

        public void Bind(string title, StepState state)
        {
            var isRunning = state == StepState.Running;
            spinner.SetActive(isRunning);
            mark.gameObject.SetActive(!isRunning);
            mark.text = state == StepState.Failed ? Icons.Close : Icons.CheckCircle;
            mark.color = state == StepState.Failed ? Theme.SecondaryLabel : Theme.Green;
            titleText.text = title;
            titleText.alpha = isRunning ? 1f : Faded;
        }
    }
}
