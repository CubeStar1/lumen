using System;
using System.Collections.Generic;

namespace FloorPlanViz.Data
{
    /// <summary>Every version of a plan, oldest first, and which of them is on show.</summary>
    public sealed class VersionLog
    {
        public int Current { get; set; }
        public List<PlanVersion> Versions { get; set; } = new();
    }

    public sealed class PlanVersion
    {
        public int Id { get; set; }

        /// <summary>The version it was made from, or null for the first.</summary>
        public int? Parent { get; set; }

        public DateTime CreatedAt { get; set; }

        /// <summary>What was asked for, or what was done.</summary>
        public string Label { get; set; }

        public List<RoomChanges> Changes { get; set; } = new();
    }
}
