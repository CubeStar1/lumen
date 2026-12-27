using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>When the sun comes into each room of a home.</summary>
    public sealed class SunPanel : AppScreen
    {
        [SerializeField] TMP_Text headlineText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] Button cityButton;
        [SerializeField] SunRow rowTemplate;
        [SerializeField] Button directionButton;
        [SerializeField] MomentumScroll scroll;

        readonly List<SunRow> shownRows = new();
        RowPool<SunRow> rows;
        SunReport report;

        public event Action CityRequested;
        public event Action DirectionRequested;
        public event Action<RoomSun> Picked;

        void Awake()
        {
            cityButton.onClick.AddListener(() => CityRequested?.Invoke());
            directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());
        }

        /// <param name="look">How to list a room.</param>
        public void Show(SunReport shown, Func<RoomSun, PlaceLook> look)
        {
            report = shown;
            rows ??= new RowPool<SunRow>(rowTemplate);
            shownRows.Clear();
            rows.Show(shown.Rooms, (row, room, i) =>
            {
                row.Bind(room, shown, look(room), i == shown.Rooms.Count - 1, () => Picked?.Invoke(room));
                shownRows.Add(row);
            });
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        public void MoveTo(SunPoint now)
        {
            var (headline, detail) = SunStyle.Now(report, now);
            headlineText.text = headline;
            detailText.text = $"{SunStyle.Date(report.Day)} in <color=#{ColorUtility.ToHtmlStringRGB(Theme.Accent)}>{report.City.Name}</color>. {detail}";
            foreach (var row in shownRows)
                row.MoveTo(now.Minute);
        }
    }
}
