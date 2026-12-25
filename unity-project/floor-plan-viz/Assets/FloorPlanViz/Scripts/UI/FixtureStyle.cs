using System.Linq;
using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>What pieces of furniture are called in lists.</summary>
    public static class FixtureStyle
    {
        public static string Name(FixtureType type) => type switch
        {
            FixtureType.Other => "Other piece",
            FixtureType.BedSingle => "Single bed",
            FixtureType.BedDouble => "Double bed",
            FixtureType.Nightstand => "Bedside table",
            FixtureType.TvUnit => "TV unit",
            _ => Spaced(type.ToString()),
        };

        /// <summary>"KitchenCounter" becomes "Kitchen counter".</summary>
        static string Spaced(string name) =>
            name[0] + string.Concat(name.Skip(1).Select(c => char.IsUpper(c) ? $" {char.ToLowerInvariant(c)}" : c.ToString()));
    }
}
