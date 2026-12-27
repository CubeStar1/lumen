using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>How the rooms of the floor plan and the model are marked while Vastu or the sun is on show.</summary>
    public static class LensPaint
    {
        const float VerdictTint = 0.24f;
        const float SunTint = 0.42f;

        /// <summary>Colours rooms by their verdict, with the direction each lies in.</summary>
        public static Dictionary<RoomData, (Color, string)> Verdicts(LevelGeometry level, VastuReport report) =>
            level.Rooms.Select(room => (room, finding: report.Of(level.Index, room.Id))).Where(r => r.finding != null)
                .ToDictionary(r => r.room, r => (Color.Lerp(Color.white, VastuStyle.Colour(r.finding.Rating), VerdictTint), VastuStyle.Capital(r.finding.ZoneName)));

        /// <summary>Colours the rooms the sun is in.</summary>
        public static Dictionary<RoomData, (Color, string)> Shades(LevelGeometry level, SunReport report, float minute) =>
            level.Rooms.Select(room => (room, sunny: report.Of(level.Index, room.Id))).Where(r => r.sunny != null)
                .ToDictionary(r => r.room, r => r.sunny.IsSunlit(minute)
                    ? (Color.Lerp(Color.white, SunStyle.Bright, SunTint), "In the sun")
                    : (Theme.Background, "In shade"));

        /// <summary>What the model's label says of a room by Vastu: a dot, and the names of those to look at.</summary>
        public static RoomNote Mark(LevelGeometry level, RoomData room, VastuReport report) =>
            report.Of(level.Index, room.Id) is not { } finding ? null
                : new RoomNote { Colour = VastuStyle.Colour(finding.Rating), Words = finding.Rating == VastuRating.Poor ? finding.Title : null };

        /// <summary>A dot on the model for a room the sun is in.</summary>
        public static RoomNote Mark(LevelGeometry level, RoomData room, SunReport report, float minute) =>
            report.Of(level.Index, room.Id) is { } sunny && sunny.IsSunlit(minute) ? new RoomNote { Colour = SunStyle.Bright } : null;
    }
}
