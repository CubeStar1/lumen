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
        const float Height = 132f;
        const float PhoneHeight = 104f;
        const int June = 6;
        const int December = 12;
        const int MorningStart = 9 * 60;

        static readonly string[] MonthNames =
            { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playIcon;
        [SerializeField] TMP_Text timeText;
        [SerializeField] SegmentedControl days;
        [SerializeField] Button monthsButton;
        [SerializeField] DayTrack track;
        [SerializeField] RectTransform knob;
        [SerializeField] GlassPanel lens;
        [SerializeField] GameObject ends;
        [SerializeField] TMP_Text sunriseText;
        [SerializeField] TMP_Text sunsetText;

        SunReport report;
        bool isPlaying;
        float parentWidth;

        /// <summary>The time has moved.</summary>
        public event Action Moved;

        /// <summary>Another day is wanted: a typical one of this month, or today.</summary>
        public event Action<int?> DayRequested;

        public event Action MonthsRequested;

        public float Minute { get; private set; } = -1f;

        void Awake()
        {
            playButton.onClick.AddListener(() => Play(!isPlaying));
            monthsButton.onClick.AddListener(() => MonthsRequested?.Invoke());
            track.Picked += minute =>
            {
                Play(false);
                Go(minute);
            };
            days.Changed += segment => DayRequested?.Invoke(segment switch
            {
                0 => null,
                1 when Other is { } other => other,
                1 => June,
                _ => December,
            });
        }

        /// <summary>The month on show, if it isn't one of those always at hand.</summary>
        int? Other { get; set; }

        /// <param name="month">The month whose typical day it is, or null for today.</param>
        public void Show(SunReport shown, int? month)
        {
            var isFirst = report == null;
            report = shown;
            Other = month is null or June or December ? null : month;
            var names = Other is { } other ? new[] { "Today", MonthNames[other - 1][..3] } : new[] { "Today", "Jun", "Dec" };
            days.SetSegments(names, month == null ? 0 : month == December ? 2 : 1);
            track.Show(shown);
            sunriseText.text = $"Sunrise {SunStyle.Clock(shown.Sunrise)}";
            sunsetText.text = $"Sunset {SunStyle.Clock(shown.Sunset)}";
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
            timeText.text = $"{SunStyle.Digits(Minute)} <size=60%><color=#8A8A8E>{SunStyle.Half(Minute)}</color></size>";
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

        /// <summary>As wide as the picture allows, and flatter on a phone, where the model needs the room.</summary>
        void Fit()
        {
            var width = ((RectTransform)transform.parent).rect.width;
            if (Mathf.Approximately(width, parentWidth))
                return;
            parentWidth = width;
            var isPhone = Format.IsPhoneWidth(width);
            ends.SetActive(!isPhone);
            ((RectTransform)transform).sizeDelta = new Vector2(Mathf.Min(Widest, width - 2f * Side), isPhone ? PhoneHeight : Height);
        }

        void OnEnable()
        {
            parentWidth = 0f;
            Fit();
        }
    }
}
