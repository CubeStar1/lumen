using System.Collections.Generic;
using System.Linq;

namespace FloorPlanViz.Data
{
    public enum VastuRating
    {
        Good,
        Fair,
        Poor,
    }

    /// <summary>How a home's main door and rooms fare by Vastu, as the server works it out.</summary>
    public sealed class VastuReport
    {
        /// <summary>The compass bearing of the top of the drawing, or null until it is set.</summary>
        public float? Top { get; set; }

        /// <summary>The middle of the home, which directions are seen from.</summary>
        public PlanPoint Centre { get; set; }

        /// <summary>The main door's id, or null for a plan with no way in drawn.</summary>
        public string Door { get; set; }

        /// <summary>The main bedroom, as level and room id.</summary>
        public string Bedroom { get; set; }

        public List<VastuEntrance> Entrances { get; set; } = new();

        /// <summary>The main door and the rooms, those to look at first.</summary>
        public List<VastuFinding> Findings { get; set; } = new();

        public VastuEntrance Entrance => Entrances.FirstOrDefault(e => e.Id == Door);

        public int Count(VastuRating rating) => Findings.Count(f => f.Rating == rating);

        /// <summary>What was found about a room, or null for one with no fixed place.</summary>
        public VastuFinding Of(int level, string room) => Findings.FirstOrDefault(f => f.Room != null && f.Level == level && f.Room == room);
    }

    /// <summary>A door to the outside that could be the main one.</summary>
    public sealed class VastuEntrance
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public PlanPoint Position { get; set; }

        /// <summary>The way out, in degrees clockwise from the top of the drawing.</summary>
        public float Facing { get; set; }
    }

    public sealed class VastuFinding
    {
        public string Title { get; set; }

        /// <summary>What kind of place it is, such as "main bedroom".</summary>
        public string Subject { get; set; }

        public int Level { get; set; }

        /// <summary>The room's id, or null for the main door.</summary>
        public string Room { get; set; }

        /// <summary>The direction it lies in, in short: "SW", or "C" for the centre.</summary>
        public string Zone { get; set; }

        public string ZoneName { get; set; }
        public string Element { get; set; }
        public VastuRating Rating { get; set; }
        public string Reason { get; set; }
        public List<string> Good { get; set; } = new();
        public List<string> Fair { get; set; } = new();
        public List<string> Poor { get; set; } = new();

        /// <summary>A direction with another verdict that is almost as likely, or null.</summary>
        public VastuNeighbour CloseCall { get; set; }
    }

    public sealed class VastuNeighbour
    {
        public string Zone { get; set; }
        public string Name { get; set; }
        public int Degrees { get; set; }
        public VastuRating Rating { get; set; }
    }

    /// <summary>What the user has said about how a home lies.</summary>
    public sealed class Orientation
    {
        public float? Top { get; set; }
        public string Door { get; set; }
        public string Bedroom { get; set; }
    }
}
