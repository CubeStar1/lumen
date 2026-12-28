using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
using FloorPlanViz.UI;
using NUnit.Framework;

namespace FloorPlanViz.Tests
{
    public class SunlightTests
    {
        const string Report = @"{""top"":86.0,""city"":{""id"":""bengaluru"",""name"":""Bengaluru"",""latitude"":12.97,""longitude"":77.59},""city_chosen"":true,
            ""day"":""2026-12-25"",""sunrise"":399,""sunset"":1080,
            ""path"":[{""minute"":369,""azimuth"":112.0,""altitude"":-7.0},{""minute"":740,""azimuth"":180.0,""altitude"":53.0},{""minute"":1110,""azimuth"":248.0,""altitude"":-7.0}],
            ""rooms"":[{""level"":0,""room"":""r1"",""name"":""Living Room"",""faces"":[""east""],""spans"":[{""start"":409,""end"":689}],
                ""months"":[4.7,4.8,5,5.3,5.5,5.5,5.5,5.3,5.2,4.8,4.7,4.7],
                ""june"":{""hours"":5.5,""sun"":{""minute"":530,""azimuth"":70.0,""altitude"":38.0}},""december"":{""hours"":4.7,""sun"":{""minute"":550,""azimuth"":128.0,""altitude"":31.0}}}]}";

        static SunReport Read() => PlanJson.Deserialize<SunReport>(Report);

        static RoomSun Room(float june, float december, string[] faces, params (int start, int end)[] spans) => new()
        {
            Faces = faces.ToList(),
            Spans = spans.Select(s => new SunSpan { Start = s.start, End = s.end }).ToList(),
            Months = Enumerable.Repeat(0f, 5).Append(june).Concat(Enumerable.Repeat(0f, 5)).Append(december).ToList(),
            June = new SunSeason { Hours = june },
            December = new SunSeason { Hours = december },
        };

        [Test]
        public void ReportsAreReadFromTheServersFormat()
        {
            var report = Read();

            Assert.AreEqual((86f, "Bengaluru", true), (report.Top.Value, report.City.Name, report.CityChosen));
            Assert.AreEqual("25 December", SunStyle.Date(report.Day));
            Assert.AreEqual(4.7f, report.Of(0, "r1").December.Hours);
            Assert.IsNull(report.Of(1, "r1"));
        }

        [Test]
        public void TheSunMovesSmoothlyAlongItsPath()
        {
            var report = Read();

            Assert.AreEqual(180f, report.At(740f).Azimuth, 1e-3f);
            Assert.AreEqual(23f, report.At((369f + 740f) / 2f).Altitude, 1e-3f);
            Assert.AreEqual(-7f, report.At(0f).Altitude, 1e-3f);
            Assert.AreEqual(1110f, report.At(5000f).Minute);
        }

        [Test]
        public void TheShortWayRoundNorthIsTaken()
        {
            var report = new SunReport { Path = new List<SunPoint> { new() { Minute = 0f, Azimuth = 350f }, new() { Minute = 10f, Azimuth = 20f } } };

            Assert.AreEqual(5f, report.At(5f).Azimuth, 1e-3f);
        }

        [Test]
        public void RoomsAreInTheSunDuringTheirSpansOnly()
        {
            var room = Read().Rooms[0];

            Assert.IsTrue(room.IsSunlit(409f));
            Assert.IsFalse(room.IsSunlit(690f));
        }

        [TestCase(545f, "9:05 am")]
        [TestCase(1006f, "4:45 pm")]
        [TestCase(720f, "12:00 pm")]
        [TestCase(5f, "12:05 am")]
        [TestCase(718f, "12:00 pm")]
        public void TimesAreSpokenToFiveMinutes(float minute, string expected) => Assert.AreEqual(expected, SunStyle.Clock(minute));

        [Test]
        public void SunIsToldByThePartOfTheDay()
        {
            var report = Read();
            string When(params (int, int)[] spans) => SunStyle.When(Room(1f, 1f, new[] { "east" }, spans), report);

            Assert.AreEqual("Morning sun, until 11:30 am", When((409, 689)));
            Assert.AreEqual("Afternoon sun, from 12:50 pm", When((769, 1069)));
            Assert.AreEqual("Sun all day", When((409, 1069)));
            Assert.AreEqual("Sun from 10:00 am to 2:00 pm", When((600, 840)));
            Assert.AreEqual("Sun on and off, 6:50 am to 5:50 pm", When((409, 500), (900, 1069)));
            Assert.AreEqual("No direct sun", When());
            Assert.AreEqual("No outside window", SunStyle.When(Room(0f, 0f, new string[0]), report));

            string Short(params (int, int)[] spans) => SunStyle.Short(Room(1f, 1f, new[] { "east" }, spans), report);
            Assert.AreEqual("Until 11:30 am", Short((409, 689)));
            Assert.AreEqual("6:50 am to 5:50 pm", Short((409, 500), (900, 1069)));
            Assert.AreEqual("No direct sun", Short());
        }

        [Test]
        public void TheYearIsSummedUp()
        {
            string Headline(float june, float december) => SunStyle.Headline(Room(june, december, new[] { "south" }));

            Assert.AreEqual("Sunny in winter, shaded in June", Headline(0f, 11f));
            Assert.AreEqual("Sunniest in winter", Headline(5f, 11f));
            Assert.AreEqual("Sunny in June, shaded in winter", Headline(6f, 0f));
            Assert.AreEqual("Much the same all year", Headline(5.5f, 4.7f));
            Assert.AreEqual("No direct sun all year", Headline(0f, 0f));
        }

        [TestCase(500f, SunTime.Later, "From 10:00 am")]
        [TestCase(620f, SunTime.Now, "Until 11:00 am")]
        [TestCase(700f, SunTime.Later, "From 2:00 pm")]
        [TestCase(1000f, SunTime.Earlier, "10:00 am to 3:00 pm")]
        public void RoomsAreListedByWhenTheyHaveTheSun(float minute, SunTime time, string line)
        {
            var room = Room(1f, 1f, new[] { "south" }, (600, 660), (840, 900));

            Assert.AreEqual(time, SunStyle.Time(room, minute));
            Assert.AreEqual(line, SunStyle.Line(room, Read(), minute));
        }

        [Test]
        public void RoomsWithoutSunSayWhy()
        {
            Assert.AreEqual(SunTime.Never, SunStyle.Time(Room(0f, 0f, new string[0]), 700f));
            Assert.AreEqual("No outside window", SunStyle.Line(Room(0f, 0f, new string[0]), Read(), 700f));
        }

        [TestCase(400f, "7 am")]
        [TestCase(720f, "12 pm")]
        [TestCase(1081f, "6 pm")]
        public void HoursAreRounded(float minute, string expected) => Assert.AreEqual(expected, SunStyle.Hour(minute));

        [Test]
        public void SunlightGrowsStrongerAsTheSunClimbsAndIsGoneBelowTheHorizon()
        {
            Assert.AreEqual(0f, SunMood.At(-3f).Power);
            Assert.Less(SunMood.At(2f).Power, SunMood.At(30f).Power);
            Assert.Less(SunMood.At(5f).Sun.b, SunMood.At(50f).Sun.b);
        }

        [Test]
        public void ShadesReachIntoTheRoomsTheyCover()
        {
            var room = new RoomData { Polygon = new List<PlanPoint> { new() { X = 0, Y = 0 }, new() { X = 4, Y = 0 }, new() { X = 4, Y = 3 }, new() { X = 0, Y = 3 } } };
            var bounds = PlanMeshBuilder.Shade(new[] { room }, 3f).ToMesh("Shade").bounds;

            Assert.Less(bounds.min.y, 3f);
            Assert.Greater(bounds.max.y, 3f);
        }
    }
}
