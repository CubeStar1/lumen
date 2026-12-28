using FloorPlanViz.Lighting;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.AR
{
    public enum ViewMode
    {
        Tabletop,
        Walkthrough,
    }

    /// <summary>Switches a placed model between a scaled tabletop miniature and a life-size walkthrough.</summary>
    public sealed class ViewModeController : MonoBehaviour
    {
        const float WalkthroughLabelHeight = 2.3f;
        const float AppearSeconds = 1.9f;

        [SerializeField] float tabletopSize = 0.6f;
        [SerializeField] Transform viewer;
        [SerializeField] ModelGestures gestures;
        [SerializeField] FirstPersonWalker walker;
        [SerializeField] Surroundings surroundings;
        [SerializeField] RoomReflections reflections;

        public ViewMode Mode { get; private set; }

        /// <summary>How wide a model stands on a table, in metres.</summary>
        public float TabletopSize => VirtualRoom.Current is { } room ? room.ModelSize : tabletopSize;

        /// <summary>Whether the walkthrough is driven by on-screen game controls rather than by walking around for real.</summary>
        public bool FirstPerson => walker.IsActive;

        public void ShowTabletop(FloorPlanModel model, bool animate = true)
        {
            Mode = ViewMode.Tabletop;
            LeaveInterior();
            model.SetOccupant(null);
            model.BaseVisible = true;
            model.LabelHeight = null;

            var target = model.transform;
            var scale = TabletopSize / model.Footprint;
            target.localRotation = Quaternion.identity;
            target.localPosition = Vector3.up * (model.BaseThickness * scale);
            gestures.SetTarget(target, model.BaseThickness);

            target.localScale = Vector3.one * scale;
            if (animate)
                model.Effects.Reveal(AppearSeconds);
        }

        /// <summary>Shows the model at full size with the viewer standing in the largest room of a level, optionally
        /// walking it with game controls instead of in person.</summary>
        public void ShowWalkthrough(FloorPlanModel model, float floorHeight, int level, bool firstPerson)
        {
            Mode = ViewMode.Walkthrough;
            gestures.SetTarget(null, 0f);
            model.RoofVisible = false;
            model.BaseVisible = false;
            model.LabelHeight = WalkthroughLabelHeight;

            var target = model.transform;
            target.localScale = Vector3.one;
            var forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up);
            target.rotation = firstPerson || forward.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(forward);

            var feet = new Vector3(viewer.position.x, floorHeight, viewer.position.z);
            target.position = feet - target.rotation * model.RoomCentre(level);

            LeaveInterior();
            model.SetOccupant(firstPerson ? walker.Eye : viewer);
            if (!firstPerson)
                return;
            walker.Begin(feet, target.eulerAngles.y + model.RoomOutlook(level));
            surroundings.ShowGarden(target, model.Light);
            reflections.Follow(model, walker.Eye);
        }

        public void LeaveInterior()
        {
            walker.End();
            surroundings.ShowRoom();
            reflections.Stop();
        }

        /// <summary>Gives the light back to the pages of the app.</summary>
        public void LeaveRoom()
        {
            LeaveInterior();
            surroundings.ShowStudio();
        }
    }
}
