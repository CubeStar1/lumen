using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>How changes to a plan look and read.</summary>
    public static class ChangeStyle
    {
        /// <summary>Icons by a word that a change's label has in it. The first that fits is used.</summary>
        static readonly (string word, string icon)[] Pictures =
        {
            ("window", Icons.Window), ("door", Icons.DoorFront), ("bed", Icons.Bed), ("wardrobe", Icons.Wardrobe), ("desk", Icons.Desk),
            ("office chair", Icons.ChairAlt), ("sofa", Icons.Weekend), ("armchair", Icons.Chair), ("chair", Icons.ChairAlt), ("tv", Icons.Tv),
            ("table", Icons.Table), ("counter", Icons.Countertops), ("island", Icons.Countertops), ("stove", Icons.Countertops),
            ("sink", Icons.Countertops), ("fridge", Icons.Kitchen), ("toilet", Icons.Wc), ("washbasin", Icons.Bathtub), ("bathtub", Icons.Bathtub),
            ("shower", Icons.Shower), ("washing", Icons.Washer), ("plant", Icons.Florist), ("car", Icons.Car),
        };

        public static Color Colour(ChangeKind kind) => kind switch
        {
            ChangeKind.Added => Theme.Green,
            ChangeKind.Removed => Theme.Red,
            _ => Theme.Accent,
        };

        public static string Icon(PlanChange change)
        {
            var label = change.Label.ToLowerInvariant();
            foreach (var (word, icon) in Pictures)
                if (label.Contains(word))
                    return icon;
            return change.Kind switch
            {
                ChangeKind.Added => Icons.Add,
                ChangeKind.Removed => Icons.Close,
                _ => Icons.Edit,
            };
        }

        /// <summary>How much changed: "3 added", "2 added, 1 removed".</summary>
        public static string Tally(IEnumerable<PlanChange> changes) =>
            string.Join(", ", changes.GroupBy(c => c.Kind).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}"));

        /// <summary>What changed, in one line: "Desk and office chair added".</summary>
        public static string Line(IReadOnlyList<PlanChange> changes)
        {
            const int most = 2;
            if (changes.Count > most || changes.Select(c => c.Kind).Distinct().Count() > 1)
                return Tally(changes);
            var names = changes.Select((c, i) => i == 0 ? c.Label : c.Label.ToLowerInvariant());
            var line = string.Join(" and ", names);
            return changes[0].Kind == ChangeKind.Changed ? line : $"{line} {changes[0].Kind.ToString().ToLowerInvariant()}";
        }
    }
}
