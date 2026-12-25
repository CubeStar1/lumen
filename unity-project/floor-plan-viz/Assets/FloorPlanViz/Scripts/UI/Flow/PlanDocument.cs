using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>The plan the user is looking at: a saved plan from the server, or the bundled sample until it is first changed.</summary>
    public sealed class PlanDocument
    {
        public string Id { get; private set; }
        public string Name { get; set; }
        public PlanResponse Plan { get; private set; }

        /// <summary>Which of its versions the plan is showing.</summary>
        public int Version { get; private set; }

        public bool CanUndo { get; private set; }

        /// <summary>Whether the drawing the plan was read from is on the server.</summary>
        public bool HasImage { get; private set; }

        /// <summary>Whether each level has a drawing of its own.</summary>
        public bool HasLevelImages { get; private set; }

        public bool IsSaved => Id != null;

        /// <summary>The furniture across every level.</summary>
        public FurnitureSummary Furniture => new(Plan.Geometry.Levels, Plan.Warnings);

        PlanDocument()
        {
        }

        public static PlanDocument From(SavedPlan saved)
        {
            var document = new PlanDocument();
            document.Take(saved);
            return document;
        }

        public static PlanDocument Sample(PlanResponse plan) => new() { Name = "Sample apartment", Plan = plan };

        /// <summary>Takes in the plan as the server has it now.</summary>
        public void Take(SavedPlan saved)
        {
            Adopt(saved);
            Plan = saved.Plan;
        }

        /// <summary>Notes how the server keeps the plan, without touching the plan itself.</summary>
        public void Adopt(SavedPlan saved)
        {
            (Id, Name) = (saved.Id, saved.Name);
            (Version, CanUndo) = (saved.Version, saved.CanUndo);
            (HasImage, HasLevelImages) = (saved.HasImage, saved.HasLevelImages);
        }

        /// <summary>The same document with another version of the plan in it, to look at.</summary>
        public PlanDocument Showing(PlanResponse plan)
        {
            var copy = (PlanDocument)MemberwiseClone();
            copy.Plan = plan;
            return copy;
        }
    }
}
