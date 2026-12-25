using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FloorPlanViz.Data
{
    /// <summary>The sun over a home on one day, as the server works it out. Times are in minutes since midnight.</summary>
    public sealed class SunReport
    {
        /// <summary>The compass bearing of the top of the drawing, or null until it is set.</summary>
        public float? Top { get; set; }

        public City City { get; set; }

        /// <summary>Whether the city was chosen, rather than assumed.</summary>
        public bool CityChosen { get; set; }

        /// <summary>The day, as "2026-12-25".</summary>
        public string Day { get; set; }

        public int Sunrise { get; set; }
        public int Sunset { get; set; }

        /// <summary>The sun's way over the sky, from a little before it rises until a little after it sets.</summary>
        public List<SunPoint> Path { get; set; } = new();

        /// <summary>The indoor rooms, the first to get the sun first.</summary>
        public List<RoomSun> Rooms { get; set; } = new();

        public float First => Path[0].Minute;

        public float Last => Path[^1].Minute;

        public RoomSun Of(int level, string room) => Rooms.FirstOrDefault(r => r.Level == level && r.Room == room);

        /// <summary>Where the sun stands at a time of the day.</summary>
        public SunPoint At(float minute)
        {
            minute = Mathf.Clamp(minute, First, Last);
            var next = Mathf.Max(1, Path.FindIndex(p => p.Minute >= minute));
            var (a, b) = (Path[next - 1], Path[next]);
            var share = Mathf.InverseLerp(a.Minute, b.Minute, minute);
            return new SunPoint
            {
                Minute = minute,
                Azimuth = Mathf.Repeat(Mathf.LerpAngle(a.Azimuth, b.Azimuth, share), 360f),
                Altitude = Mathf.Lerp(a.Altitude, b.Altitude, share),
            };
        }
    }

    public sealed class City
    {
        public string Id { get; set; }
        public string Name { get; set; }
    }

    public sealed class CityChoice
    {
        public string City { get; set; }
    }

    public sealed class SunPoint
    {
        public float Minute { get; set; }

        /// <summary>Degrees clockwise from north.</summary>
        public float Azimuth { get; set; }

        /// <summary>Degrees above the horizon.</summary>
        public float Altitude { get; set; }
    }

    public sealed class SunSpan
    {
        public int Start { get; set; }
        public int End { get; set; }
    }

    /// <summary>When the sun shines into a room, on the day and through the year.</summary>
    public sealed class RoomSun
    {
        public int Level { get; set; }
        public string Room { get; set; }
        public string Name { get; set; }

        /// <summary>The directions its windows look in.</summary>
        public List<string> Faces { get; set; } = new();

        public List<SunSpan> Spans { get; set; } = new();

        /// <summary>Hours of direct sun a day, from January to December.</summary>
        public List<float> Months { get; set; } = new();

        public SunSeason June { get; set; }
        public SunSeason December { get; set; }

        public bool IsSunlit(float minute) => Spans.Any(s => minute >= s.Start && minute <= s.End);
    }

    public sealed class SunSeason
    {
        public float Hours { get; set; }

        /// <summary>The sun halfway through shining into the room, or else at noon.</summary>
        public SunPoint Sun { get; set; }
    }
}
