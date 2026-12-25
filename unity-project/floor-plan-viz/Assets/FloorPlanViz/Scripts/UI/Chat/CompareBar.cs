using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Over the model, a switch between the plan before a change and after it.</summary>
    public sealed class CompareBar : AppScreen
    {
        static readonly string[] Sides = { "Before", "After" };

        [SerializeField] SegmentedControl sides;
        [SerializeField] Button doneButton;

        /// <summary>The plan before the change is wanted, or the one after it.</summary>
        public event Action<bool> BeforeShown;

        public event Action Done;

        void Awake()
        {
            sides.Changed += side => BeforeShown?.Invoke(side == 0);
            doneButton.onClick.AddListener(() => Done?.Invoke());
        }

        public void Open()
        {
            SetVisible(true);
            sides.SetSegments(Sides, 0);
        }
    }
}
