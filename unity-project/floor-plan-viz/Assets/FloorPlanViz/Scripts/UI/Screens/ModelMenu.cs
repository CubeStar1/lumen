using System;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What of the 3D model is shown: switches on a card that an eye on the picture grows into.</summary>
    public sealed class ModelMenu : AppScreen
    {
        /// <summary>From the side of the picture to the card, and how far the card reaches past the eye, to cover the round ends of what it opens over.</summary>
        const float Margin = 12f;
        const float Reach = 4f;

        [SerializeField] Button eyeButton;
        [SerializeField] RectTransform corner;
        [SerializeField] RectTransform card;
        [SerializeField] Button dismissArea;
        [SerializeField] ToggleSwitch furniture;
        [SerializeField] ToggleSwitch roof;
        [SerializeField] ToggleSwitch labels;
        [SerializeField] ToggleSwitch spread;
        [SerializeField] Button resetButton;

        public event Action Changed;
        public event Action ResetRequested;

        /// <summary>Puts the eye at the top right or the bottom right of the picture, with its card growing out of it from there.</summary>
        /// <param name="aside">How far in from the picture's side the eye is.</param>
        /// <param name="edge">How far it is from the top, or from the bottom.</param>
        public void Place(bool isAtTop, float aside, float edge)
        {
            var eye = (RectTransform)eyeButton.transform;
            var half = eye.rect.width * eye.localScale.x / 2f;
            var side = new Vector2(1f, isAtTop ? 1f : 0f);
            var offset = new Vector2(-aside, isAtTop ? -edge : edge);
            (eye.anchorMin, eye.anchorMax, eye.pivot, eye.anchoredPosition) = (side, side, side, offset);

            // The card keeps the margin of the picture's other controls, however far in the eye is.
            var width = card.sizeDelta.x;
            (corner.anchorMin, corner.anchorMax) = (side, side);
            corner.anchoredPosition = offset + Vector2.left * half + Vector2.up * (isAtTop ? Reach : -Reach);
            card.pivot = new Vector2(1f - (aside + half - Margin) / width, side.y);
        }

        /// <summary>Whether the eye is there to be tapped.</summary>
        public bool IsAvailable
        {
            set
            {
                eyeButton.gameObject.SetActive(value);
                if (!value)
                    SetVisible(false);
            }
        }

        /// <summary>Has to be called before anything else, as the menu is switched off until it is first opened.</summary>
        public void Prepare()
        {
            eyeButton.onClick.AddListener(() => SetVisible(!IsVisible));
            dismissArea.onClick.AddListener(() => SetVisible(false));
            resetButton.onClick.AddListener(() =>
            {
                SetVisible(false);
                ResetRequested?.Invoke();
            });
            foreach (var option in new[] { furniture, roof, labels, spread })
                option.Changed += _ => Changed?.Invoke();
        }

        public void Restore()
        {
            (furniture.IsOn, roof.IsOn, labels.IsOn, spread.IsOn) = (true, false, false, false);
            Cut(false);
        }

        /// <summary>Shows the model as the switches say.</summary>
        /// <param name="isOpen">Whether it has to be looked into from above, as a room can't be seen under a roof.</param>
        public void Apply(FloorPlanModel model, bool isOpen)
        {
            Row(furniture).SetActive(model.HasFurniture);
            Row(spread).SetActive(model.Levels.Count > 1);
            model.RoofVisible = roof.IsOn && !isOpen;
            model.FurnitureVisible = furniture.IsOn;
            model.LabelsVisible = labels.IsOn;
            model.Exploded = spread.IsOn;
        }

        static GameObject Row(ToggleSwitch option) => option.transform.parent.gameObject;
    }
}
