using System;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Asks on a plan's page which way the home lies: the compass around the model is turned by hand, or to one of the eight directions, until
    /// it is right.
    /// </summary>
    public sealed class DirectionView : MonoBehaviour
    {
        const float TurnResponse = 0.5f;

        [SerializeField] DirectionPanel panel;
        [SerializeField] TurnPad pad;
        [SerializeField] GameObject bar;
        [SerializeField] TMP_Text bearingText;
        [SerializeField] Button setButton;

        [Tooltip("The handle on the ring and the words over it.")]
        [SerializeField] RectTransform handle;

        [Tooltip("What names the main door on the model.")]
        [SerializeField] RectTransform doorTag;

        /// <summary>How far the compass still has to turn by itself.</summary>
        float left;
        float speed;
        string reason;

        /// <summary>The door the bearing is read by, or null to go by the top of the drawing.</summary>
        public VastuEntrance Door { get; private set; }

        /// <summary>The compass has been turned.</summary>
        public event Action Turned;

        /// <summary>Another door is gone by.</summary>
        public event Action DoorChanged;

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

        float Facing => Bearing.Normal(Top + (Door?.Facing ?? 0f));

        void Awake()
        {
            pad.Turned += degrees =>
            {
                left = speed = 0f;
                Turn(-degrees);
            };
            setButton.onClick.AddListener(() => Chosen?.Invoke(Bearing.Normal(Top + left), Door));
            panel.WayPicked += way => left = Mathf.DeltaAngle(Facing, way * Bearing.Sector);
            panel.CancelRequested += () => Cancelled?.Invoke();
            panel.CompassRequested += () => CompassRequested?.Invoke();
            panel.DoorMenuRequested += button => DoorMenuRequested?.Invoke(button);
            ShowControls();
        }

        /// <param name="why">What the answer is good for.</param>
        public void Open(VastuReport known, string why)
        {
            (Report, reason) = (known, why);
            (Top, left, speed) = (known.Top ?? 0f, 0f, 0f);
            GoBy(known.Entrance);
            ShowControls();
        }

        /// <summary>Takes this door for the main one.</summary>
        public void GoBy(VastuEntrance entrance)
        {
            Door = entrance;
            panel.Show(Report, Door, reason);
            ShowBearing();
            DoorChanged?.Invoke();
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

        /// <summary>Puts the handle and the name of the door where the model has them, as points of the screen, or away without one.</summary>
        public void PlaceMarks(Vector3? ring, Vector3? door)
        {
            Place(handle, ring);
            Place(doorTag, Door == null ? null : door);
        }

        static void Place(RectTransform mark, Vector3? at)
        {
            if (mark.gameObject.activeSelf != (at != null))
                mark.gameObject.SetActive(at != null);
            if (at is { } point)
                mark.position = point;
        }

        void Update()
        {
            if (!IsOpen || left == 0f)
                return;
            var before = left;
            left = Motion.Spring(left, 0f, ref speed, TurnResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(left, 0f, speed, 0.05f))
                left = speed = 0f;
            Turn(before - left);
        }

        void Turn(float degrees)
        {
            Top = Bearing.Normal(Top + degrees);
            ShowBearing();
            Turned?.Invoke();
        }

        void ShowControls()
        {
            pad.gameObject.SetActive(IsOpen);
            bar.SetActive(IsOpen);
            if (!IsOpen)
                PlaceMarks(null, null);
        }

        void ShowBearing()
        {
            bearingText.text = VastuStyle.Reading(Facing);
            panel.Mark(Facing);
        }
    }
}
