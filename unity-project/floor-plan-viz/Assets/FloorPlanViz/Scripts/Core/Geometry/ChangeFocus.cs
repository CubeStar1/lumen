using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Where to look to see how a room differs between two versions of a plan, and which spots to point out there.</summary>
    public sealed class ChangeFocus
    {
        /// <summary>How far a piece has to have gone, in metres, to count as moved.</summary>
        const float Moved = 0.15f;
        const float Surroundings = 1.1f;
        const float ClosestLook = 1.6f;
        const float EyeLevel = 0.7f;
        const float Clearance = 6f;
        const float LowestPitch = 40f;
        const float HighestPitch = 76f;
        const int Sides = 24;

        /// <summary>How far to either side of the middle of the picture a wall could still get in the way, in degrees.</summary>
        const float HalfView = 24f;

        /// <summary>Something that was added, taken away or moved.</summary>
        public readonly struct Spot
        {
            public readonly Vector3 Point;
            public readonly ChangeKind Kind;

            public Spot(Vector3 point, ChangeKind kind) => (Point, Kind) = (point, kind);
        }

        /// <summary>The point to look at, in the plan's metres above its level's floor.</summary>
        public Vector3 Centre { get; private set; }

        /// <summary>How far around the point has to be in view.</summary>
        public float Radius { get; private set; }

        /// <summary>The way to look, in degrees clockwise from the plan's up.</summary>
        public float Yaw { get; private set; }

        /// <summary>How far down to look, in degrees.</summary>
        public float Pitch { get; private set; }

        public IReadOnlyList<Spot> Spots { get; private set; }

        /// <summary>Looks at what became different about a room, or at all of it when no furniture did.</summary>
        public static ChangeFocus Of(LevelGeometry before, LevelGeometry after, RoomData room)
        {
            var outline = RoomFacts.Outline(room);
            var spots = Compare(In(before, outline), In(after, outline)).ToList();
            var (min, max) = (outline.Aggregate(Vector2.Min), outline.Aggregate(Vector2.Max));
            var widest = (max - min).magnitude / 2f;
            var middle = (min + max) / 2f;
            var radius = widest;
            if (spots.Count > 0)
            {
                var places = spots.Select(s => new Vector2(s.Point.x, s.Point.z)).ToList();
                middle = (places.Aggregate(Vector2.Min) + places.Aggregate(Vector2.Max)) / 2f;
                radius = Mathf.Min(widest, Mathf.Max(ClosestLook, places.Max(p => (p - middle).magnitude) + Surroundings));
            }
            var (yaw, depth) = Deepest(outline, middle);
            var pitch = Mathf.Atan2(after.Height - EyeLevel, Mathf.Max(depth, 0.1f)) * Mathf.Rad2Deg + Clearance;
            return new ChangeFocus
            {
                Centre = new Vector3(middle.x, EyeLevel, middle.y),
                Radius = radius,
                Yaw = yaw,
                Pitch = Mathf.Clamp(pitch, LowestPitch, HighestPitch),
                Spots = spots,
            };
        }

        static Dictionary<string, FixtureData> In(LevelGeometry level, IReadOnlyList<Vector2> outline) =>
            level == null ? new Dictionary<string, FixtureData>()
                : level.Fixtures.Where(f => PolygonTriangulator.Contains(outline, f.Position.ToVector2())).ToDictionary(f => f.Id);

        static IEnumerable<Spot> Compare(IReadOnlyDictionary<string, FixtureData> before, IReadOnlyDictionary<string, FixtureData> after)
        {
            foreach (var (id, piece) in after)
            {
                if (!before.TryGetValue(id, out var earlier))
                    yield return Mark(piece, ChangeKind.Added);
                else if ((earlier.Position.ToVector2() - piece.Position.ToVector2()).magnitude > Moved)
                    yield return Mark(piece, ChangeKind.Changed);
            }
            foreach (var (id, piece) in before)
                if (!after.ContainsKey(id))
                    yield return Mark(piece, ChangeKind.Removed);
        }

        static Spot Mark(FixtureData piece, ChangeKind kind) => new(piece.Position.ToWorld(piece.Height * 0.6f), kind);

        /// <summary>The way to look from where the room reaches furthest from a point, so its walls stay out of the picture.</summary>
        static (float yaw, float depth) Deepest(IReadOnlyList<Vector2> outline, Vector2 from) =>
            Enumerable.Range(0, Sides).Select(i => i * 360f / Sides)
                .Select(yaw => (yaw, depth: new[] { -HalfView, 0f, HalfView }.Min(aside => Reach(outline, from, -Bearing.Towards(yaw + aside)))))
                .Aggregate((best, next) => next.depth > best.depth ? next : best);

        /// <summary>How far a room goes from a point in a direction.</summary>
        static float Reach(IReadOnlyList<Vector2> outline, Vector2 from, Vector2 way)
        {
            var nearest = float.MaxValue;
            for (var i = 0; i < outline.Count; i++)
            {
                var a = outline[i];
                var edge = outline[(i + 1) % outline.Count] - a;
                var across = Cross(way, edge);
                if (Mathf.Abs(across) < 1e-5f)
                    continue;
                var distance = Cross(a - from, edge) / across;
                var along = Cross(a - from, way) / across;
                if (distance > 0f && along is >= 0f and <= 1f)
                    nearest = Mathf.Min(nearest, distance);
            }
            return nearest < float.MaxValue ? nearest : 0f;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
