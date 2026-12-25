using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>
    /// Sorts out walls that lie on top of each other. A plan read from a photo often lists the same stretch of wall twice, once whole and once
    /// with its door, and the whole copy would fill the doorway and flicker against its frame.
    /// </summary>
    public static class WallTidier
    {
        const float MaxAngle = 4f;
        const float MinStub = 0.06f;
        const float SameOpening = 0.5f;
        const float MinOpening = 0.25f;

        /// <summary>A stretch along a line, in metres from its start.</summary>
        readonly struct Span
        {
            public readonly float From;
            public readonly float To;

            public Span(float from, float to)
            {
                From = Mathf.Min(from, to);
                To = Mathf.Max(from, to);
            }

            public float Length => To - From;
            public float Middle => (From + To) / 2f;

            public float Shared(Span other) => Mathf.Min(To, other.To) - Mathf.Max(From, other.From);

            public static Span Of(OpeningData opening) => new(opening.Offset - opening.Width / 2f, opening.Offset + opening.Width / 2f);
        }

        /// <summary>
        /// Keeps the tallest, thickest and longest wall of each overlapping set whole, trims the others to the parts it doesn't cover, and moves
        /// their openings into it.
        /// </summary>
        public static List<WallData> Tidy(IEnumerable<WallData> walls)
        {
            var kept = new List<WallData>();
            foreach (var wall in walls.Select(Copy).OrderByDescending(w => w.Height).ThenByDescending(w => w.Thickness).ThenByDescending(Length))
            {
                var parts = new List<WallData> { wall };
                foreach (var other in kept.ToList())
                    parts = parts.SelectMany(part => Trim(part, other)).ToList();
                kept.AddRange(parts);
            }
            foreach (var wall in kept)
            foreach (var other in kept.Where(o => o != wall))
                PierceBeside(wall, other);
            return kept;
        }

        /// <summary>What is left of a wall once the part inside <paramref name="cover"/> is taken away.</summary>
        static IEnumerable<WallData> Trim(WallData wall, WallData cover)
        {
            var length = Length(wall);
            if (!TryProject(cover, wall, out var span, out var distance) || distance > cover.Thickness / 2f || span.Shared(new Span(0f, length)) < MinStub)
                return new[] { wall };

            var (from, to) = (span.From, span.To);
            var openings = wall.Openings.ToLookup(o => span.Shared(Span.Of(o)) > o.Width / 2f);
            foreach (var opening in openings[true])
            {
                Transfer(opening, wall, cover);
                (from, to) = (Mathf.Min(from, Span.Of(opening).From), Mathf.Max(to, Span.Of(opening).To));
            }

            return new[] { new Span(0f, Mathf.Max(0f, from)), new Span(Mathf.Min(length, to), length) }
                .Where(rest => rest.Length > MinStub)
                .Select((rest, i) => Section(wall, rest, openings[false], $"{wall.Id}{(i == 0 ? "" : "b")}"));
        }

        /// <summary>Opens <paramref name="cover"/> where the wall it hides has an opening, unless it is already open there.</summary>
        static void Transfer(OpeningData opening, WallData wall, WallData cover)
        {
            var frame = new WallFrame(wall);
            var target = new WallFrame(cover);
            var middle = Vector2.Dot(frame.Plan(opening.Offset) - target.Start, target.Direction);
            var moved = new Span(Mathf.Max(0f, middle - opening.Width / 2f), Mathf.Min(target.Length, middle + opening.Width / 2f));
            if (moved.Length < MinOpening || cover.Openings.Any(o => Span.Of(o).Shared(moved) > SameOpening * Mathf.Min(o.Width, moved.Length)))
                return;
            cover.Openings.Add(Resize(opening, moved, cover));
        }

        /// <summary>
        /// Where two walls only partly overlap, opens the second wherever the first has a doorway or window. Walls are drawn half their thickness
        /// longer than they are, so one that merely ends beside a doorway counts too.
        /// </summary>
        static void PierceBeside(WallData wall, WallData beside)
        {
            var drawn = new Span(-beside.Thickness / 2f, Length(beside) + beside.Thickness / 2f);
            if (!TryProject(wall, beside, out var span, out var distance) || distance > (wall.Thickness + beside.Thickness) / 2f || span.Shared(drawn) <= 0f)
                return;
            var frame = new WallFrame(wall);
            var target = new WallFrame(beside);
            foreach (var opening in wall.Openings.Where(o => o.Type != OpeningType.Opening).ToList())
            {
                var middle = Vector2.Dot(frame.Plan(opening.Offset) - target.Start, target.Direction);
                var hole = new Span(Mathf.Max(drawn.From, middle - opening.Width / 2f), Mathf.Min(drawn.To, middle + opening.Width / 2f));
                if (middle + opening.Width / 2f - drawn.From < MinStub || drawn.To - (middle - opening.Width / 2f) < MinStub || beside.Openings.Any(o => Span.Of(o).Shared(hole) > SameOpening * Mathf.Min(o.Width, hole.Length)))
                    continue;
                var gap = Resize(opening, hole, beside);
                gap.Type = OpeningType.Opening;
                beside.Openings.Add(gap);
            }
        }

        /// <summary>Where a wall lies along another's line, and how far to the side. False when they aren't parallel.</summary>
        static bool TryProject(WallData wall, WallData onto, out Span span, out float distance)
        {
            var (frame, line) = (new WallFrame(wall), new WallFrame(onto));
            var (start, end) = (frame.Start - line.Start, frame.Plan(frame.Length) - line.Start);
            span = new Span(Vector2.Dot(start, line.Direction), Vector2.Dot(end, line.Direction));
            distance = Mathf.Abs(Vector2.Dot((start + end) / 2f, line.Normal));
            var turn = Vector2.Angle(frame.Direction, line.Direction);
            return Mathf.Min(turn, 180f - turn) < MaxAngle;
        }

        static WallData Section(WallData wall, Span span, IEnumerable<OpeningData> openings, string id)
        {
            var frame = new WallFrame(wall);
            var section = Copy(wall);
            section.Id = id;
            section.Start = Point(frame.Plan(span.From));
            section.End = Point(frame.Plan(span.To));
            section.Openings = openings.Where(o => o.Offset > span.From && o.Offset < span.To).Select(o =>
            {
                var part = new Span(Mathf.Max(0f, Span.Of(o).From - span.From), Mathf.Min(span.Length, Span.Of(o).To - span.From));
                return Resize(o, part, wall);
            }).ToList();
            return section;
        }

        static OpeningData Resize(OpeningData opening, Span span, WallData wall) => new()
        {
            Id = opening.Id,
            Type = opening.Type,
            Offset = span.Middle,
            Width = span.Length,
            Sill = opening.Sill,
            Head = Mathf.Min(opening.Head, wall.Height),
        };

        static WallData Copy(WallData wall) => new()
        {
            Id = wall.Id,
            Start = wall.Start,
            End = wall.End,
            Kind = wall.Kind,
            Thickness = wall.Thickness,
            Height = wall.Height,
            Exterior = wall.Exterior,
            Openings = wall.Openings.ToList(),
        };

        static float Length(WallData wall) => Vector2.Distance(wall.Start.ToVector2(), wall.End.ToVector2());

        static PlanPoint Point(Vector2 p) => new() { X = p.x, Y = p.y };
    }
}
