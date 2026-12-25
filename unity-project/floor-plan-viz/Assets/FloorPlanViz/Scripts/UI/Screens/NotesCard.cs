using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What the model had to say about a plan, folded away under one line until it is wanted.</summary>
    public sealed class NotesCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] RectTransform chevron;
        [SerializeField] GameObject body;
        [SerializeField] TMP_Text notesText;

        void Awake() => button.onClick.AddListener(() => SetOpen(!body.activeSelf));

        public void Show(PlanResponse plan)
        {
            var warnings = Present(plan.Warnings);
            var lines = warnings.Concat(Present(PlanJson.Notes(plan))).ToList();
            gameObject.SetActive(lines.Count > 0);
            iconText.text = warnings.Count > 0 ? Icons.Warning : Icons.Info;
            iconText.color = warnings.Count > 0 ? Theme.Orange : Theme.SecondaryLabel;
            titleText.text = warnings.Count switch
            {
                0 => "Notes from the model",
                1 => "1 thing to check",
                _ => $"{warnings.Count} things to check",
            };
            notesText.text = string.Join("\n\n", lines);
            SetOpen(false);
        }

        static List<string> Present(IEnumerable<string> lines) => lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

        void SetOpen(bool open)
        {
            body.SetActive(open);
            chevron.localRotation = Quaternion.Euler(0f, 0f, open ? 180f : 0f);
        }
    }
}
