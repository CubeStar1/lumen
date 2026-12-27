using System;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Asks on a plan's page which way the home lies: the compass around the model is turned by hand until it is right.</summary>
    public sealed class DirectionView : MonoBehaviour
    {
        [SerializeField] DirectionPanel panel;
        [SerializeField] TurnPad pad;
        [SerializeField] GameObject bar;
        [SerializeField] TMP_Text bearingText;
        [SerializeField] Button setButton;

        /// <summary>The door the bearing is read by, or null to go by the top of the drawing.</summary>
        public VastuEntrance Door { get; private set; }

        /// <summary>The compass has been turned.</summary>
        public event Action Turned;

        /// <summary>The bearing of the plan's top has been settled, going by this door.</summary>
        public event Action<float, VastuEntrance> Chosen;

        public event Action Cancelled;

        /// <summary>The device's own compass is to be used.</summary>
        public event Action CompassRequested;

        /// <summary>Another door is the main one. It is given back with <see cref="GoBy"/>.</summary>
        public event Action<RectTransform> DoorMenuRequested;

        public bool IsOpen => Report != null;

        /// <summary>What is known of the home's Vastu so far, or null while nothing is asked.</summary>
        public VastuReport Report { get; private set; }

        /// <summary>The bearing of the plan's top, as the compass is turned now.</summary>
        public float Top { get; private set; }

        void Awake()
        {
            pad.Turned += degrees =>
            {
                Top = Bearing.Normal(Top - degrees);
                ShowBearing();
                Turned?.Invoke();
            };
            setButton.onClick.AddListener(() => Chosen?.Invoke(Top, Door));
            panel.CancelRequested += () => Cancelled?.Invoke();
            panel.CompassRequested += () => CompassRequested?.Invoke();
            panel.DoorMenuRequested += button => DoorMenuRequested?.Invoke(button);
            ShowControls();
        }

        public void Open(VastuReport known)
        {
            Report = known;
            Top = known.Top ?? 0f;
            GoBy(known.Entrance);
            ShowControls();
        }

        /// <summary>Takes this door for the main one.</summary>
        public void GoBy(VastuEntrance entrance)
        {
            Door = entrance;
            panel.Show(Report, Door);
            ShowBearing();
        }

        /// <summary>Puts the question away; at once if <paramref name="cut"/>.</summary>
        public void Hide(bool cut)
        {
            Report = null;
            ShowControls();
            if (cut)
                panel.Cut(false);
            else
                panel.SetVisible(false);
        }

        void ShowControls()
        {
            pad.gameObject.SetActive(IsOpen);
            bar.SetActive(IsOpen);
        }

        void ShowBearing()
        {
            var facing = Bearing.Normal(Top + (Door?.Facing ?? 0f));
            bearingText.text = $"<b>{Mathf.RoundToInt(facing) % 360}°</b> <color=#{ColorUtility.ToHtmlStringRGB(Theme.SecondaryLabel)}>{Bearing.Name(facing)}</color>";
        }
    }
}
