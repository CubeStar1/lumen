using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>What can be said about a room from the plan around it: its size, its doors and windows, and the furniture in it.</summary>
    public sealed class RoomFacts
    {
        /// <summary>How far past a wall's face to look for the room on that side.</summary>
        const float Reach = 0.2f;

        /// <summary>The room's length and width, longer side first. A room that isn't a rectangle is measured across its widest parts.</summary>
        public Vector2 Size { get; private set; }

        public int Doors { get; private set; }
        public int Windows { get; private set; }
        public IReadOnlyList<FixtureData> Furniture { get; private set; }

        public static RoomFacts Of(RoomData room, LevelGeometry level)
        {
            var outline = Outline(room);
            var openings = level.Walls.SelectMany(wall => wall.Openings.Where(o => Borders(outline, wall, o))).ToList();
            return new RoomFacts
            {
                Size = Measure(outline),
                Windows = openings.Count(o => o.Type == OpeningType.Window),
                Doors = openings.Count(o => o.Type is OpeningType.Door or OpeningType.SlidingDoor),
                Furniture = level.Fixtures.Where(f => PolygonTriangulator.Contains(outline, f.Position.ToVector2())).ToList(),
            };
        }

        /// <summary>The room at a point of a level's floor, or null.</summary>
        public static RoomData RoomAt(LevelGeometry level, Vector2 point) =>
            level.Rooms.FirstOrDefault(room => PolygonTriangulator.Contains(Outline(room), point));

        public static List<Vector2> Outline(RoomData room) => room.Polygon.Select(p => p.ToVector2()).ToList();

        static bool Borders(IReadOnlyList<Vector2> outline, WallData wall, OpeningData opening)
        {
            var start = wall.Start.ToVector2();
            var along = (wall.End.ToVector2() - start).normalized;
            var side = new Vector2(-along.y, along.x) * (wall.Thickness / 2f + Reach);
            var middle = start + along * opening.Offset;
            return PolygonTriangulator.Contains(outline, middle + side) || PolygonTriangulator.Contains(outline, middle - side);
        }

        /// <summary>The length and width of the smallest rectangle round an outline, tried along each of its edges.</summary>
        public static Vector2 Measure(IReadOnlyList<Vector2> outline)
        {
            var best = Vector2.zero;
            var bestArea = float.MaxValue;
            for (var i = 0; i < outline.Count; i++)
            {
                var along = (outline[(i + 1) % outline.Count] - outline[i]).normalized;
                if (along == Vector2.zero)
                    continue;
                var across = new Vector2(-along.y, along.x);
                var length = Span(outline.Select(p => Vector2.Dot(p, along)));
                var width = Span(outline.Select(p => Vector2.Dot(p, across)));
                if (length * width >= bestArea)
                    continue;
                bestArea = length * width;
                best = new Vector2(Mathf.Max(length, width), Mathf.Min(length, width));
            }
            return best;
        }

        static float Span(IEnumerable<float> values)
        {
            var (min, max) = (float.MaxValue, float.MinValue);
            foreach (var value in values)
                (min, max) = (Mathf.Min(min, value), Mathf.Max(max, value));
            return max - min;
        }
    }
}
