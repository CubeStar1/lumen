using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Every version of a plan, newest first. A tap has a look at one; none is ever lost.</summary>
    public sealed class VersionsPanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] TMP_Text countText;
        [SerializeField] VersionRow rowTemplate;
        [SerializeField] MomentumScroll scroll;

        readonly List<VersionRow> shown = new();
        RowPool<VersionRow> rows;

        public event Action BackRequested;
        public event Action<int> Picked;

        /// <summary>Has a version pictured, or gives null if it can't be.</summary>
        public Func<PlanVersion, Awaitable<Texture2D>> Load { private get; set; }

        void Awake() => backButton.onClick.AddListener(() => BackRequested?.Invoke());

        /// <param name="seen">The version that is being looked at without the plan being at it, or null.</param>
        public void Show(VersionLog log, int? seen)
        {
            var newestFirst = log.Versions.OrderByDescending(v => v.Id).ToList();
            countText.text = newestFirst.Count == 1 ? "Changes will be kept here" : $"{newestFirst.Count} versions of this plan";
            rows ??= new RowPool<VersionRow>(rowTemplate);
            shown.Clear();
            rows.Show(newestFirst, (row, version, i) =>
            {
                shown.Add(row);
                row.Bind(version, version.Id == log.Current, version.Id == seen, i == newestFirst.Count - 1, Load, () => Picked?.Invoke(version.Id));
            });
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        /// <summary>Lets go of the pictures, for another plan's to take their place.</summary>
        public void Forget() => shown.ForEach(row => row.Forget());
    }
}
