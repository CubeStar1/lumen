using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Builds mesh data for a plan at 1 unit = 1 metre, with plan (x, y) at world (x, 0, y).</summary>
    public static class PlanMeshBuilder
    {
        const float RoofThickness = 0.15f;
        const float TileThickness = 0.09f;
        const float CeilingDrop = 0.004f;
        const float FaceOverlap = 0.004f;
        const float LidThickness = 0.2f;
        const float ShadeDrop = 0.12f;
        const float ShadeThickness = 0.5f;
        const float BaseInset = 0.002f;
        const float RailHeight = 0.9f;
        const float RailSize = 0.05f;
        const float BalusterSize = 0.025f;
        const float BalusterSpacing = 0.15f;

        /// <summary>Room floors, with boards and tiles laid along each room's longer side.</summary>
        public static MeshData Floors(IEnumerable<RoomData> rooms)
        {
            var mesh = new MeshData();
            foreach (var room in rooms)
            {
                var outline = Plan(room.Polygon);
                var extent = outline.Aggregate(Vector2.Max) - outline.Aggregate(Vector2.Min);
                mesh.AddPolygon(outline, room.Holes.Select(Plan).ToList(), 0f, faceUp: true, turnUv: extent.y > extent.x);
            }
            return mesh;
        }

        /// <summary>The roofs of a level. Plans saved before the server worked them out have one over each room of their top level.</summary>
        public static List<SlabData> RoofsOf(LevelGeometry level, bool isTop) =>
            level.Roofs.Count > 0 || !isTop
                ? level.Roofs
                : level.Rooms.Where(r => !r.Outdoor).Select(r => new SlabData { Outline = r.Polygon, Thickness = RoofThickness }).ToList();

        /// <summary>The ceilings under a level's roofs, seen only from inside.</summary>
        public static MeshData Ceilings(IEnumerable<SlabData> roofs, float height)
        {
            var mesh = new MeshData();
            foreach (var roof in roofs)
                AddPlate(mesh, roof, height - CeilingDrop, faceUp: false);
            return mesh;
        }

        /// <summary>A solid lid on the roofs, unseen, that keeps sunlight from slipping in where walls meet the ceiling.</summary>
        public static MeshData Lids(IEnumerable<SlabData> roofs, float height)
        {
            var mesh = new MeshData();
            foreach (var roof in roofs)
                mesh.AddPrism(Plan(roof.Outline), height - CeilingDrop, height + LidThickness);
            return mesh;
        }

        /// <summary>A thicker lid that reaches below the top of the walls, for a small model whose shadows are coarse next to it.</summary>
        public static MeshData Shade(IEnumerable<RoomData> rooms, float height)
        {
            var mesh = new MeshData();
            foreach (var room in rooms)
                mesh.AddPrism(Plan(room.Polygon), height - ShadeDrop, height + ShadeThickness);
            return mesh;
        }

        /// <summary>Steps and landings, with the sloping underside that leaves room to walk below.</summary>
        public static MeshData Treads(IEnumerable<StairData> stairs)
        {
            var mesh = new MeshData();
            foreach (var stair in stairs)
            {
                foreach (var step in stair.Steps)
                    mesh.AddWedge(Plan(step.Corners), step.Bottom, step.BottomBack, step.Top);
                foreach (var landing in stair.Landings)
                {
                    mesh.AddPrism(Plan(landing.Polygon), landing.Bottom, landing.Height);
                    mesh.AddPolygon(Plan(landing.Polygon), landing.Bottom, faceUp: false);
                }
            }
            return mesh;
        }

        /// <summary>Balusters along each railing line with a handrail on top.</summary>
        public static MeshData Railings(IEnumerable<StairData> stairs)
        {
            var mesh = new MeshData();
            foreach (var railing in stairs.SelectMany(s => s.Railings))
            {
                var points = railing.Select(p => p.ToWorld()).ToList();
                for (var i = 0; i + 1 < points.Count; i++)
                {
                    var (a, b) = (points[i], points[i + 1]);
                    var flat = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    var count = Mathf.Max(1, Mathf.CeilToInt(flat / BalusterSpacing));
                    for (var k = 0; k < count; k++)
                    {
                        var foot = Vector3.Lerp(a, b, k / (float)count);
                        mesh.AddBar(foot, foot + Vector3.up * RailHeight, BalusterSize);
                    }
                    mesh.AddBar(a + Vector3.up * RailHeight, b + Vector3.up * RailHeight, RailSize);
                }
                if (points.Count > 0)
                    mesh.AddBar(points[^1], points[^1] + Vector3.up * RailHeight, BalusterSize);
            }
            return mesh;
        }

        public static MeshData Columns(IEnumerable<ColumnData> columns)
        {
            var mesh = new MeshData();
            foreach (var column in columns)
                mesh.AddBox(column.Position.ToWorld(column.Height / 2f), Quaternion.identity,
                    new Vector3(column.Size, column.Height, column.Size));
            return mesh;
        }

        /// <summary>The underside of each floor slab and the sides of its stair wells. Its top is the room floors.</summary>
        public static MeshData Slabs(IEnumerable<SlabData> slabs)
        {
            var mesh = new MeshData();
            foreach (var slab in slabs)
            {
                AddPlate(mesh, slab, -slab.Thickness, faceUp: false);
                foreach (var hole in slab.Holes)
                    AddRing(mesh, PolygonTriangulator.Oriented(Plan(hole), counterClockwise: false), -slab.Thickness, 0f);
            }
            return mesh;
        }

        /// <summary>The outer edges of the floor slabs, flush with the walls above and below them.</summary>
        public static MeshData SlabFaces(IEnumerable<SlabData> slabs)
        {
            var mesh = new MeshData();
            foreach (var slab in slabs)
                AddRing(mesh, PolygonTriangulator.Oriented(Plan(slab.Outline), counterClockwise: true), -slab.Thickness - FaceOverlap, FaceOverlap);
            return mesh;
        }

        /// <summary>The top and outer edges of the roofs that rest on a level's walls.</summary>
        public static MeshData Roofs(IEnumerable<SlabData> roofs, float wallHeight)
        {
            var mesh = new MeshData();
            foreach (var roof in roofs)
            {
                AddPlate(mesh, roof, wallHeight + roof.Thickness, faceUp: true);
                AddRing(mesh, PolygonTriangulator.Oriented(Plan(roof.Outline), counterClockwise: true), wallHeight, wallHeight + roof.Thickness);
            }
            return mesh;
        }

        /// <summary>A board under the whole plan, its top just below the floors.</summary>
        public static MeshData Base(PlanBounds bounds, float margin, float thickness)
        {
            var size = bounds.Size + Vector2.one * (margin * 2f);
            var centre = (bounds.Min.ToVector2() + bounds.Max.ToVector2()) / 2f;
            var mesh = new MeshData();
            mesh.AddBox(new Vector3(centre.x, -BaseInset - thickness / 2f, centre.y), Quaternion.identity,
                new Vector3(size.x, thickness, size.y));
            return mesh;
        }

        public static MeshData Ground(PlanBounds bounds, float margin, float height)
        {
            var min = bounds.Min.ToVector2() - Vector2.one * margin;
            var max = bounds.Max.ToVector2() + Vector2.one * margin;
            var mesh = new MeshData();
            mesh.AddPatch(2, 2, (column, row) => new SurfacePoint(new Vector3(Mathf.Lerp(min.x, max.x, column), height, Mathf.Lerp(min.y, max.y, row)),
                Vector3.up, new Vector2(column, row) * 2f - Vector2.one));
            return mesh;
        }

        /// <summary>The slopes of pitched roofs, with their undersides and the boards along their edges.</summary>
        public static MeshData PitchedRoofs(IEnumerable<RoofPlaneData> planes)
        {
            var mesh = new MeshData();
            var drop = Vector3.down * TileThickness;
            foreach (var corners in planes.Select(p => p.Corners.Select(c => c.ToWorld()).ToList()))
            {
                mesh.AddSlope(corners, faceUp: true);
                mesh.AddSlope(corners.Select(c => c + drop).ToList(), faceUp: false);
                for (var i = 0; i < corners.Count; i++)
                {
                    var (a, b) = (corners[i], corners[(i + 1) % corners.Count]);
                    mesh.AddQuad(a, b, b + drop, a + drop);
                }
            }
            return mesh;
        }

        static void AddPlate(MeshData mesh, SlabData slab, float height, bool faceUp) =>
            mesh.AddPolygon(PolygonTriangulator.Oriented(Plan(slab.Outline), counterClockwise: true),
                slab.Holes.Select(h => (IReadOnlyList<Vector2>)PolygonTriangulator.Oriented(Plan(h), counterClockwise: false)).ToList(), height, faceUp);

        static void AddRing(MeshData mesh, IReadOnlyList<Vector2> ring, float bottom, float top)
        {
            for (var i = 0; i < ring.Count; i++)
                mesh.AddSide(ring[i], ring[(i + 1) % ring.Count], bottom, top);
        }

        static List<Vector2> Plan(IEnumerable<PlanPoint> points) => points.Select(p => p.ToVector2()).ToList();
    }
}
