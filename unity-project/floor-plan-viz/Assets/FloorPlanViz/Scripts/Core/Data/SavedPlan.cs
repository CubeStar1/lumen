using System;

namespace FloorPlanViz.Data
{
    public class PlanSummary
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string Kind { get; set; } = "floor";
        public int LevelCount { get; set; } = 1;
        public bool HasImage { get; set; }

        /// <summary>Whether each level was read from its own photo, rather than all from one image.</summary>
        public bool HasLevelImages { get; set; }

        public int RoomCount { get; set; }
        public float Area { get; set; }
        public float Width { get; set; }
        public float Depth { get; set; }
    }

    public sealed class SavedPlan : PlanSummary
    {
        public PlanResponse Plan { get; set; }

        /// <summary>Which of its versions the plan is showing.</summary>
        public int Version { get; set; } = 1;

        public bool CanUndo { get; set; }
    }
}
