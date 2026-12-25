using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>When the sun comes into each room of a home, in place of the plan's details.</summary>
    public sealed class SunPanel : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button cityButton;
        [SerializeField] TMP_Text placeText;
        [SerializeField] TMP_Text summaryText;
        [SerializeField] SunRow rowTemplate;
        [SerializeField] Button directionButton;
        [SerializeField] MomentumScroll scroll;

        readonly List<SunRow> shownRows = new();
        RowPool<SunRow> rows;
        SunReport report;

        public event Action CloseRequested;
        public event Action CityRequested;
        public event Action DirectionRequested;
        public event Action<RoomSun> Picked;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            cityButton.onClick.AddListener(() => CityRequested?.Invoke());
            directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());
        }

        /// <param name="look">The icon and name to list a room under.</param>
        public void Show(SunReport shown, Func<RoomSun, (string icon, string name)> look)
        {
            report = shown;
            placeText.text = $"{shown.City.Name} · {SunStyle.Date(shown.Day)}";
            rows ??= new RowPool<SunRow>(rowTemplate);
            shownRows.Clear();
            rows.Show(shown.Rooms, (row, room, _) =>
            {
                var (icon, name) = look(room);
                row.Bind(room, shown, icon, name, () => Picked?.Invoke(room));
                shownRows.Add(row);
            });
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        public void MoveTo(SunPoint now)
        {
            summaryText.text = SunStyle.Now(report, now);
            foreach (var row in shownRows)
                row.MoveTo(now.Minute);
        }
    }
}
