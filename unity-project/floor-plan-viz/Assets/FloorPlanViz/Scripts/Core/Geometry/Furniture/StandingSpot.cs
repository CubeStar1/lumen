using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Finds somewhere to stand in a furnished room.</summary>
    public static class StandingSpot
    {
        const float Clearance = 0.35f;
        const float Step = 0.2f;
        const float HalfView = 38f;
        const int Headings = 24;

        /// <summary>The clear floor nearest the middle of the room, or the middle itself if there is none.</summary>
        public static Vector2 In(RoomData room, IReadOnlyList<FixtureData> fixtures)
        {
            var centre = room.Centroid.ToVector2();
            var outline = room.Polygon.Select(p => p.ToVector2()).ToList();
            var obstacles = fixtures.Where(f => f.Type.IsObstacle()).ToList();
            bool IsClear(Vector2 p) => IsInside(outline, p) && obstacles.All(f => !f.Contains(p, Clearance));

            if (outline.Count < 3 || IsClear(centre))
                return centre;
            var min = outline.Aggregate(Vector2.Min);
            var max = outline.Aggregate(Vector2.Max);
            var best = centre;
            var bestDistance = float.MaxValue;
            for (var x = min.x + Step; x < max.x; x += Step)
            for (var y = min.y + Step; y < max.y; y += Step)
            {
                var p = new Vector2(x, y);
                var distance = (p - centre).sqrMagnitude;
                if (distance < bestDistance && IsClear(p))
                    (best, bestDistance) = (p, distance);
            }
            return best;
        }

        /// <summary>The heading, in degrees clockwise from plan +y, that takes in the most furniture, or looks to the farthest corner of a bare room.</summary>
        public static float Outlook(RoomData room, Vector2 spot, IReadOnlyList<FixtureData> fixtures)
        {
            var outline = room.Polygon.Select(p => p.ToVector2()).ToList();
            var inView = fixtures.Where(f => PolygonTriangulator.Contains(outline, f.Position.ToVector2())).ToList();
            if (inView.Count == 0)
                return Heading(outline.Select(p => p - spot).OrderByDescending(v => v.sqrMagnitude).FirstOrDefault());
            return Enumerable.Range(0, Headings).Select(i => i * 360f / Headings).OrderByDescending(heading => inView.Sum(f => Presence(f, spot, heading))).First();
        }

        static float Heading(Vector2 view) => Mathf.Atan2(view.x, view.y) * Mathf.Rad2Deg;

        /// <summary>How much a piece adds to a view: more when wide and near the middle of it, nothing when out of sight.</summary>
        static float Presence(FixtureData fixture, Vector2 spot, float heading)
        {
            var angle = Mathf.Abs(Mathf.DeltaAngle(heading, Heading(fixture.Position.ToVector2() - spot)));
            return angle > HalfView ? 0f : (1f + fixture.Width) * Mathf.Cos(angle * Mathf.Deg2Rad);
        }

        /// <summary>Whether a point is in the room and an arm's length from its walls.</summary>
        static bool IsInside(IReadOnlyList<Vector2> outline, Vector2 p)
        {
            var inside = false;
            for (var i = 0; i < outline.Count; i++)
            {
                var (a, b) = (outline[i], outline[(i + 1) % outline.Count]);
                var along = b - a;
                var nearest = a + along * Mathf.Clamp01(Vector2.Dot(p - a, along) / Mathf.Max(along.sqrMagnitude, 1e-6f));
                if (Vector2.Distance(p, nearest) < Clearance)
                    return false;
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
