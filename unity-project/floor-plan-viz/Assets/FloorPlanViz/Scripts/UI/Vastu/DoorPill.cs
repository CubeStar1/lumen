using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Under the picture while Vastu is on show: which way the home is taken to lie, and a way to change that.</summary>
    public sealed class DoorPill : MonoBehaviour
    {
        [SerializeField] TMP_Text directionText;
        [SerializeField] Button changeButton;

        public event Action ChangeRequested;

        /// <summary>The bearing to show.</summary>
        public float Bearing
        {
            set => directionText.text = VastuStyle.Reading(value);
        }

        void Awake() => changeButton.onClick.AddListener(() => ChangeRequested?.Invoke());
    }
}
