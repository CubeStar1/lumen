using System;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The switches under the 3D model on a plan's page: what of it is shown, and back to the first view.</summary>
    public sealed class ModelToolbar : MonoBehaviour
    {
        [SerializeField] ToolbarButton roofButton;
        [SerializeField] ToolbarButton furnitureButton;
        [SerializeField] ToolbarButton labelsButton;
        [SerializeField] ToolbarButton spreadButton;
        [SerializeField] ToolbarButton resetButton;

        bool hasRoof;
        bool hasFurniture = true;
        bool hasLabels;
        bool isSpread;

        public event Action Changed;
        public event Action ResetRequested;

        void Awake()
        {
            roofButton.Clicked += () => Set(ref hasRoof);
            furnitureButton.Clicked += () => Set(ref hasFurniture);
            labelsButton.Clicked += () => Set(ref hasLabels);
            spreadButton.Clicked += () => Set(ref isSpread);
            resetButton.Clicked += () => ResetRequested?.Invoke();
            resetButton.Set(Icons.RestartAlt, "Reset", false);
            Refresh();
        }

        public void Restore()
        {
            (hasRoof, hasFurniture, hasLabels, isSpread) = (false, true, false, false);
            Refresh();
        }

        void Set(ref bool option)
        {
            option = !option;
            Refresh();
            Changed?.Invoke();
        }

        /// <summary>Shows the model as the switches say. A room can't be seen under a roof, so one that is picked out does without.</summary>
        public void Apply(FloorPlanModel model, bool isRoomPicked)
        {
            furnitureButton.gameObject.SetActive(model.HasFurniture);
            spreadButton.gameObject.SetActive(model.Levels.Count > 1);
            model.RoofVisible = hasRoof && !isRoomPicked;
            model.FurnitureVisible = hasFurniture;
            model.LabelsVisible = hasLabels;
            model.Exploded = isSpread;
        }

        void Refresh()
        {
            roofButton.Set(Icons.Roofing, "Roof", hasRoof);
            furnitureButton.Set(Icons.Weekend, "Furniture", hasFurniture);
            labelsButton.Set(Icons.Label, "Labels", hasLabels);
            spreadButton.Set(Icons.Layers, "Spread", isSpread);
        }
    }
}
