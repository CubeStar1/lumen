using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Sunlight on a plan's page: the clock under the model and the panels beside it, all at the same moment of the same day.</summary>
    public sealed class SunView : MonoBehaviour
    {
        [SerializeField] SunClock clock;
        [SerializeField] SunPanel panel;
        [SerializeField] SunRoomPanel roomPanel;
        [SerializeField] ChoicePanel choices;

        HashSet<RoomSun> lit = new();

        /// <summary>The sun has moved.</summary>
        public event Action Moved;

        /// <summary>The sun has reached or left a room.</summary>
        public event Action LitChanged;

        public event Action CloseRequested;
        public event Action<RoomSun> RoomPicked;
        public event Action RoomLeft;

        /// <summary>Another day is wanted: a typical one of this month, or today.</summary>
        public event Action<int?> DayRequested;

        public event Action CityRequested;
        public event Action DirectionRequested;

        /// <summary>The day on show, or null while sunlight isn't.</summary>
        public SunReport Report { get; private set; }

        public bool IsShown => Report != null;

        public SunPoint Now => Report.At(clock.Minute);

        public RectTransform ClockArea => (RectTransform)clock.transform;

        public bool IsClockVisible
        {
            set => clock.gameObject.SetActive(value);
        }

        void Awake()
        {
            clock.Moved += Follow;
            clock.DayRequested += month => DayRequested?.Invoke(month);
            clock.MonthsRequested += PickMonth;
            panel.CloseRequested += () => CloseRequested?.Invoke();
            panel.CityRequested += () => CityRequested?.Invoke();
            panel.DirectionRequested += () => DirectionRequested?.Invoke();
            panel.Picked += room => RoomPicked?.Invoke(room);
            roomPanel.BackRequested += () => RoomLeft?.Invoke();
            roomPanel.MonthPicked += month => DayRequested?.Invoke(month);
        }

        /// <param name="month">The month whose typical day it is, or null for today.</param>
        /// <param name="look">The icon and name to list a room under.</param>
        public void Show(SunReport report, int? month, Func<RoomSun, (string icon, string name)> look)
        {
            Report = report;
            clock.Show(report, month);
            panel.Show(report, look);
            lit = Lit();
            Tell();
        }

        /// <summary>Puts it all away; at once if <paramref name="cut"/>.</summary>
        public void Hide(bool cut)
        {
            Report = null;
            clock.Close();
            IsClockVisible = false;
            foreach (var screen in new AppScreen[] { panel, roomPanel, choices })
            {
                if (cut)
                    screen.Cut(false);
                else
                    screen.SetVisible(false);
            }
        }

        public void ShowRoom(RoomSun room, string icon, string name)
        {
            roomPanel.Show(room, Report, icon, name);
            roomPanel.MoveTo(clock.Minute);
        }

        public void LeaveRoom() => roomPanel.SetVisible(false);

        /// <summary>Fills in the pictures of the room on show.</summary>
        public void Illustrate(Action<SunPoint, RenderTexture> take)
        {
            if (roomPanel.IsVisible)
                roomPanel.Illustrate(take);
        }

        public void PickCity(IReadOnlyList<City> cities, Action<City> onPicked) =>
            choices.Show("City", "Where the home stands", cities.Select(c => c.Name).ToList(), cities.ToList().FindIndex(c => c.Id == Report.City.Id), i => onPicked(cities[i]));

        void PickMonth() =>
            choices.Show("Month", "The sun on a typical day", Enumerable.Range(1, SunClock.MonthCount).Select(SunClock.MonthName).ToList(),
                int.Parse(Report.Day.Substring(5, 2)) - 1, i => DayRequested?.Invoke(i + 1));

        void Follow()
        {
            Tell();
            Moved?.Invoke();
            var now = Lit();
            if (now.SetEquals(lit))
                return;
            lit = now;
            LitChanged?.Invoke();
        }

        void Tell()
        {
            panel.MoveTo(Now);
            if (roomPanel.IsVisible)
                roomPanel.MoveTo(clock.Minute);
        }

        HashSet<RoomSun> Lit() => Report.Rooms.Where(r => r.IsSunlit(clock.Minute)).ToHashSet();
    }
}
