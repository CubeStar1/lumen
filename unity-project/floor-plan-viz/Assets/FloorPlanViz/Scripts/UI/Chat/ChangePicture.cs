using System.Collections.Generic;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A room before a change and after it, seen from the same place.</summary>
    public sealed class ChangePicture
    {
        /// <summary>Something that is different, at a place given as shares of the picture's width and height from the bottom left.</summary>
        public readonly struct Spot
        {
            public readonly Vector2 Place;
            public readonly ChangeKind Kind;

            public Spot(Vector2 place, ChangeKind kind) => (Place, Kind) = (place, kind);
        }

        public Texture2D Before { get; set; }
        public Texture2D After { get; set; }
        public List<Spot> Spots { get; set; } = new();
    }
}
