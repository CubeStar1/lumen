using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>The plan the user is looking at: a saved plan from the server, or the bundled sample.</summary>
    public sealed class PlanDocument
    {
        public string Id { get; }
        public string Name { get; set; }
        public PlanResponse Plan { get; private set; }

        public bool IsSaved => Id != null;

        /// <summary>The plan before its last change, or null when there is no change to take back.</summary>
        public PlanResponse Previous { get; private set; }

        /// <summary>Takes in a changed plan, remembering the one before.</summary>
        public void Change(PlanResponse changed) => (Previous, Plan) = (Plan, changed);

        /// <summary>Takes in the plan as it was before its last change.</summary>
        public void Restore(PlanResponse restored) => (Previous, Plan) = (null, restored);

        /// <summary>Whether the drawing the plan was read from is on the server.</summary>
        public bool HasImage { get; private set; }

        /// <summary>Whether each level has a drawing of its own.</summary>
        public bool HasLevelImages { get; private set; }

        /// <summary>The furniture across every level.</summary>
        public FurnitureSummary Furniture => new(Plan.Geometry.Levels, Plan.Warnings);

        PlanDocument(string id, string name, PlanResponse plan)
        {
            Id = id;
            Name = name;
            Plan = plan;
        }

        public static PlanDocument From(SavedPlan saved) => new(saved.Id, saved.Name, saved.Plan)
        {
            HasImage = saved.HasImage,
            HasLevelImages = saved.HasLevelImages,
        };

        public static PlanDocument Sample(PlanResponse plan) => new(null, "Sample apartment", plan);
    }
}
