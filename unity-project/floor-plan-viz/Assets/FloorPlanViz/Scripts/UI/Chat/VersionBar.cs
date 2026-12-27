using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Under the model while an earlier version is being looked at: go back to the plan as it is, or have it be this version.</summary>
    public sealed class VersionBar : AppScreen
    {
        [SerializeField] TMP_Text nameText;
        [SerializeField] Button backButton;
        [SerializeField] Button useButton;

        int version;

        public event Action BackRequested;
        public event Action<int> UseRequested;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            useButton.onClick.AddListener(() => UseRequested?.Invoke(version));
        }

        public void Open(int seen)
        {
            version = seen;
            nameText.text = $"Version {seen}";
            SetVisible(true);
        }
    }
}
