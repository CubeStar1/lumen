using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public sealed class FurnitureMeshTests
    {
        /// <summary>Works in millimetres, so the smallest rounded corners aren't lost to float precision.</summary>
        const float Magnify = 1000f;

        const float Tolerance = 0.012f;
        const int TriangleBudget = 6500;

        /// <summary>The backend catalogue's default (width, height, depth) of each type.</summary>
        static readonly Dictionary<FixtureType, Vector3> Sizes = new()
        {
            [FixtureType.BedSingle] = new(1f, 1f, 2.05f),
            [FixtureType.BedDouble] = new(1.65f, 1.1f, 2.1f),
            [FixtureType.Wardrobe] = new(1.6f, 2.1f, 0.6f),
            [FixtureType.Nightstand] = new(0.45f, 0.85f, 0.4f),
            [FixtureType.Dresser] = new(1.2f, 0.8f, 0.45f),
            [FixtureType.Sofa] = new(2.1f, 0.8f, 0.9f),
            [FixtureType.Armchair] = new(0.85f, 0.8f, 0.85f),
            [FixtureType.CoffeeTable] = new(1.1f, 0.4f, 0.6f),
            [FixtureType.TvUnit] = new(1.7f, 1.25f, 0.4f),
            [FixtureType.Bookshelf] = new(0.9f, 1.9f, 0.32f),
            [FixtureType.Rug] = new(2.4f, 0.015f, 1.7f),
            [FixtureType.DiningTable] = new(1.6f, 0.75f, 0.9f),
            [FixtureType.Chair] = new(0.45f, 0.85f, 0.5f),
            [FixtureType.Desk] = new(1.3f, 0.9f, 0.6f),
            [FixtureType.OfficeChair] = new(0.62f, 1.05f, 0.62f),
            [FixtureType.KitchenCounter] = new(2.4f, 0.9f, 0.6f),
            [FixtureType.KitchenIsland] = new(1.8f, 0.9f, 0.9f),
            [FixtureType.Fridge] = new(0.75f, 1.8f, 0.7f),
            [FixtureType.Stove] = new(0.6f, 0.92f, 0.6f),
            [FixtureType.Sink] = new(0.6f, 1.15f, 0.45f),
            [FixtureType.Toilet] = new(0.38f, 0.8f, 0.68f),
            [FixtureType.Washbasin] = new(0.6f, 1.05f, 0.46f),
            [FixtureType.Bathtub] = new(1.7f, 0.75f, 0.75f),
            [FixtureType.Shower] = new(0.9f, 2.1f, 0.9f),
            [FixtureType.WashingMachine] = new(0.6f, 0.85f, 0.6f),
            [FixtureType.Car] = new(1.8f, 1.45f, 4.4f),
            [FixtureType.Plant] = new(0.5f, 1.2f, 0.5f),
            [FixtureType.Other] = new(0.6f, 0.6f, 0.5f),
        };

        static IEnumerable<FixtureType> AllTypes => Enum.GetValues(typeof(FixtureType)).Cast<FixtureType>();

        static FixtureData Piece(FixtureType type, float x = 0f, float y = 0f, float rotation = 90f) => new()
        {
            Id = type.ToString(),
            Type = type,
            Position = new PlanPoint { X = x, Y = y },
            Width = Sizes[type].x,
            Height = Sizes[type].y,
            Depth = Sizes[type].z,
            Rotation = rotation,
        };

        static Bounds BoundsOf(IEnumerable<MeshData> meshes)
        {
            var bounds = meshes.Select(m => m.ToMesh("test").bounds).ToList();
            var total = bounds[0];
            foreach (var other in bounds.Skip(1))
                total.Encapsulate(other);
            return total;
        }

        static Bounds Build(params FixtureData[] pieces) => BoundsOf(FurnitureMeshBuilder.Build(pieces).Values);

        [TestCaseSource(nameof(AllTypes))]
        public void EveryPieceFillsItsBoxWithoutLeavingIt(FixtureType type)
        {
            var size = Sizes[type];

            var bounds = Build(Piece(type));

            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, "below the floor");
            Assert.LessOrEqual(bounds.max.y, size.y + Tolerance, "too tall");
            Assert.LessOrEqual(bounds.max.x, size.x / 2f + Tolerance, "too wide");
            Assert.GreaterOrEqual(bounds.min.x, -size.x / 2f - Tolerance, "too wide");
            Assert.LessOrEqual(bounds.max.z, size.z / 2f + Tolerance, "past the front");
            Assert.GreaterOrEqual(bounds.min.z, -size.z / 2f - Tolerance, "through the wall behind");
            Assert.Greater(bounds.size.y, size.y * 0.8f, "too short");
        }

        [TestCaseSource(nameof(AllTypes))]
        public void EveryPieceIsLightEnoughForAPhone(FixtureType type)
        {
            var triangles = FurnitureMeshBuilder.Build(new[] { Piece(type) }).Values.Sum(m => m.TriangleCount);

            Assert.LessOrEqual(triangles, TriangleBudget);
        }

        [TestCaseSource(nameof(AllTypes))]
        public void SurfacesFaceTheWayTheirNormalsPoint(FixtureType type)
        {
            foreach (var (slot, data) in FurnitureMeshBuilder.Build(new[] { Piece(type) }))
            {
                var mesh = data.ToMesh("test");
                var (vertices, normals, triangles) = (mesh.vertices, mesh.normals, mesh.triangles);
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    var (a, b, c) = (triangles[i], triangles[i + 1], triangles[i + 2]);
                    var facing = Vector3.Cross((vertices[b] - vertices[a]) * Magnify, (vertices[c] - vertices[a]) * Magnify);
                    if (facing.magnitude > 1e-3f)
                        Assert.Greater(Vector3.Dot(facing, normals[a] + normals[b] + normals[c]), 0f, $"{slot} triangle {i / 3}");
                }
            }
        }

        [Test]
        public void PiecesOfOneMaterialShareAMesh()
        {
            var one = FurnitureMeshBuilder.Build(new[] { Piece(FixtureType.Chair) });
            var three = FurnitureMeshBuilder.Build(new[] { Piece(FixtureType.Chair), Piece(FixtureType.Chair, 1f), Piece(FixtureType.Chair, 2f) });

            Assert.AreEqual(one.Count, three.Count);
            Assert.AreEqual(one[FurnitureSlot.Wood].TriangleCount * 3, three[FurnitureSlot.Wood].TriangleCount);
        }

        [Test]
        public void ThePieceTurnsToFaceItsDirection()
        {
            var bounds = Build(Piece(FixtureType.Car, 2f, 3f, rotation: 0f));

            Assert.Greater(bounds.size.x, 4f);
            Assert.AreEqual(2f, bounds.center.x, 0.05f);
            Assert.AreEqual(3f, bounds.center.z, 0.05f);
        }

        [Test]
        public void ASinkIsCutIntoItsCounter()
        {
            var counter = Piece(FixtureType.KitchenCounter);
            var sink = Piece(FixtureType.Sink, 0.4f);

            var plain = FurnitureMeshBuilder.Build(new[] { counter });
            var fitted = FurnitureMeshBuilder.Build(new[] { counter, sink });

            Assert.AreSame(counter, FurnitureMeshBuilder.HostOf(sink, new[] { counter, sink }));
            Assert.IsFalse(plain.ContainsKey(FurnitureSlot.Metal));
            Assert.IsTrue(fitted.ContainsKey(FurnitureSlot.Metal));
            Assert.AreEqual(Sizes[FixtureType.Sink].y, BoundsOf(fitted.Values).max.y, 0.02f);
        }

        [Test]
        public void FixturesDeserialize()
        {
            var level = PlanJson.Deserialize<LevelGeometry>(@"{""fixtures"": [{
                ""id"": ""f1"", ""type"": ""bed_double"", ""room"": ""r1"", ""position"": {""x"": 1, ""y"": 2},
                ""width"": 1.6, ""depth"": 2.0, ""height"": 1.1, ""rotation"": 270, ""source"": ""suggested""}]}");

            var bed = level.Fixtures.Single();
            Assert.AreEqual(FixtureType.BedDouble, bed.Type);
            Assert.AreEqual(FixtureSource.Suggested, bed.Source);
            Assert.AreEqual(-1f, bed.Front.y, 1e-4f);
            Assert.IsTrue(bed.Contains(new Vector2(1.7f, 2.9f)));
            Assert.IsFalse(bed.Contains(new Vector2(1.9f, 2f)));
        }

        [Test]
        public void TheWalkthroughStartsClearOfTheFurniture()
        {
            PlanPoint At(float x, float y) => new() { X = x, Y = y };
            var room = new RoomData { Centroid = At(0f, 0f), Polygon = new List<PlanPoint> { At(-3f, -3f), At(3f, -3f), At(3f, 3f), At(-3f, 3f) } };
            var table = Piece(FixtureType.DiningTable);

            Assert.AreEqual(Vector2.zero, StandingSpot.In(room, new[] { Piece(FixtureType.Rug) }));
            var spot = StandingSpot.In(room, new[] { table });
            Assert.IsFalse(table.Contains(spot, 0.3f));
            Assert.Less(spot.magnitude, 1.5f);
            Assert.AreEqual(45f, StandingSpot.Outlook(room, new Vector2(-1f, -1f), Array.Empty<FixtureData>()), 1e-3f);
            Assert.AreEqual(270f, StandingSpot.Outlook(room, Vector2.zero, new[] { Piece(FixtureType.Sofa, x: -2f) }), 1e-3f);
        }
    }
}
