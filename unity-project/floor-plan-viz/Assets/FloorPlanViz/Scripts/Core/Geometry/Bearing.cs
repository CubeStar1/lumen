using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Compass bearings, in degrees clockwise from north.</summary>
    public static class Bearing
    {
        public const int Sectors = 8;
        public const float Sector = 360f / Sectors;

        static readonly string[] Letters = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string[] Names = { "North", "North-east", "East", "South-east", "South", "South-west", "West", "North-west" };

        public static string Letter(int sector) => Letters[sector];

        /// <summary>The closest of the eight directions, counted clockwise from north.</summary>
        public static int SectorOf(float bearing) => Mathf.RoundToInt(Normal(bearing) / Sector) % Sectors;

        public static string Name(float bearing) => Names[SectorOf(bearing)];

        /// <summary>In whole degrees with its name: "356° North".</summary>
        public static string Spoken(float bearing) => $"{Mathf.RoundToInt(Normal(bearing)) % 360}° {Name(bearing)}";

        /// <summary>The same bearing from 0 up to, not including, 360.</summary>
        public static float Normal(float bearing)
        {
            var turned = Mathf.Repeat(bearing, 360f);
            return turned >= 360f ? 0f : turned;
        }

        /// <summary>The way to go on a plan for a bearing, when the plan's top has the bearing <paramref name="top"/>.</summary>
        public static Vector2 OnPlan(float bearing, float top) => Towards(bearing - top);

        /// <summary>The direction at an angle clockwise from up.</summary>
        public static Vector2 Towards(float clockwise)
        {
            var angle = clockwise * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
        }
    }
}
