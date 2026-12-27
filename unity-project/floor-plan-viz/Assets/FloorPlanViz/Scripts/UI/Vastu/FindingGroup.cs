using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The places that share a verdict, under a heading that says it.</summary>
    public sealed class FindingGroup : MonoBehaviour
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] FindingRow rowTemplate;

        RowPool<FindingRow> rows;

        public void Bind(string title, IReadOnlyList<VastuFinding> findings, Func<VastuFinding, PlaceLook> look, Action<VastuFinding> onTap)
        {
            titleText.text = title;
            rows ??= new RowPool<FindingRow>(rowTemplate);
            rows.Show(findings, (row, finding, i) => row.Bind(finding, look(finding), i == findings.Count - 1, () => onTap(finding)));
        }
    }
}
