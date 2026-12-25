using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    /// <summary>Two faces in one plane that look the same way flicker as the camera moves. These tests keep the parts of a wall out of each other's planes.</summary>
    public sealed class OpeningMeshTests
    {
        const float SamePlane = 0.001f;
        const float MinArea = 1e-4f;

        static LevelGeometry Level(OpeningType type, float width) => new()
        {
            Height = 3f,
            Walls = new List<WallData>
            {
                new()
                {
                    Start = new PlanPoint { X = 0f, Y = 0f },
                    End = new PlanPoint { X = 5f, Y = 0f },
                    Thickness = 0.15f,
                    Height = 3f,
                    Exterior = true,
                    Openings = new List<OpeningData>
                    {
                        new() { Type = type, Offset = 2f, Width = width, Sill = type == OpeningType.Window ? 0.9f : 0f, Head = 2.1f },
                    },
                },
            },
            Rooms = new List<RoomData> { Room(0f, 3f, RoomType.Bedroom), Room(-3f, 0f, RoomType.Hallway) },
        };

        static RoomData Room(float fromY, float toY, RoomType type) => new()
        {
            Type = type,
            Polygon = new List<PlanPoint> { At(0f, fromY), At(5f, fromY), At(5f, toY), At(0f, toY) },
        };

        static PlanPoint At(float x, float y) => new() { X = x, Y = y };

        [TestCase(OpeningType.Door, 0.9f)]
        [TestCase(OpeningType.Door, 1.6f)]
        [TestCase(OpeningType.SlidingDoor, 2f)]
        [TestCase(OpeningType.Window, 0.8f)]
        [TestCase(OpeningType.Window, 1.8f)]
        public void NoTwoPartsShareAVisiblePlane(OpeningType type, float width)
        {
            var level = Level(type, width);
            var walls = WallMeshBuilder.Build(level);
            var parts = new Dictionary<string, List<Quad>>
            {
                ["wall"] = Flat(walls.Interior).Concat(Flat(walls.Exterior)).ToList(),
                ["trim"] = Flat(OpeningMeshBuilder.Trim(level.Walls)),
                ["sash"] = Flat(OpeningMeshBuilder.Sashes(level.Walls)),
                ["pane"] = Flat(OpeningMeshBuilder.Panes(level.Walls)),
                ["skirting"] = Flat(walls.Skirting),
                ["threshold"] = Flat(OpeningMeshBuilder.Thresholds(level.Walls)),
            };

            foreach (var (name, quads) in parts)
            foreach (var (other, others) in parts.Where(p => string.CompareOrdinal(p.Key, name) > 0))
            foreach (var a in quads)
            foreach (var b in others)
                Assert.IsFalse(a.Fights(b) && !IsBuried(level, a), $"{name} and {other} share the plane of {a.Centre:F3} facing {a.Normal}");
        }

        /// <summary>Whether a face looks straight into solid wall or the floor, like the back of a skirting board, so nobody can see it.</summary>
        static bool IsBuried(LevelGeometry level, Quad face)
        {
            var wall = level.Walls.Single();
            var front = face.Centre + face.Normal * 0.005f;
            return front.y < 0f || Mathf.Abs(front.z) < wall.Thickness / 2f && WallSlicer.Slice(wall).Any(piece =>
                front.x + wall.Thickness / 2f > piece.From && front.x + wall.Thickness / 2f < piece.To && front.y > piece.Bottom && front.y < piece.Top);
        }

        [Test]
        public void DoorsOpenIntoTheRoomRatherThanTheHallway()
        {
            var leaf = DoorPlanner.Plan(Level(OpeningType.Door, 0.9f)).Single();
            var open = leaf.Hinge + leaf.Closed * Quaternion.Euler(0f, leaf.Swing, 0f) * (Vector3.right * leaf.Size.x);

            Assert.Greater(open.z, 0.5f);
        }

        [Test]
        public void ClosedDoorsFillTheirDoorway()
        {
            foreach (var (type, width, count) in new[] { (OpeningType.Door, 0.9f, 1), (OpeningType.Door, 1.6f, 2), (OpeningType.SlidingDoor, 2f, 2) })
            {
                var leaves = DoorPlanner.Plan(Level(type, width));
                var ends = leaves.SelectMany(l => new[] { l.Hinge.x, (l.Hinge + l.Closed * (Vector3.right * l.Size.x)).x }).ToList();

                Assert.AreEqual(count, leaves.Count);
                Assert.AreEqual(2f - width / 2f, ends.Min(), 0.04f);
                Assert.AreEqual(2f + width / 2f, ends.Max(), 0.04f);
            }
        }

        /// <summary>A flat upright or level rectangle, as an area on its own plane.</summary>
        readonly struct Quad
        {
            public readonly Vector3 Normal;
            public readonly Vector3 Min;
            public readonly Vector3 Max;

            public Quad(Vector3 normal, Vector3 min, Vector3 max)
            {
                Normal = normal;
                Min = min;
                Max = max;
            }

            public Vector3 Centre => (Min + Max) / 2f;

            public bool Fights(Quad other)
            {
                if (Vector3.Dot(Normal, other.Normal) < 0.999f || Mathf.Abs(Vector3.Dot(Centre - other.Centre, Normal)) > SamePlane)
                    return false;
                var shared = Vector3.Min(Max, other.Max) - Vector3.Max(Min, other.Min);
                var across = Vector3.one - new Vector3(Mathf.Abs(Normal.x), Mathf.Abs(Normal.y), Mathf.Abs(Normal.z));
                var sides = new[] { shared.x, shared.y, shared.z }.Where((_, i) => across[i] > 0.5f).ToArray();
                return sides.All(s => s > 0f) && sides[0] * sides[1] > MinArea;
            }
        }

        static List<Quad> Flat(MeshData data)
        {
            var mesh = data.ToMesh("test");
            var (vertices, triangles) = (mesh.vertices, mesh.triangles);
            var quads = new List<Quad>();
            for (var i = 0; i + 5 < triangles.Length; i += 6)
            {
                var corners = Enumerable.Range(i, 6).Select(k => vertices[triangles[k]]).ToList();
                var normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
                if (Mathf.Max(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z)) > 0.999f)
                    quads.Add(new Quad(normal, corners.Aggregate(Vector3.Min), corners.Aggregate(Vector3.Max)));
            }
            Object.DestroyImmediate(mesh);
            return quads;
        }
    }
}
