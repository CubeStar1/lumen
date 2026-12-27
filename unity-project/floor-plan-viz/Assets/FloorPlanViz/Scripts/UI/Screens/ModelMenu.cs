using System;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What of the 3D model is shown: switches that come up over an eye in the picture's corner.</summary>
    public sealed class ModelMenu : AppScreen
    {
        [SerializeField] Button eyeButton;
        [SerializeField] Button dismissArea;
        [SerializeField] ToggleSwitch furniture;
        [SerializeField] ToggleSwitch roof;
        [SerializeField] ToggleSwitch labels;
        [SerializeField] ToggleSwitch spread;
        [SerializeField] Button resetButton;

        public event Action Changed;
        public event Action ResetRequested;

        public RectTransform Eye => (RectTransform)eyeButton.transform;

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
