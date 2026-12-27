using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>A close look at one level of a plan. Points are in the plan's metres, above the level's floor.</summary>
    public sealed class StageView
    {
        /// <summary>The level's place in the building, from the lowest.</summary>
        public int Level { get; set; }

        public Vector3 Centre { get; set; }

        /// <summary>How far around the centre has to be in view.</summary>
        public float Radius { get; set; }

        /// <summary>The way to look, in degrees clockwise from the plan's up.</summary>
        public float Yaw { get; set; }

        /// <summary>How far down to look, in degrees.</summary>
        public float Pitch { get; set; }
    }
}
