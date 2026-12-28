using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>When a room has the sun, in the order rooms are listed in.</summary>
    public enum SunTime
    {
        Now,
        Later,
        Earlier,
        Never,
    }

    /// <summary>How sunlight looks and reads.</summary>
    public static class SunStyle
    {
        const int Noon = 12 * 60;

        /// <summary>Minutes from sunrise or to sunset that still count as the start or the end of the day.</summary>
        const int Edge = 45;

        /// <summary>Hours of sun a day between June and December that make a season worth telling.</summary>
        const float Difference = 1.5f;

        public static readonly Color Bright = Theme.Hex(0xFFAA1E);
        public static readonly Color Pale = Theme.Hex(0xFFDF9E);
        public static readonly Color Ink = Theme.Hex(0xC26E00);
        public static readonly Color Tint = Theme.Hex(0xFFF3D9);

        static readonly AltitudeRamp Sky = new((-7f, Theme.Hex(0x1B2540)), (-4f, Theme.Hex(0x3C4570)), (0f, Theme.Hex(0xF08F63)), (7f, Theme.Hex(0xF7BE85)),
            (15f, Theme.Hex(0xFBDDA0)), (32f, Theme.Hex(0xBFE0FA)), (55f, Theme.Hex(0xA9D6FA)));

        /// <summary>The colour of the sky towards the sun, by its altitude.</summary>
        public static Color SkyAt(float altitude) => Sky.At(altitude);

        /// <summary>A time to the nearest five minutes: "4:45 pm".</summary>
        public static string Clock(float minute) => $"{Digits(minute)} {Half(minute)}";

        public static string Digits(float minute)
        {
            var rounded = Rounded(minute);
            return $"{(rounded / 60 + 11) % 12 + 1}:{rounded % 60:00}";
        }

        public static string Half(float minute) => Rounded(minute) < Noon ? "am" : "pm";

        static int Rounded(float minute) => Mathf.RoundToInt(minute / 5f) * 5;

        public static string Date(string day) => DateTime.Parse(day, CultureInfo.InvariantCulture).ToString("d MMMM", CultureInfo.InvariantCulture);

        /// <summary>When the sun comes into a room on the day, in a line.</summary>
        public static string When(RoomSun room, SunReport report)
        {
            if (room.Spans.Count == 0)
                return room.Faces.Count == 0 ? "No outside window" : "No direct sun";
            var (start, end) = (room.Spans[0].Start, room.Spans[^1].End);
            var isEarly = start <= report.Sunrise + Edge;
            var isLate = end >= report.Sunset - Edge;
            if (room.Spans.Count > 1)
                return $"Sun on and off, {Clock(start)} to {Clock(end)}";
            if (isEarly && isLate)
                return "Sun all day";
            if (isEarly)
                return $"{(end <= Noon + Edge ? "Morning sun" : "Sun")}, until {Clock(end)}";
            if (isLate)
                return $"{(start >= Noon - Edge ? "Afternoon sun" : "Sun")}, from {Clock(start)}";
            return $"Sun from {Clock(start)} to {Clock(end)}";
        }

        /// <summary>The same in as few words as will do: "From 12:50 pm".</summary>
        public static string Short(RoomSun room, SunReport report)
        {
            var words = When(room, report);
            var from = words.IndexOf(", ", StringComparison.Ordinal);
            return room.Spans.Count != 1 || from < 0 ? words.Replace("Sun on and off, ", "") : char.ToUpperInvariant(words[from + 2]) + words[(from + 3)..];
        }

        /// <summary>When a room has the sun, seen from a time of the day.</summary>
        public static SunTime Time(RoomSun room, float minute) =>
            room.IsSunlit(minute) ? SunTime.Now
            : room.Spans.Any(s => s.Start > minute) ? SunTime.Later
            : room.Spans.Count > 0 ? SunTime.Earlier : SunTime.Never;

        public static string Title(SunTime time) => time switch
        {
            SunTime.Now => "In the sun now",
            SunTime.Later => "Later today",
            SunTime.Earlier => "Earlier today",
            _ => "No direct sun",
        };

        /// <summary>The hours of a room that matter at a time of the day: "Until 5:50 pm".</summary>
        public static string Line(RoomSun room, SunReport report, float minute) => Time(room, minute) switch
        {
            SunTime.Now => $"Until {Clock(room.Spans.First(s => minute >= s.Start && minute <= s.End).End)}",
            SunTime.Later => $"From {Clock(room.Spans.First(s => s.Start > minute).Start)}",
            SunTime.Earlier => $"{Clock(room.Spans[0].Start)} to {Clock(room.Spans[^1].End)}",
            _ => When(room, report),
        };

        /// <summary>A time to the nearest hour: "7 am".</summary>
        public static string Hour(float minute)
        {
            var hour = Mathf.RoundToInt(minute / 60f);
            return $"{(hour + 11) % 12 + 1} {(hour < 12 ? "am" : "pm")}";
        }

        /// <summary>A room's year in a few words.</summary>
        public static string Headline(RoomSun room)
        {
            var (june, december) = (room.June.Hours, room.December.Hours);
            if (room.Months.All(hours => hours <= 0f))
                return "No direct sun all year";
            if (Mathf.Abs(june - december) < Difference)
                return "Much the same all year";
            var (sunny, shaded, least) = december > june ? ("winter", "June", june) : ("June", "winter", december);
            return least < 0.5f ? $"Sunny in {sunny}, shaded in {shaded}" : $"Sunniest in {sunny}";
        }

        public static string Reason(RoomSun room)
        {
            if (room.Faces.Count == 0)
                return "It has no window to the outside, so sunlight can only reach it through other rooms.";
            var faces = $"{(room.Faces.Count == 1 ? "Its windows face" : "It has windows to the")} {Listed(room.Faces)}. ";
            if (room.Months.All(hours => hours <= 0f))
                return faces + "The home itself stands in the way of the sun there.";
            if (Mathf.Abs(room.June.Hours - room.December.Hours) >= Difference)
                return faces + "The winter sun stays low in the south. Around June it stands higher and further north.";
            var isEast = room.Faces.Any(f => f.EndsWith("east"));
            var isWest = room.Faces.Any(f => f.EndsWith("west"));
            return faces + (isEast && !isWest ? "That brings the gentle morning sun." : isWest && !isEast ? "That brings the afternoon sun, the hottest of the day." : "");
        }

        public static string Hours(float hours) =>
            hours <= 0f ? "No direct sun" : hours < 1f ? "Under an hour" : hours < 1.5f ? "1 hour a day" : $"{Mathf.RoundToInt(hours)} hours a day";

        static string Listed(IReadOnlyList<string> names) =>
            names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }
}
