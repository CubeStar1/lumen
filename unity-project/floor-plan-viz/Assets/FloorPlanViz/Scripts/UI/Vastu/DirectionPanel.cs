using System;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Sensors;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The question of which way the home lies, with the eight directions to answer it by, beside the model whose compass turns to them.</summary>
    public sealed class DirectionPanel : AppScreen
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text reasonText;

        [Tooltip("One for each direction, clockwise from north.")]
        [SerializeField] Button[] ways;
        [SerializeField] Button doorButton;
        [SerializeField] TMP_Text doorText;
        [SerializeField] Button compassButton;
        [SerializeField] Button cancelButton;

        public event Action CompassRequested;
        public event Action CancelRequested;
        public event Action<RectTransform> DoorMenuRequested;

        /// <summary>One of the eight directions has been picked, counted clockwise from north.</summary>
        public event Action<int> WayPicked;

        void Awake()
        {
            for (var i = 0; i < ways.Length; i++)
            {
                var way = i;
                ways[i].onClick.AddListener(() => WayPicked?.Invoke(way));
            }
            doorButton.onClick.AddListener(() => DoorMenuRequested?.Invoke((RectTransform)doorText.transform));
            compassButton.onClick.AddListener(() => CompassRequested?.Invoke());
            cancelButton.onClick.AddListener(() => CancelRequested?.Invoke());
        }

        /// <param name="reason">What the answer is good for.</param>
        public void Show(VastuReport report, VastuEntrance door, string reason)
        {
            titleText.text = door == null ? "Which way is the top of the drawing?" : "Which way does your main door face?";
            reasonText.text = reason;
            doorButton.gameObject.SetActive(report.Entrances.Count > 1);
            doorText.text = door?.Name ?? "";
            compassButton.gameObject.SetActive(CompassSensor.IsAvailable);
            cancelButton.gameObject.SetActive(report.Top != null);
            SetVisible(true);
        }

        /// <summary>Marks the direction that a bearing is closest to.</summary>
        public void Mark(float bearing)
        {
            var closest = Bearing.SectorOf(bearing);
            for (var i = 0; i < ways.Length; i++)
            {
                var isClosest = i == closest;
                ways[i].targetGraphic.color = isClosest ? Theme.Accent : Theme.Card;
                ways[i].GetComponentInChildren<TMP_Text>().color = isClosest ? Color.white : Theme.Label;
            }
        }
    }
}
