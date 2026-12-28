using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A style to pick for a photo: a disc in two of its colours over its name, with a ring around the chosen one.</summary>
    public sealed class StyleTile : MonoBehaviour
    {
        [SerializeField] PhotoStyle style;
        [SerializeField] Button button;
        [SerializeField] Hoop ring;
        [SerializeField] TMP_Text nameText;

        public event Action<PhotoStyle> Picked;

        void Awake() => button.onClick.AddListener(() => Picked?.Invoke(style));

        public void Mark(PhotoStyle chosen)
        {
            var isChosen = chosen == style;
            ring.enabled = isChosen;
            nameText.fontWeight = isChosen ? FontWeight.SemiBold : FontWeight.Regular;
        }
    }
}
