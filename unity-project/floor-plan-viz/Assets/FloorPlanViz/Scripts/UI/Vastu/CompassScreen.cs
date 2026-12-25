using System;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Sensors;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Asks which way a home lies: by pointing the device out of its main door, or away from home by turning the dial. The plan is drawn with
    /// the main door at the top, so one bearing settles every room's.
    /// </summary>
    public sealed class CompassScreen : AppScreen
    {
        const float GoodAccuracy = 15f;
        const float UsableAccuracy = 30f;
        const float Smoothing = 9f;
        const float ShortScreen = 600f;
        const float ShortTop = 26f;
        const float TallTop = 56f;
        const float LargestDial = 400f;
        const float WidestButton = 420f;

        [SerializeField] RectTransform area;
        [SerializeField] RectTransform copy;
        [SerializeField] RectTransform dialArea;
        [SerializeField] RectTransform reading;
        [SerializeField] RectTransform actions;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] CompassDial dial;
        [SerializeField] PlanSketch sketch;
        [SerializeField] TurnPad pad;
        [SerializeField] TMP_Text bearingText;
        [SerializeField] TMP_Text signalText;
        [SerializeField] Button doorButton;
        [SerializeField] TMP_Text doorText;
        [SerializeField] Button setButton;
        [SerializeField] Button modeButton;
        [SerializeField] TMP_Text modeText;

        VastuReport report;
        BuildingGeometry geometry;
        VastuEntrance door;
        float heading;
        bool isLive;
        bool hasReading;
        Vector2 size;

        /// <summary>The bearing of the plan's top has been settled, going by this door.</summary>
        public event Action<float, VastuEntrance> Chosen;

        /// <summary>Another door is the main one. It is given back with <see cref="GoBy"/>.</summary>
        public event Action<RectTransform> DoorMenuRequested;

        float Facing => door?.Facing ?? 0f;

        void Awake()
        {
            closeButton.onClick.AddListener(() => SetVisible(false));
            setButton.onClick.AddListener(Choose);
            modeButton.onClick.AddListener(() => Listen(!isLive));
            doorButton.onClick.AddListener(() => DoorMenuRequested?.Invoke((RectTransform)doorButton.transform));
            pad.Turned += Turn;
        }

        void OnDisable() => CompassSensor.Stop();

        public void Open(VastuReport shown, BuildingGeometry plan)
        {
            (report, geometry) = (shown, plan);
            GoBy(report.Entrance);
            heading = Bearing.Normal((report.Top ?? 0f) + Facing);
            SetVisible(true);
            Listen(CompassSensor.IsAvailable);
        }

        /// <summary>Takes this door for the main one, turning the plan to have it at the top.</summary>
        public void GoBy(VastuEntrance entrance)
        {
            if (door != null && !isLive)
                heading = Bearing.Normal(heading - door.Facing + (entrance?.Facing ?? 0f));
            door = entrance;
            var level = geometry.Levels.FirstOrDefault(l => l.Index == door?.Level) ?? geometry.Levels.OrderBy(l => Mathf.Abs(l.Elevation)).First();
            sketch.Show(level.Rooms.Where(r => !r.Outdoor).ToList(), door);
            sketch.rectTransform.localEulerAngles = Vector3.forward * Facing;
            doorButton.gameObject.SetActive(report.Entrances.Count > 1);
            doorText.text = door?.Name ?? "";
            ShowHeading();
        }

        /// <summary>Follows the device's compass, or leaves the dial to the user's finger.</summary>
        void Listen(bool live)
        {
            isLive = live;
            hasReading = !live;
            if (live)
                CompassSensor.Start();
            else
                CompassSensor.Stop();
            var hasDoor = door != null;
            titleText.text = live ? (hasDoor ? "Stand at your main door" : "Stand in your home")
                : hasDoor ? "Which way does your main door face?" : "Which way is the top of the drawing?";
            hintText.text = live
                ? (hasDoor ? "Face out, hold this device flat and point it straight ahead." : "Hold this device flat, pointing the way the top of the drawing lies.")
                : "Turn the dial until it matches.";
            modeText.text = live ? "Not at home? Turn it by hand" : "Use the compass";
            modeButton.gameObject.SetActive(CompassSensor.IsAvailable);
            signalText.gameObject.SetActive(live);
            ShowHeading();
        }

        void Turn(float degrees)
        {
            if (isLive)
                Listen(false);
            heading = Bearing.Normal(heading - degrees);
            ShowHeading();
        }

        void Choose()
        {
            SetVisible(false);
            Chosen?.Invoke(Bearing.Normal(heading - Facing), door);
        }

        protected override void Update()
        {
            base.Update();
            if (area.rect.size != size)
                Arrange();
            if (!isLive || !IsVisible)
                return;
            if (CompassSensor.TryRead(out var measured, out var accuracy))
            {
                heading = hasReading ? Bearing.Normal(Mathf.LerpAngle(heading, measured, 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime))) : measured;
                hasReading = true;
                var (words, colour) = accuracy <= GoodAccuracy ? ("Good signal", Theme.Green)
                    : accuracy <= UsableAccuracy ? ("Fair signal. Keep away from metal.", Theme.Orange)
                    : ("Weak signal. Wave it in a figure of eight.", Theme.Red);
                signalText.text = words;
                signalText.color = Color.Lerp(colour, Color.white, 0.3f);
            }
            else
            {
                signalText.text = "Finding north…";
                signalText.color = Color.white.WithAlpha(0.6f);
            }
            ShowHeading();
        }

        void ShowHeading()
        {
            dial.Heading = heading;
            bearingText.text = hasReading ? Bearing.Spoken(heading) : "–";
            setButton.interactable = hasReading;
        }

        /// <summary>One above the other, or on a phone held sideways the dial beside the words.</summary>
        void Arrange()
        {
            size = area.rect.size;
            var isShort = size.y < ShortScreen && size.x > size.y;
            var wordsFrom = isShort ? 0.5f : 0f;
            copy.anchorMin = new Vector2(wordsFrom, 1f);
            copy.anchoredPosition = Vector2.down * (isShort ? ShortTop : TallTop);
            hintText.gameObject.SetActive(!isShort);
            reading.anchorMin = new Vector2(wordsFrom, 0f);
            actions.anchorMin = new Vector2(wordsFrom, 0f);
            var width = size.x * (1f - wordsFrom);
            actions.sizeDelta = new Vector2(Mathf.Min(WidestButton, width - 40f) - width, actions.sizeDelta.y);
            var space = size.y - (isShort ? 40f : copy.rect.height + reading.rect.height + actions.rect.height + 110f);
            var across = Mathf.Min(LargestDial, space, size.x * (isShort ? 0.5f : 1f) - 40f);
            dialArea.sizeDelta = Vector2.one * across;
            dialArea.anchorMin = dialArea.anchorMax = new Vector2(isShort ? 0.25f : 0.5f, 0.5f);
            var words = -copy.anchoredPosition.y + copy.rect.height;
            var rest = reading.anchoredPosition.y + reading.rect.height;
            dialArea.anchoredPosition = new Vector2(0f, isShort ? 0f : (rest - words) / 2f);
        }
    }
}
