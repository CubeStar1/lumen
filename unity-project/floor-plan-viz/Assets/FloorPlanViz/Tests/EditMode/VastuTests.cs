using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Stage;
using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public class VastuTests
    {
        const string Report = @"{""top"":86.0,""centre"":{""x"":0,""y"":0},""door"":""0:o1"",""bedroom"":""0:r5"",
            ""entrances"":[{""id"":""0:o1"",""name"":""Living Room door"",""level"":0,""position"":{""x"":-5,""y"":1.5},""facing"":270.0}],
            ""findings"":[
                {""title"":""Bathroom"",""subject"":""bathroom"",""level"":0,""room"":""r6"",""zone"":""SW"",""zone_name"":""south-west"",""element"":""earth"",""rating"":""poor"",
                 ""reason"":""Why."",""good"":[""west"",""north-west""],""fair"":[],""poor"":[""centre""],""close_call"":{""zone"":""W"",""name"":""west"",""degrees"":6,""rating"":""good""}},
                {""title"":""Main door"",""subject"":""main door"",""level"":0,""room"":null,""zone"":""N"",""zone_name"":""north"",""element"":null,""rating"":""good"",
                 ""reason"":""Why."",""good"":[""north""],""fair"":[],""poor"":[],""close_call"":null}]}";

        static VastuReport Read() => PlanJson.Deserialize<VastuReport>(Report);

        [Test]
        public void ReportsAreReadFromTheServersFormat()
        {
            var report = Read();

            Assert.AreEqual(86f, report.Top);
            Assert.AreEqual(270f, report.Entrance.Facing);
            Assert.AreEqual(("SW", VastuRating.Poor), (report.Of(0, "r6").Zone, report.Of(0, "r6").Rating));
            Assert.AreEqual((6, VastuRating.Good), (report.Findings[0].CloseCall.Degrees, report.Findings[0].CloseCall.Rating));
            Assert.IsNull(report.Of(1, "r6"));
        }

        [Test]
        public void DirectionsAreSentInTheServersFormat() =>
            Assert.AreEqual(@"{""top"":90.0,""door"":""0:o1"",""bedroom"":null}", PlanJson.Serialize(new Orientation { Top = 90f, Door = "0:o1" }));

        [Test]
        public void VerdictsReadAsSentences()
        {
            var report = Read();

            Assert.That(VastuStyle.Reading(VastuStyle.Facing(report)), Does.StartWith("<b>356°</b>").And.Contains("North"));
            Assert.AreEqual(new[] { "1", "0", "1" }, VastuStyle.Facts(report).Select(f => f.Value));
            Assert.That(VastuStyle.Facts(null).Select(f => f.Value), Is.All.Null);
            Assert.AreEqual("South-west · better in the west", VastuStyle.Line(report.Findings[0]));
            Assert.AreEqual("The bathroom is in the south-west, which Vastu advises against.", VastuStyle.Verdict(report.Findings[0]));
            Assert.AreEqual("Opens north", VastuStyle.Line(report.Findings[1]));
        }

        [TestCase(0f, "0° North")]
        [TestCase(359.8f, "0° North")]
        [TestCase(-90f, "270° West")]
        [TestCase(157.4f, "157° South-east")]
        public void BearingsAreSpokenInWholeDegrees(float bearing, string expected) => Assert.AreEqual(expected, Bearing.Spoken(bearing));

        [TestCase(0f, 0)]
        [TestCase(358f, 0)]
        [TestCase(-60f, 7)]
        [TestCase(110f, 2)]
        public void BearingsBelongToTheClosestDirection(float bearing, int sector) => Assert.AreEqual(sector, Bearing.SectorOf(bearing));

        [Test]
        public void NorthLiesToTheLeftOfAPlanWhoseTopIsEast()
        {
            var north = Bearing.OnPlan(0f, 90f);

            Assert.AreEqual(-1f, north.x, 1e-4f);
            Assert.AreEqual(0f, north.y, 1e-4f);
        }

        [Test]
        public void TheCompassReachesRoundTheFarthestCorner() =>
            Assert.AreEqual(5f, CompassRing.Radius(new Vector2(-1f, -1f), new Vector2(3f, 4f), Vector2.zero), 1e-4f);
    }
}
