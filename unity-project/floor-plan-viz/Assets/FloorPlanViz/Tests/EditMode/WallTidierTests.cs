using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using NUnit.Framework;

namespace FloorPlanViz.Tests
{
    public sealed class WallTidierTests
    {
        const float Tolerance = 1e-3f;

        static WallData Wall(string id, float fromX, float toX, float y = 0f, float thickness = 0.1f, float height = 3f, params OpeningData[] openings) => new()
        {
            Id = id,
            Start = new PlanPoint { X = fromX, Y = y },
            End = new PlanPoint { X = toX, Y = y },
            Thickness = thickness,
            Height = height,
            Openings = openings.ToList(),
        };

        static OpeningData Door(float offset, float width = 0.9f) => new() { Type = OpeningType.Door, Offset = offset, Width = width, Head = 2.1f };

        static float Covered(IEnumerable<WallData> walls) =>
            walls.Sum(w => UnityEngine.Vector2.Distance(w.Start.ToVector2(), w.End.ToVector2()));

        [Test]
        public void ASolidCopyOfAWallGivesWayToItsDoor()
        {
            var walls = WallTidier.Tidy(new[] { Wall("solid", 0f, 6f), Wall("door", 2f, 4f, 0.005f, openings: Door(1f)) });

            var wall = walls.Single();
            Assert.AreEqual("solid", wall.Id);
            Assert.AreEqual(3f, wall.Openings.Single().Offset, Tolerance);
            Assert.AreEqual(OpeningType.Door, wall.Openings.Single().Type);
        }

        [Test]
        public void AReversedCopyIsRecognisedAndItsDoorIsNotDoubled()
        {
            var walls = WallTidier.Tidy(new[] { Wall("a", 0f, 6f, openings: Door(2f)), Wall("b", 6f, 0f, openings: Door(4f)) });

            Assert.AreEqual(2f, walls.Single().Openings.Single().Offset, Tolerance);
        }

        [Test]
        public void OnlyTheHiddenPartOfALongerWallGoes()
        {
            var walls = WallTidier.Tidy(new[] { Wall("thick", 0f, 4f, thickness: 0.2f), Wall("thin", 2f, 9f, openings: Door(5f)) });

            Assert.AreEqual(2, walls.Count);
            Assert.AreEqual(9f, Covered(walls), Tolerance);
            var rest = walls.Single(w => w.Id == "thin");
            Assert.AreEqual(4f, rest.Start.X, Tolerance);
            Assert.AreEqual(3f, rest.Openings.Single().Offset, Tolerance);
        }

        [Test]
        public void WallsThatMeetOrRunSideBySideAreLeftAlone()
        {
            var corner = new WallData { Id = "corner", Start = new PlanPoint(), End = new PlanPoint { Y = 4f }, Thickness = 0.1f, Height = 3f };
            var walls = new[] { Wall("a", 0f, 4f), Wall("next", 4f, 8f), Wall("beside", 0f, 4f, 0.5f, openings: Door(2f)), corner };

            var tidied = WallTidier.Tidy(walls);

            Assert.AreEqual(4, tidied.Count);
            Assert.AreEqual(16f, Covered(tidied), Tolerance);
            Assert.AreEqual(1, tidied.Sum(w => w.Openings.Count));
        }

        [Test]
        public void AWallHalfInTheWayIsOpenedForTheDoor()
        {
            var walls = WallTidier.Tidy(new[] { Wall("door", 0f, 4f, thickness: 0.2f, openings: Door(2f)), Wall("beside", 0f, 4f, 0.14f) });

            var gap = walls.Single(w => w.Id == "beside").Openings.Single();
            Assert.AreEqual(OpeningType.Opening, gap.Type);
            Assert.AreEqual(2f, gap.Offset, Tolerance);
        }

        [Test]
        public void TheInputIsNotChanged()
        {
            var solid = Wall("solid", 0f, 6f);
            WallTidier.Tidy(new[] { solid, Wall("door", 2f, 4f, openings: Door(1f)) });

            Assert.IsEmpty(solid.Openings);
        }
    }
}
