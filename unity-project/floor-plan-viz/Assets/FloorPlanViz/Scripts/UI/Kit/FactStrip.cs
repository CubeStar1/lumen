using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>One thing to know at a glance: a few quiet words and a value.</summary>
    public readonly struct Fact
    {
        public readonly string Caption;
        public readonly string Value;
        public readonly Color? Dot;
        public readonly Action Tapped;

        /// <param name="value">The value, or null while it isn't known.</param>
        /// <param name="tapped">What to do to change it, if it can be.</param>
        /// <param name="dot">The colour of a dot before it.</param>
        public Fact(string caption, string value, Action tapped = null, Color? dot = null) => (Caption, Value, Tapped, Dot) = (caption, value, tapped, dot);
    }

    /// <summary>A few facts side by side, at the top of a panel.</summary>
    public sealed class FactStrip : MonoBehaviour
    {
        [SerializeField] FactCell template;

        RowPool<FactCell> cells;

        public void Show(IReadOnlyList<Fact> facts)
        {
            cells ??= new RowPool<FactCell>(template);
            cells.Show(facts, (cell, fact, i) => cell.Bind(fact, isFirst: i == 0));
        }
    }
}
