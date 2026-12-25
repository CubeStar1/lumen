using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>The plan the user is looking at: a saved plan from the server, or the bundled sample.</summary>
    public sealed class PlanDocument
    {
        public string Id { get; }
        public string Name { get; set; }
        public PlanResponse Plan { get; set; }

        public bool IsSaved => Id != null;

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
