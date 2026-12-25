using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>What furniture some levels of a plan have, where it came from, and how many living spaces are still empty.</summary>
    public readonly struct FurnitureSummary
    {
        /// <summary>Part of the warning the server adds to a plan whose furniture it failed to read.</summary>
        const string ReadFailure = "furniture could not be read";

        public readonly int OnPlan;
        public readonly int Suggested;
        public readonly int EmptyRooms;
        public readonly bool ReadFailed;

        public FurnitureSummary(IReadOnlyCollection<LevelGeometry> levels, IEnumerable<string> warnings)
        {
            var fixtures = levels.SelectMany(l => l.Fixtures).ToList();
            Suggested = fixtures.Count(f => f.Source == FixtureSource.Suggested);
            OnPlan = fixtures.Count - Suggested;
            EmptyRooms = levels.SelectMany(l => l.Rooms).Count(r => r.Furnishable);
            ReadFailed = OnPlan == 0 && warnings.Any(w => w.Contains(ReadFailure, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Whether to offer furniture for a plan that came without any.</summary>
        public bool IsBare => OnPlan + Suggested == 0 && EmptyRooms > 0;

        public string Status
        {
            get
            {
                var parts = new List<string>();
                if (OnPlan > 0)
                    parts.Add($"{Pieces(OnPlan)} on your plan");
                if (Suggested > 0)
                    parts.Add(OnPlan > 0 ? $"{Suggested} suggested by AI" : $"{Pieces(Suggested)} suggested by AI");
                if (parts.Count == 0)
                    parts.Add(ReadFailed ? "Furniture couldn't be read" : "No furniture");
                if (EmptyRooms > 0)
                    parts.Add(EmptyRooms == 1 ? "1 empty room" : $"{EmptyRooms} empty rooms");
                return string.Join(" · ", parts);
            }
        }

        public static string Pieces(int count) => count == 1 ? "1 piece" : $"{count} pieces";
    }
}
