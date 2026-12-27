using System;
using FloorPlanViz.Data;
using FloorPlanViz.Sensors;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The question of which way the home lies, beside the model whose compass answers it.</summary>
    public sealed class DirectionPanel : AppScreen
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button doorButton;
        [SerializeField] TMP_Text doorText;
        [SerializeField] Button compassButton;
        [SerializeField] Button cancelButton;

        public event Action CompassRequested;
        public event Action CancelRequested;
        public event Action<RectTransform> DoorMenuRequested;

        void Awake()
        {
            doorButton.onClick.AddListener(() => DoorMenuRequested?.Invoke((RectTransform)doorButton.transform));
            compassButton.onClick.AddListener(() => CompassRequested?.Invoke());
            cancelButton.onClick.AddListener(() => CancelRequested?.Invoke());
        }

        public void Show(VastuReport report, VastuEntrance door)
        {
            titleText.text = door == null ? "Which way is the top of the drawing?" : "Which way does your main door face?";
            doorButton.gameObject.SetActive(report.Entrances.Count > 1);
            doorText.text = door?.Name ?? "";
            compassButton.gameObject.SetActive(CompassSensor.IsAvailable);
            cancelButton.gameObject.SetActive(report.Top != null);
            SetVisible(true);
        }
    }
}
