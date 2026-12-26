using System;

namespace FloorPlanViz.Data
{
    /// <summary>Where a photo is taken from.</summary>
    public enum PhotoVantage
    {
        /// <summary>From outside, as the model stands on the plan's page.</summary>
        Above,

        /// <summary>From where someone stands in the home.</summary>
        Inside,
    }

    public enum PhotoStyle
    {
        AsDesigned,

        /// <summary>Unlike the others, it also changes the furniture and adds decor.</summary>
        Modern,

        Scandinavian,
        Japandi,
        Kerala,
    }

    public enum PhotoLight
    {
        Day,
        Evening,
    }

    public enum PhotoQuality
    {
        Standard,

        /// <summary>Finer detail, at a higher price.</summary>
        Best,
    }

    public enum PhotoState
    {
        Running,
        Done,
        Failed,
    }

    /// <summary>What to make a photo of, and how it should look.</summary>
    public sealed class PhotoRequest
    {
        public PhotoVantage View { get; set; }
        public PhotoStyle Style { get; set; }
        public PhotoLight Light { get; set; }
        public PhotoQuality Quality { get; set; }

        /// <summary>What the user asks for in their own words, or null.</summary>
        public string Wishes { get; set; }

        /// <summary>The level the viewer stands on, or the only one on show, as the server numbers it. Null for the whole building.</summary>
        public int? Level { get; set; }

        /// <summary>The room the viewer stands in, or null.</summary>
        public string Room { get; set; }

        public bool Roofed { get; set; }
    }

    /// <summary>A photorealistic picture of a plan's model, or one that is still being made.</summary>
    public sealed class Photo
    {
        public string Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Title { get; set; }
        public PhotoVantage View { get; set; }
        public PhotoStyle Style { get; set; }
        public PhotoLight Light { get; set; }
        public PhotoQuality Quality { get; set; }
        public string Wishes { get; set; }

        /// <summary>Whether the plan is still as the photo shows it.</summary>
        public bool IsCurrent { get; set; } = true;

        public PhotoState State { get; set; }
        public string Error { get; set; }
    }
}
