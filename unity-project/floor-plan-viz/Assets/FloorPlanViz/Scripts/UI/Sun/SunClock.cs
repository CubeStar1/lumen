using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Sets the time and the day that a model is lit for, or lets the whole day pass by.</summary>
    public sealed class SunClock : MonoBehaviour
    {
        const float DaySeconds = 16f;
        const float Widest = 620f;
        const float Side = 16f;
        const float Height = 60f;
        const int MorningStart = 9 * 60;

        static readonly string[] MonthNames =
            { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playIcon;
        [SerializeField] TMP_Text timeText;
        [SerializeField] Button dayButton;
        [SerializeField] TMP_Text dayText;

        [Tooltip("What the button for the day does without on a phone.")]
        [SerializeField] GameObject[] dayIcons;
        [SerializeField] DayTrack track;
        [SerializeField] RectTransform knob;
        [SerializeField] GlassPanel lens;

        SunReport report;
        bool isPlaying;
        float parentWidth;

        /// <summary>The time has moved.</summary>
        public event Action Moved;

        /// <summary>The days there are to pick from are wanted, beside this button.</summary>
        public event Action<RectTransform> DaysRequested;

        public float Minute { get; private set; } = -1f;

        void Awake()
        {
            playButton.onClick.AddListener(() => Play(!isPlaying));
            dayButton.onClick.AddListener(() => DaysRequested?.Invoke((RectTransform)dayButton.transform));
            track.Picked += minute =>
            {
                Play(false);
                Go(minute);
            };
        }

        /// <param name="month">The month whose typical day it is, or null for today.</param>
        public void Show(SunReport shown, int? month)
        {
            var isFirst = report == null;
            report = shown;
            dayText.text = month is { } typical ? MonthName(typical)[..3] : "Today";
            track.Show(shown);
            if (isFirst)
                Minute = StartingTime(shown);
            Minute = Mathf.Clamp(Minute, shown.First, shown.Last);
            Place();
        }

        public void Close()
        {
            Play(false);
            report = null;
        }

        /// <summary>The time it is now, or a morning if it is dark.</summary>
        static float StartingTime(SunReport report)
        {
            var now = (float)DateTime.Now.TimeOfDay.TotalMinutes;
            return now > report.Sunrise && now < report.Sunset ? now : MorningStart;
        }

        public static string MonthName(int month) => MonthNames[month - 1];

        public static int MonthCount => MonthNames.Length;

        void Play(bool plays)
        {
            isPlaying = plays;
            playIcon.text = plays ? Icons.Pause : Icons.PlayArrow;
            if (plays && Minute >= report.Last - 1f)
                Go(report.First);
        }

        void OnDisable()
        {
            if (isPlaying)
                Play(false);
        }

        void Go(float minute)
        {
            Minute = Mathf.Clamp(minute, report.First, report.Last);
            Place();
            Moved?.Invoke();
        }

        void Place()
        {
            timeText.text = $"{SunStyle.Digits(Minute)} <size=60%><alpha=#99>{SunStyle.Half(Minute)}</size>";
            var share = Mathf.InverseLerp(report.First, report.Last, Minute);
            knob.anchorMin = knob.anchorMax = new Vector2(share, 0.5f);
            lens.Tint = SunStyle.SkyAt(report.At(Minute).Altitude);
        }

        void Update()
        {
            Fit();
            if (!isPlaying)
                return;
            Go(Minute + Mathf.Min(Time.unscaledDeltaTime, 0.1f) * (report.Last - report.First) / DaySeconds);
            if (Minute >= report.Last)
                Play(false);
        }

        /// <summary>As wide as the picture allows, with just words for the day on a phone.</summary>
        void Fit()
        {
            var width = ((RectTransform)transform.parent).rect.width;
            if (Mathf.Approximately(width, parentWidth))
                return;
            parentWidth = width;
            var isPhone = Format.IsPhoneWidth(width);
            foreach (var icon in dayIcons)
                icon.SetActive(!isPhone);
            ((RectTransform)transform).sizeDelta = new Vector2(Mathf.Min(Widest, width - 2f * Side), Height);
        }

        void OnEnable()
        {
            parentWidth = 0f;
            Fit();
        }
    }
}
