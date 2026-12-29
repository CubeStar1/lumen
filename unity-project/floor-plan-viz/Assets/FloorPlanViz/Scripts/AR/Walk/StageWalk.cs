using FloorPlanViz.Data;
using FloorPlanViz.Lighting;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.AR
{
    /// <summary>
    /// A walk through the model on the stage at life size, with game controls in the picture on the plan's page, or in AR on the viewer's own feet.
    /// </summary>
    public sealed class StageWalk : MonoBehaviour
    {
        [SerializeField] PlanStage stage;
        [SerializeField] FirstPersonWalker walker;
        [SerializeField] RoomReflections reflections;
        [SerializeField] PlacementController placement;

        [Tooltip("The device's camera, in AR.")]
        [SerializeField] Transform viewer;

        public bool IsActive => stage.IsInside;

        /// <summary>Whether the viewer walks for real, with the model put up around them. It can only be so in AR.</summary>
        public bool IsOnFoot { get; set; }

        /// <summary>The level being walked, by its place in the building, and the room, or null outside them all.</summary>
        public (int level, RoomData room) Whereabouts => stage.Model.Whereabouts(stage.IsAround ? viewer.position : walker.Eye.position);

        void Awake() => stage.Emptied += Stop;

        void OnDestroy() => stage.Emptied -= Stop;

        /// <summary>Stands in a room of a level, or in its largest when none is given.</summary>
        public void Begin(int level, RoomData room = null)
        {
            if (stage.IsInside && stage.IsAround != IsOnFoot)
                stage.ComeOut();
            if (IsOnFoot)
            {
                stage.PutAround(level, room, new Vector3(viewer.position.x, placement.EstimateFloorHeight(), viewer.position.z));
                return;
            }
            if (!stage.IsInside)
                stage.GoInside(walker.View);
            var model = stage.Model;
            var feet = model.transform.TransformPoint(model.RoomCentre(level, room));
            walker.Begin(feet, model.transform.eulerAngles.y + model.RoomOutlook(level, room));
            reflections.Follow(model, walker.Eye);
        }

        public void End() => stage.ComeOut();

        void Stop()
        {
            walker.End();
            reflections.Stop();
        }
    }
}
