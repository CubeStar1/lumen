using System;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Every version of a plan, newest first. A tap puts one on show; none is ever lost.</summary>
    public sealed class VersionsPanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] VersionRow rowTemplate;

        RowPool<VersionRow> rows;

        public event Action BackRequested;
        public event Action<int> Picked;

        void Awake() => backButton.onClick.AddListener(() => BackRequested?.Invoke());

        public void Show(VersionLog log)
        {
            var newestFirst = log.Versions.OrderByDescending(v => v.Id).ToList();
            rows ??= new RowPool<VersionRow>(rowTemplate);
            rows.Show(newestFirst, (row, version, i) =>
                row.Bind(version, version.Id == log.Current, i == newestFirst.Count - 1, () => Picked?.Invoke(version.Id)));
            SetVisible(true);
        }
    }
}
