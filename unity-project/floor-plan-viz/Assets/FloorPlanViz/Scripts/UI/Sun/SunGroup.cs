using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The rooms that get the sun at the same part of the day, under a heading that says when.</summary>
    public sealed class SunGroup : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;

        [Tooltip("The hours over the first group's bars.")]
        [SerializeField] GameObject hours;
        [SerializeField] TMP_Text sunriseText;
        [SerializeField] TMP_Text sunsetText;
        [SerializeField] SunRow rowTemplate;

        readonly List<SunRow> shownRows = new();
        RowPool<SunRow> rows;

        public void Bind(string title, IReadOnlyList<RoomSun> rooms, SunReport report, float minute, bool hasHours, Func<RoomSun, PlaceLook> look, Action<RoomSun> onTap)
        {
            titleText.text = title;
            hours.SetActive(hasHours);
            (sunriseText.text, sunsetText.text) = (SunStyle.Hour(report.Sunrise), SunStyle.Hour(report.Sunset));
            rows ??= new RowPool<SunRow>(rowTemplate);
            shownRows.Clear();
            rows.Show(rooms, (row, room, i) =>
            {
                row.Bind(room, report, look(room), SunStyle.Line(room, report, minute), i == rooms.Count - 1, () => onTap(room));
                shownRows.Add(row);
            });
        }

        public void MoveTo(float minute)
        {
            foreach (var row in shownRows)
                row.MoveTo(minute);
        }
    }
}
