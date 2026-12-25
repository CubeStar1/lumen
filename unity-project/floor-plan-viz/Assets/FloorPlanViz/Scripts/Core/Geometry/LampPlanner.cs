using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>A ceiling light, at a plan position on its level.</summary>
    public readonly struct Lamp
    {
        public readonly Vector2 Position;

        /// <summary>Hangs low over a table, rather than sitting flush with the ceiling.</summary>
        public readonly bool Pendant;

        public Lamp(Vector2 position, bool pendant)
        {
            Position = position;
            Pendant = pendant;
        }
    }

    /// <summary>Lights every indoor room: a pendant over a dining table, otherwise flush lights spaced along the room.</summary>
    public static class LampPlanner
    {
        const float Spacing = 3f;
        const float WallClearance = 0.3f;

        public static List<Lamp> Plan(LevelGeometry level) => level.Rooms.Where(r => !r.Outdoor).SelectMany(room => InRoom(room, level)).ToList();

        static IEnumerable<Lamp> InRoom(RoomData room, LevelGeometry level)
        {
            var outline = room.Polygon.Select(p => p.ToVector2()).ToList();
            var tables = level.Fixtures.Where(f => f.Type == FixtureType.DiningTable && PolygonTriangulator.Contains(outline, f.Position.ToVector2())).ToList();
            foreach (var table in tables)
                yield return new Lamp(table.Position.ToVector2(), pendant: true);
            if (tables.Count > 0 && room.Type == RoomType.Dining)
                yield break;

            var min = outline.Aggregate(Vector2.Min);
            var size = outline.Aggregate(Vector2.Max) - min;
            var (columns, rows) = (Mathf.Max(1, Mathf.RoundToInt(size.x / Spacing)), Mathf.Max(1, Mathf.RoundToInt(size.y / Spacing)));
            for (var x = 0; x < columns; x++)
            for (var y = 0; y < rows; y++)
            {
                var point = min + Vector2.Scale(size, new Vector2((x + 0.5f) / columns, (y + 0.5f) / rows));
                if (HasClearance(outline, point) && tables.All(t => !t.Contains(point, 0.6f)))
                    yield return new Lamp(point, pendant: false);
            }
        }

        static bool HasClearance(List<Vector2> outline, Vector2 point) =>
            new[] { Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right }
                .All(offset => PolygonTriangulator.Contains(outline, point + offset * WallClearance));
    }
}
