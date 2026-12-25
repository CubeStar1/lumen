using System;

namespace FloorPlanViz.UI
{
    /// <summary>How far a piece of work has got: what it is doing now and, if known, the share that is done.</summary>
    public readonly struct WorkProgress
    {
        public readonly string Stage;
        public readonly float? Share;

        public WorkProgress(string stage, float? share = null)
        {
            Stage = stage;
            Share = share;
        }
    }

    /// <summary>Something that shows a server call in progress and lets the user cancel it.</summary>
    public interface IWorkDisplay
    {
        event Action Cancelled;

        /// <param name="stages">Stages to step through by time when the work can't report its own, or null.</param>
        void Begin(string title, string[] stages);

        void Report(WorkProgress progress);

        void Close();
    }
}
