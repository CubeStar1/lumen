namespace FloorPlanViz.Data
{
    /// <summary>Room uses. New values go at the end: materials store these as integers.</summary>
    public enum RoomType
    {
        Living,
        Bedroom,
        Kitchen,
        Bathroom,
        Dining,
        Hallway,
        Balcony,
        Utility,
        Other,
        Toilet,
        Staircase,
        Porch,
        Terrace,
        Store,
        Garage,
    }

    public enum OpeningType
    {
        Door,
        Window,
        SlidingDoor,
        Opening,
    }

    public enum WallKind
    {
        Exterior,
        Interior,
        Partition,
        Low,
        Parapet,
    }

    public enum StairDirection
    {
        Up,
        Down,
    }

    public enum FixtureType
    {
        Other,
        BedSingle,
        BedDouble,
        Wardrobe,
        Nightstand,
        Dresser,
        Sofa,
        Armchair,
        CoffeeTable,
        TvUnit,
        Bookshelf,
        Rug,
        DiningTable,
        Chair,
        Desk,
        OfficeChair,
        KitchenCounter,
        KitchenIsland,
        Fridge,
        Stove,
        Sink,
        Toilet,
        Washbasin,
        Bathtub,
        Shower,
        WashingMachine,
        Car,
        Plant,
    }

    public enum FixtureSource
    {
        Drawn,
        Suggested,
    }

    public static class PlanEnumExtensions
    {
        /// <summary>The original room type whose material and style a newer type borrows.</summary>
        public static RoomType Base(this RoomType type) => type switch
        {
            RoomType.Toilet => RoomType.Bathroom,
            RoomType.Staircase => RoomType.Hallway,
            RoomType.Porch or RoomType.Terrace => RoomType.Balcony,
            RoomType.Store or RoomType.Garage => RoomType.Utility,
            _ => type,
        };

        /// <summary>Worktops that a sink or hob can be set into.</summary>
        public static bool IsCounter(this FixtureType type) => type is FixtureType.KitchenCounter or FixtureType.KitchenIsland;

        /// <summary>Whether a walker bumps into the piece. Rugs are flat, and chairs would only get in the way.</summary>
        public static bool IsObstacle(this FixtureType type) =>
            type is not (FixtureType.Rug or FixtureType.Chair or FixtureType.OfficeChair);

        public static bool IsDoor(this OpeningType type) => type is OpeningType.Door or OpeningType.SlidingDoor;
    }
}
