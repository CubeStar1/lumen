using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>How a place in a home is shown in any list: its icon, its colour and its name.</summary>
    public readonly struct PlaceLook
    {
        public readonly string Icon;
        public readonly Color Colour;
        public readonly string Name;

        PlaceLook(string icon, Color colour, string name) => (Icon, Colour, Name) = (icon, colour, name);

        /// <param name="room">The room, or null for something that isn't one, such as the main door.</param>
        /// <param name="level">Its level, where that has to be said.</param>
        public static PlaceLook Of(RoomData room, string level = null)
        {
            var name = room == null ? "Main door" : RoomLabel.TitleCase(room.Name);
            var type = room?.Type ?? RoomType.Hallway;
            return new PlaceLook(RoomStyle.Icon(type), RoomStyle.Colour(type), level == null ? name : $"{name} · {level}");
        }

        /// <summary>The home as a whole, under a name.</summary>
        public static PlaceLook Home(string name) => new(Icons.Home, Theme.Fill, name);
    }
}
