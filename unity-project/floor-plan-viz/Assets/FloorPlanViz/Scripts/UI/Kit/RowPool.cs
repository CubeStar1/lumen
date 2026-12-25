using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FloorPlanViz.UI
{
    /// <summary>The rows of a list, made from a hidden template and used again as the list changes.</summary>
    public sealed class RowPool<T> where T : Component
    {
        readonly T template;
        readonly List<T> rows = new();

        public RowPool(T template)
        {
            this.template = template;
            template.gameObject.SetActive(false);
        }

        /// <summary>Shows one row for each item.</summary>
        public void Show<TItem>(IReadOnlyList<TItem> items, Action<T, TItem, int> bind)
        {
            while (rows.Count < items.Count)
                rows.Add(Object.Instantiate(template, template.transform.parent));
            for (var i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count)
                    bind(rows[i], items[i], i);
            }
        }
    }
}
