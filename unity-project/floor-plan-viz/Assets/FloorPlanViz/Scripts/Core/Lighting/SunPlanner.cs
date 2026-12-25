using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Lighting
{
    /// <summary>Picks a time of day for a plan: a low sun that shines in through the windows of its largest room.</summary>
    public static class SunPlanner
    {
        const float Elevation = 34f;
        const float Slant = 32f;
        const float RoomProbe = 0.4f;

        /// <summary>The direction towards the sun in plan space.</summary>
        public static Vector3 Towards(BuildingGeometry geometry)
        {
            var level = geometry.Ground;
            var facing = level.Rooms.Where(r => !r.Outdoor).OrderByDescending(r => r.Area)
                .Select(room => WindowSide(level, room)).FirstOrDefault(side => side != Vector2.zero);
            if (facing == Vector2.zero)
                facing = Vector2.down;
            var flat = Quaternion.Euler(0f, Slant, 0f) * new Vector3(facing.x, 0f, facing.y);
            return (flat.normalized * Mathf.Cos(Elevation * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(Elevation * Mathf.Deg2Rad)).normalized;
        }

        /// <summary>The way out through a room's widest outside window, or zero if it has none.</summary>
        static Vector2 WindowSide(LevelGeometry level, RoomData room)
        {
            var outline = room.Polygon.Select(p => p.ToVector2()).ToList();
            var (best, width) = (Vector2.zero, 0f);
            OpeningMeshBuilder.Each(level.Walls, o => o is OpeningType.Window or OpeningType.SlidingDoor, (frame, opening) =>
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var reach = side * (frame.Thickness / 2f + RoomProbe);
                    var outside = frame.Wall.Plan(frame.Offset, -reach);
                    var leadsOut = !level.Rooms.Any(r => !r.Outdoor && PolygonTriangulator.Contains(r.Polygon.Select(p => p.ToVector2()).ToList(), outside));
                    if (leadsOut && opening.Width > width && PolygonTriangulator.Contains(outline, frame.Wall.Plan(frame.Offset, reach)))
                        (best, width) = (-side * frame.Wall.Normal, opening.Width);
                }
            });
            return best;
        }
    }
}
