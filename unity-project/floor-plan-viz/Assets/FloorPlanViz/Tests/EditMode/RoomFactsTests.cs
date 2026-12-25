using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public sealed class RoomFactsTests
    {
        static PlanPoint At(float x, float y) => new() { X = x, Y = y };

        static RoomData Room(string id, params PlanPoint[] outline) => new() { Id = id, Polygon = outline.ToList() };

        static OpeningData Opening(OpeningType type, float offset) => new() { Type = type, Offset = offset, Width = 0.9f, Head = 2.1f };

        /// <summary>Two rooms side by side, sharing a wall with a door in it. The left one has two windows.</summary>
        static LevelGeometry TwoRooms() => new()
        {
            Rooms = new List<RoomData>
            {
                Room("left", At(0f, 0f), At(4f, 0f), At(4f, 3f), At(0f, 3f)),
                Room("right", At(4f, 0f), At(9f, 0f), At(9f, 3f), At(4f, 3f)),
            },
            Walls = new List<WallData>
            {
                new() { Start = At(4f, 0f), End = At(4f, 3f), Thickness = 0.1f, Openings = { Opening(OpeningType.Door, 1.5f) } },
                new()
                {
                    Start = At(0f, 0f), End = At(9f, 0f), Thickness = 0.2f,
                    Openings = { Opening(OpeningType.Window, 1f), Opening(OpeningType.Window, 3f), Opening(OpeningType.SlidingDoor, 7f) },
                },
            },
            Fixtures = new List<FixtureData> { new() { Type = FixtureType.Sofa, Position = At(1f, 1f) }, new() { Type = FixtureType.Desk, Position = At(6f, 1f) } },
        };

        [Test]
        public void ARoomHasTheOpeningsAndFurnitureOnItsOwnSideOfTheWalls()
        {
            var level = TwoRooms();

            var left = RoomFacts.Of(level.Rooms[0], level);
            var right = RoomFacts.Of(level.Rooms[1], level);

            Assert.AreEqual((1, 2), (left.Doors, left.Windows));
            Assert.AreEqual((2, 0), (right.Doors, right.Windows));
            Assert.AreEqual(FixtureType.Sofa, left.Furniture.Single().Type);
            Assert.AreEqual(FixtureType.Desk, right.Furniture.Single().Type);
        }

        [TestCase(0f)]
        [TestCase(30f)]
        public void SizeIsLongestSideFirstWhicheverWayTheRoomIsTurned(float degrees)
        {
            var turn = Quaternion.Euler(0f, 0f, degrees);
            var corners = new[] { new Vector2(0f, 0f), new Vector2(3f, 0f), new Vector2(3f, 5f), new Vector2(0f, 5f) }
                .Select(p => (Vector2)(turn * p)).Select(p => At(p.x, p.y)).ToArray();

            var size = RoomFacts.Of(Room("r", corners), new LevelGeometry()).Size;

            Assert.AreEqual(5f, size.x, 1e-3f);
            Assert.AreEqual(3f, size.y, 1e-3f);
        }

        [Test]
        public void APointFindsItsRoom()
        {
            var level = TwoRooms();

            Assert.AreEqual("right", RoomFacts.RoomAt(level, new Vector2(8f, 2f)).Id);
            Assert.IsNull(RoomFacts.RoomAt(level, new Vector2(8f, 5f)));
        }
    }
}
