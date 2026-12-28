using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>When the sun comes into each room of a home: those that have it now, those that will, and those that have had it.</summary>
    public sealed class SunPanel : AppScreen
    {
        [SerializeField] SunGroup groupTemplate;
        [SerializeField] Button directionButton;
        [SerializeField] MomentumScroll scroll;

        readonly List<SunGroup> shownGroups = new();
        RowPool<SunGroup> groups;
        SunReport report;
        Func<RoomSun, PlaceLook> looks;
        string order;

        public event Action DirectionRequested;
        public event Action<RoomSun> Picked;

        void Awake() => directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());

        /// <param name="look">How to list a room.</param>
        public void Show(SunReport shown, Func<RoomSun, PlaceLook> look)
        {
            (report, looks, order) = (shown, look, null);
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        /// <summary>Moves the marks along, and sorts the rooms anew once one of them gains or loses the sun.</summary>
        public void MoveTo(SunPoint now)
        {
            var sorted = report.Rooms.Select(room => (room, time: SunStyle.Time(room, now.Minute))).ToList();
            var wanted = string.Concat(sorted.Select(s => (int)s.time));
            if (wanted != order)
                Sort(sorted, now.Minute);
            order = wanted;
            foreach (var group in shownGroups)
                group.MoveTo(now.Minute);
        }

        void Sort(IEnumerable<(RoomSun room, SunTime time)> sorted, float minute)
        {
            groups ??= new RowPool<SunGroup>(groupTemplate);
            shownGroups.Clear();
            groups.Show(sorted.GroupBy(s => s.time, s => s.room).OrderBy(g => g.Key).ToList(), (group, rooms, i) =>
            {
                group.Bind(SunStyle.Title(rooms.Key), rooms.ToList(), report, minute, hasHours: i == 0 && rooms.Key != SunTime.Never, looks, room => Picked?.Invoke(room));
                shownGroups.Add(group);
            });
        }
    }
}
