using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.UI;
using NUnit.Framework;

namespace FloorPlanViz.Tests
{
    public sealed class FurnitureSummaryTests
    {
        static FurnitureSummary Summary(int drawn, int suggested, int empty, params string[] warnings)
        {
            FixtureData Piece(FixtureSource source) => new() { Source = source };
            var level = new LevelGeometry
            {
                Fixtures = Enumerable.Range(0, drawn).Select(_ => Piece(FixtureSource.Drawn))
                    .Concat(Enumerable.Range(0, suggested).Select(_ => Piece(FixtureSource.Suggested))).ToList(),
                Rooms = Enumerable.Range(0, empty).Select(_ => new RoomData { Furnishable = true }).Append(new RoomData()).ToList(),
            };
            return new FurnitureSummary(new List<LevelGeometry> { level }, warnings);
        }

        [TestCase(0, 0, 6, "No furniture · 6 empty rooms")]
        [TestCase(0, 0, 0, "No furniture")]
        [TestCase(12, 0, 0, "12 pieces on your plan")]
        [TestCase(1, 0, 1, "1 piece on your plan · 1 empty room")]
        [TestCase(0, 14, 0, "14 pieces suggested by AI")]
        [TestCase(8, 14, 2, "8 pieces on your plan · 14 suggested by AI · 2 empty rooms")]
        public void StatusSaysWhatIsThereAndWhereItCameFrom(int drawn, int suggested, int empty, string status) =>
            Assert.AreEqual(status, Summary(drawn, suggested, empty).Status);

        [Test]
        public void AFailedReadingIsNotReportedAsNoFurniture() =>
            Assert.AreEqual("Furniture couldn't be read · 3 empty rooms", Summary(0, 0, 3, "The furniture could not be read: timed out").Status);

        [TestCase(0, 0, 4, true)]
        [TestCase(0, 0, 0, false)]
        [TestCase(3, 0, 4, false)]
        [TestCase(0, 3, 1, false)]
        public void OnlyPlansWithRoomsAndNoFurnitureAreBare(int drawn, int suggested, int empty, bool bare) =>
            Assert.AreEqual(bare, Summary(drawn, suggested, empty).IsBare);
    }
}
