using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One thing known about a room, in short, that leads on to all of it.</summary>
    public sealed class FactRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text valueText;
        [SerializeField] TMP_Text markText;

        public event Action Tapped;

        void Awake() => button.onClick.AddListener(() => Tapped?.Invoke());

        /// <param name="value">What is known so far, if anything.</param>
        /// <param name="mark">An icon that rates it, or null.</param>
        public void Bind(string value, string mark = null, Color colour = default)
        {
            valueText.text = value ?? "";
            markText.gameObject.SetActive(mark != null);
            markText.text = mark;
            markText.color = colour;
        }
    }
}
