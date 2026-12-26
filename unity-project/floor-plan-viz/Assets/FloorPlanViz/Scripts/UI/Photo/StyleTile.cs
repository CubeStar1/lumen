using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A style to pick for a photo, with a few of its colours.</summary>
    public sealed class StyleTile : MonoBehaviour
    {
        [SerializeField] PhotoStyle style;
        [SerializeField] Button button;
        [SerializeField] Image ring;
        [SerializeField] TMP_Text nameText;

        public event Action<PhotoStyle> Picked;

        void Awake() => button.onClick.AddListener(() => Picked?.Invoke(style));

        public void Mark(PhotoStyle chosen)
        {
            ring.color = chosen == style ? Theme.Accent : Theme.Background;
            nameText.fontWeight = chosen == style ? FontWeight.SemiBold : FontWeight.Medium;
        }
    }
}
