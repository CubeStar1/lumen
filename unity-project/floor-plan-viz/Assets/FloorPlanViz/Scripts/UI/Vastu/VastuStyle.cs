using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>How the verdicts of Vastu look and read.</summary>
    public static class VastuStyle
    {
        public static Color Colour(VastuRating rating) => rating switch
        {
            VastuRating.Good => Theme.Green,
            VastuRating.Fair => Theme.Orange,
            _ => Theme.Red,
        };

        public static string Icon(VastuRating rating) => rating switch
        {
            VastuRating.Good => Icons.CheckCircle,
            VastuRating.Fair => Icons.RemoveCircle,
            _ => Icons.Error,
        };

        /// <summary>What places with a verdict are listed under.</summary>
        public static string Title(VastuRating rating) => rating switch
        {
            VastuRating.Good => "Favourable",
            VastuRating.Fair => "Acceptable",
            _ => "To look at",
        };

        /// <summary>The order verdicts are listed in, from those that ask for something to be done.</summary>
        public static int Urgency(VastuRating rating) => rating switch
        {
            VastuRating.Poor => 0,
            VastuRating.Fair => 1,
            _ => 2,
        };

        /// <summary>The home in a few words.</summary>
        public static string Headline(VastuReport report) =>
            report.Findings.Count == 0 ? "Nothing to check"
            : report.Count(VastuRating.Good) == report.Findings.Count ? "In full harmony"
            : report.Count(VastuRating.Poor) == 0 ? "In harmony"
            : report.Count(VastuRating.Poor) * 4 <= report.Findings.Count ? "Mostly in harmony"
            : "Room for improvement";

        public static string Tally(VastuReport report)
        {
            var parts = new List<string>();
            void Add(VastuRating rating, string word)
            {
                if (report.Count(rating) is var count and > 0)
                    parts.Add($"{count} {word}");
            }
            Add(VastuRating.Good, "favourable");
            Add(VastuRating.Fair, "acceptable");
            var fine = string.Join(", ", parts);
            return report.Count(VastuRating.Poor) is var poor and > 0 ? $"{fine}{(fine.Length > 0 ? "\n" : "")}{poor} to look at" : fine;
        }

        /// <summary>Which way the home lies: "Main door faces north · 356°".</summary>
        public static string Direction(VastuReport report)
        {
            var bearing = Bearing.Normal(report.Top.Value + (report.Entrance?.Facing ?? 0f));
            var subject = report.Entrance == null ? "Top of the drawing" : "Main door";
            return $"{subject} faces {Bearing.Name(bearing).ToLowerInvariant()} · {Mathf.RoundToInt(bearing) % 360}°";
        }

        /// <summary>One line about a place: "South-west · better in the west".</summary>
        public static string Line(VastuFinding finding)
        {
            var place = finding.Room == null ? $"Opens {finding.ZoneName}" : Capital(finding.ZoneName);
            return finding.Rating switch
            {
                VastuRating.Good => $"{place} · favourable",
                VastuRating.Fair => $"{place} · acceptable",
                _ => $"{place} · better {Better(finding)}",
            };
        }

        /// <summary>The verdict on one place, in a sentence.</summary>
        public static string Verdict(VastuFinding finding)
        {
            var subject = finding.Room == null ? "The main door opens to the" : $"{Capital(Named(finding))} is in the";
            return finding.Rating switch
            {
                VastuRating.Good => $"{subject} {finding.ZoneName}, a favourable place for it.",
                VastuRating.Fair => $"{subject} {finding.ZoneName}, which is acceptable.",
                _ => $"{subject} {finding.ZoneName}, which Vastu advises against.",
            };
        }

        /// <summary>What to ask the assistant for, to put a place right.</summary>
        public static string Request(VastuFinding finding) => finding.Room == null
            ? "Can the main door be better placed by Vastu?"
            : $"Find a better place for {Named(finding)} by Vastu";

        /// <summary>A place in a sentence: "the bathroom", but "Bedroom 2".</summary>
        static string Named(VastuFinding finding) =>
            finding.Title.Equals(finding.Subject, StringComparison.OrdinalIgnoreCase) ? $"the {finding.Subject}" : finding.Title;

        public static string Capital(string text) => string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

        static string Better(VastuFinding finding) => (finding.Room == null ? "to the " : "in the ") + finding.Good[0];
    }
}
