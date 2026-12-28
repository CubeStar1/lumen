using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A style to pick for a photo, with two of its colours.</summary>
    public sealed class StyleTile : MonoBehaviour
    {
        [SerializeField] PhotoStyle style;
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] TMP_Text nameText;

        public event Action<PhotoStyle> Picked;

        void Awake() => button.onClick.AddListener(() => Picked?.Invoke(style));

        public void Mark(PhotoStyle chosen)
        {
            var isChosen = chosen == style;
            background.color = isChosen ? Theme.Accent : Theme.Shade;
            nameText.color = isChosen ? Color.white : Theme.Label;
            nameText.fontWeight = isChosen ? FontWeight.SemiBold : FontWeight.Medium;
        }
    }
}
