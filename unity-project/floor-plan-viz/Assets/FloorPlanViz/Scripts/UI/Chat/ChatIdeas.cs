using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Model;

namespace FloorPlanViz.UI
{
    /// <summary>Things worth asking about a plan, or about one of its rooms, to start a conversation from.</summary>
    public static class ChatIdeas
    {
        const int MostIdeas = 3;

        public static List<string> For(BuildingGeometry geometry, RoomData room) =>
            (room == null ? ForPlan(geometry) : ForRoom(room)).Take(MostIdeas).ToList();

        public static readonly IReadOnlyList<string> ForVastu = new[]
        {
            "Improve the Vastu of this home",
            "Where should a pooja room go?",
            "Which rooms get the morning sun?",
        };

        public static readonly IReadOnlyList<string> ForSunlight = new[]
        {
            "Which room is best for a desk?",
            "Which bedroom stays coolest?",
            "How could the home get more sun?",
        };

        static IEnumerable<string> ForPlan(BuildingGeometry geometry)
        {
            var rooms = geometry.Rooms.Where(r => !r.Outdoor).ToList();
            if (rooms.Any(r => r.Furnishable))
                yield return "Furnish the empty rooms";
            var bedrooms = rooms.Where(r => r.Type == RoomType.Bedroom).OrderBy(r => r.Area).ToList();
            if (bedrooms.Count > 1)
                yield return $"Turn {RoomLabel.TitleCase(bedrooms[0].Name)} into a study";
            yield return "Which rooms get no daylight?";
            if (rooms.Any(r => r.Type == RoomType.Kitchen))
                yield return "Make the kitchen bigger";
            yield return "What would you improve here?";
        }

        static IEnumerable<string> ForRoom(RoomData room)
        {
            if (room.Furnishable)
                yield return "Furnish this room";
            else if (room.Type == RoomType.Living)
                yield return "Set this up for movie nights";
            else if (room.Type == RoomType.Bedroom)
                yield return "Could it fit a desk?";
            else if (room.Type == RoomType.Kitchen)
                yield return "Could it fit an island?";
            if (!room.Outdoor)
                yield return "Add a window here";
            yield return "Make this room bigger";
            yield return "What would you improve here?";
        }
    }
}
