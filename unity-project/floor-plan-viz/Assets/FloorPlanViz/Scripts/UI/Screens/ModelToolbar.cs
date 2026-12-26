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
        [SerializeField] ToolbarButton vastuButton;
        [SerializeField] ToolbarButton sunButton;
        [SerializeField] ToolbarButton photoButton;
        [SerializeField] ToolbarButton resetButton;

        bool hasRoof;
        bool hasFurniture = true;
        bool hasLabels;
        bool isSpread;
        bool showsVastu;
        bool isForModel = true;
        FloorPlanModel dressed;

        public event Action Changed;
        public event Action ResetRequested;
        public event Action VastuToggled;
        public event Action SunlightRequested;
        public event Action PhotoRequested;

        /// <summary>Whether the plan is being looked at in sunlight, which only comes in where there is no roof to look through.</summary>
        public bool ShowsSunlight { private get; set; }

        /// <summary>Whether the plan is being looked at through Vastu.</summary>
        public bool ShowsVastu
        {
            get => showsVastu;
            set
            {
                showsVastu = value;
                Refresh();
            }
        }

        void Awake()
        {
            roofButton.Clicked += () => Set(ref hasRoof);
            furnitureButton.Clicked += () => Set(ref hasFurniture);
            labelsButton.Clicked += () => Set(ref hasLabels);
            spreadButton.Clicked += () => Set(ref isSpread);
            vastuButton.Clicked += () => VastuToggled?.Invoke();
            sunButton.Clicked += () => SunlightRequested?.Invoke();
            photoButton.Clicked += () => PhotoRequested?.Invoke();
            resetButton.Clicked += () => ResetRequested?.Invoke();
            sunButton.Set(Icons.Sun, "Sunlight", false);
            photoButton.Set(Icons.Camera, "Render", false);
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

        /// <summary>Shows the model as the switches say. A room can't be seen under a roof, so one that is picked out does without. The labels tell of Vastu or sunlight while either is on show.</summary>
        public void Apply(FloorPlanModel model, bool isRoomPicked)
        {
            dressed = model;
            Arrange(isForModel);
            model.RoofVisible = hasRoof && !isRoomPicked && !ShowsSunlight;
            model.FurnitureVisible = hasFurniture;
            model.LabelsVisible = showsVastu || ShowsSunlight ? !isRoomPicked : hasLabels;
            model.Exploded = isSpread;
        }

        /// <summary>Leaves out the switches that have nothing to act on: on the floor plan, all those for the model.</summary>
        public void Arrange(bool forModel)
        {
            isForModel = forModel;
            roofButton.gameObject.SetActive(forModel);
            furnitureButton.gameObject.SetActive(forModel && dressed != null && dressed.HasFurniture);
            labelsButton.gameObject.SetActive(forModel && !showsVastu);
            spreadButton.gameObject.SetActive(forModel && dressed != null && dressed.Levels.Count > 1);
            photoButton.gameObject.SetActive(forModel);
            resetButton.gameObject.SetActive(forModel);
        }

        void Refresh()
        {
            vastuButton.Set(Icons.Explore, "Vastu", showsVastu);
            Arrange(isForModel);
            roofButton.Set(Icons.Roofing, "Roof", hasRoof);
            furnitureButton.Set(Icons.Weekend, "Furniture", hasFurniture);
            labelsButton.Set(Icons.Label, "Labels", hasLabels);
            spreadButton.Set(Icons.Layers, "Spread", isSpread);
        }
    }
}
