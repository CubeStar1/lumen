using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public class ChangeTests
    {
        /// <summary>A room 8 m by 4 m, with pieces at these places.</summary>
        static LevelGeometry Level(params (string id, float x, float y)[] pieces) => new()
        {
            Height = 2.7f,
            Fixtures = pieces.Select(p => new FixtureData { Id = p.id, Position = new PlanPoint { X = p.x, Y = p.y }, Height = 1f }).ToList(),
        };

        static readonly RoomData Room = new()
        {
            Polygon = new[] { (0f, 0f), (8f, 0f), (8f, 4f), (0f, 4f) }.Select(p => new PlanPoint { X = p.Item1, Y = p.Item2 }).ToList(),
        };

        [Test]
        public void SpotsAreWhereFurnitureCameWentOrMoved()
        {
            var focus = ChangeFocus.Of(Level(("kept", 1f, 1f), ("gone", 2f, 1f), ("moved", 3f, 1f)), Level(("kept", 1f, 1f), ("moved", 4f, 1f), ("new", 5f, 1f)), Room);

            CollectionAssert.AreEquivalent(new[] { (2f, ChangeKind.Removed), (4f, ChangeKind.Changed), (5f, ChangeKind.Added) },
                focus.Spots.Select(s => (s.Point.x, s.Kind)));
        }

        [Test]
        public void ChangesAreLookedAtFromTheOpenSideOfTheRoom()
        {
            var focus = ChangeFocus.Of(Level(), Level(("new", 7.5f, 2f)), Room);

            Assert.AreEqual(90f, focus.Yaw, 20f, "From the far end, towards the piece by the wall");
            Assert.Less(focus.Radius, 4f);
        }

        [Test]
        public void ARoomWithoutNewFurnitureIsShownWhole()
        {
            var focus = ChangeFocus.Of(Level(("kept", 1f, 1f)), Level(("kept", 1f, 1f)), Room);

            Assert.IsEmpty(focus.Spots);
            Assert.AreEqual(new Vector2(4f, 2f), new Vector2(focus.Centre.x, focus.Centre.z));
            Assert.AreEqual(Mathf.Sqrt(80f) / 2f, focus.Radius, 0.01f);
        }

        [Test]
        public void ChangesReadAsALine()
        {
            static PlanChange Change(ChangeKind kind, string label) => new() { Kind = kind, Label = label };
            var desk = Change(ChangeKind.Added, "Desk");
            var chair = Change(ChangeKind.Added, "Office chair");

            Assert.AreEqual("Desk and office chair added", ChangeStyle.Line(new[] { desk, chair }));
            Assert.AreEqual("1 added, 1 removed", ChangeStyle.Line(new[] { desk, Change(ChangeKind.Removed, "Sofa") }));
            Assert.AreEqual((Icons.Desk, Icons.ChairAlt, Icons.Close), (ChangeStyle.Icon(desk), ChangeStyle.Icon(chair), ChangeStyle.Icon(Change(ChangeKind.Removed, "Lamp"))));
        }

        [Test]
        public void LongListsEndWithTheNumberLeftOut()
        {
            var items = Enumerable.Range(1, 5).Select(i => new PlanChange { Kind = ChangeKind.Added, Label = $"{i}" }).ToList();

            CollectionAssert.AreEqual(new[] { "1", "4 more" }, ChangeGroup.Shorten(items, 2).Select(i => i.Label));
            Assert.AreEqual(5, ChangeGroup.Shorten(items, 5).Count);
        }

        [Test]
        public void ChatsAreListedByWhatCameOfThem()
        {
            Assert.AreEqual("5 changes", ChatRow.Outcome(new ChatSummary { ChangeCount = 5, QuestionCount = 2 }));
            Assert.AreEqual("1 question", ChatRow.Outcome(new ChatSummary { QuestionCount = 1 }));
        }
    }
}
