using System;
using FloorPlanViz.Lighting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Over the camera view while a surface is looked for: what to do, the button that sets the model down, and the way out.</summary>
    public sealed class ArHud : AppScreen
    {
        const float WaitingAlpha = 0.45f;

        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Button placeButton;
        [SerializeField] CanvasGroup placeGroup;

        public event Action CloseRequested;
        public event Action PlaceRequested;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            placeButton.onClick.AddListener(() => PlaceRequested?.Invoke());
        }

        public void ShowPlacing(string title)
        {
            titleText.text = title;
            SetVisible(true);
            SetPlaceReady(false);
        }

        public void SetPlaceReady(bool ready)
        {
            placeButton.interactable = ready;
            placeGroup.alpha = ready ? 1f : WaitingAlpha;
            var hint = ready ? "Tap Place, or tap a spot on the surface."
                : VirtualRoom.Current != null ? "Right-drag to look around, W A S D to move."
                : "Move slowly to find a flat surface.";
            if (hintText.text != hint)
                hintText.text = hint;
        }
    }
}
