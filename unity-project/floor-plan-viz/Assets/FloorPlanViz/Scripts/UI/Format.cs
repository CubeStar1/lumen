using System;
using System.Globalization;

namespace FloorPlanViz.UI
{
    public static class Format
    {
        const float TabletWidth = 600f;

        /// <summary>Whether a page this wide, in points, should be laid out for a phone.</summary>
        public static bool IsPhoneWidth(float width) => width < TabletWidth;

        public static string Rooms(int count) => count == 1 ? "1 room" : $"{count} rooms";

        public static string Area(float squareMetres) => $"{squareMetres:0.#} m²";

        public static string Size(float width, float depth) => $"{width:0.#} × {depth:0.#} m";

        /// <summary>"1 window, 3 doors".</summary>
        public static string Openings(int windows, int doors) =>
            $"{(windows == 1 ? "1 window" : $"{windows} windows")}, {(doors == 1 ? "1 door" : $"{doors} doors")}";

        public static string Summary(int rooms, float area) => $"{Rooms(rooms)} · {Area(area)}";

        public static string Floors(int count) => count == 1 ? "1 floor" : $"{count} floors";

        /// <summary>A short level name for pickers: "First floor" becomes "First".</summary>
        public static string LevelLabel(string name)
        {
            var trimmed = name.Trim();
            const string suffix = " floor";
            return trimmed.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && trimmed.Length > suffix.Length
                ? trimmed[..^suffix.Length]
                : trimmed;
        }

        public static string Relative(DateTime time)
        {
            var local = Local(time);
            var age = DateTime.Now - local;
            if (age.TotalMinutes < 1)
                return "Just now";
            if (age.TotalHours < 1)
                return $"{(int)age.TotalMinutes} min ago";
            return local.Date == DateTime.Today ? Time(time) : Day(time);
        }

        /// <summary>The day, in as few words as will do: "Today", "Friday" or "19 Nov 2026".</summary>
        public static string Day(DateTime time)
        {
            var date = Local(time).Date;
            var age = (DateTime.Today - date).Days;
            return age switch
            {
                <= 0 => "Today",
                1 => "Yesterday",
                < 7 => date.ToString("dddd", CultureInfo.InvariantCulture),
                _ => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
            };
        }

        public static string Time(DateTime time) => Local(time).ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();

        static DateTime Local(DateTime time) => time.Kind == DateTimeKind.Unspecified ? time : time.ToLocalTime();
    }
}
