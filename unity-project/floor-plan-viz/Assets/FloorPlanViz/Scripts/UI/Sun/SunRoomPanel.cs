using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The sun in one room: today, in June and December, and through the year.</summary>
    public sealed class SunRoomPanel : AppScreen
    {
        const int June = 6;
        const int December = 12;

        [SerializeField] TMP_Text whenText;
        [SerializeField] SpanBar bar;
        [SerializeField] TMP_Text headlineText;
        [SerializeField] TMP_Text reasonText;
        [SerializeField] SeasonCard december;
        [SerializeField] SeasonCard june;
        [SerializeField] TMP_Text hoursText;
        [SerializeField] YearBars year;
        [SerializeField] MomentumScroll scroll;

        /// <summary>A typical day of this month is wanted.</summary>
        public event Action<int> MonthPicked;

        /// <summary>The room on show.</summary>
        public RoomSun Room { get; private set; }

        void Awake()
        {
            december.Tapped += () => MonthPicked?.Invoke(December);
            june.Tapped += () => MonthPicked?.Invoke(June);
            year.Picked += month => MonthPicked?.Invoke(month);
        }

        public void Show(RoomSun room, SunReport report)
        {
            var isNew = !IsVisible || Room?.Room != room.Room || Room.Level != room.Level;
            Room = room;
            whenText.text = SunStyle.When(room, report);
            bar.Show(room, report);
            headlineText.text = SunStyle.Headline(room);
            reasonText.text = SunStyle.Reason(room);
            december.Show(room.December);
            june.Show(room.June);
            var month = int.Parse(report.Day.Substring(5, 2));
            hoursText.text = $"{SunStyle.Hours(room.Months[month - 1])} in {SunClock.MonthName(month)}";
            year.Show(room.Months, month);
            SetVisible(true);
            if (isNew)
                scroll.JumpToTop();
        }

        public void MoveTo(float minute) => bar.MoveTo(minute);

        /// <summary>Fills in the two pictures.</summary>
        /// <param name="take">Pictures the room with the sun at a point, on a film.</param>
        public void Illustrate(Action<SunPoint, RenderTexture> take)
        {
            foreach (var (card, season) in new[] { (december, Room.December), (june, Room.June) })
            {
                take(season.Sun, card.Film);
                card.Reveal();
            }
        }
    }
}
