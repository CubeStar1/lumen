using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Data
{
    public sealed class BuildingGeometry
    {
        public PlanBounds Bounds { get; set; }
        public List<LevelGeometry> Levels { get; set; } = new();

        public IEnumerable<RoomData> Rooms => Levels.SelectMany(l => l.Rooms);

        public LevelGeometry Ground => Levels.OrderBy(l => l.Elevation).First();
    }

    public sealed class LevelGeometry
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public float Elevation { get; set; }
        public float Height { get; set; }
        public List<RoomData> Rooms { get; set; } = new();
        public List<WallData> Walls { get; set; } = new();
        public List<StairData> Stairs { get; set; } = new();
        public List<ColumnData> Columns { get; set; } = new();
        public List<SlabData> Slabs { get; set; } = new();

        /// <summary>Covers the indoor rooms that no level lies above, resting on top of the walls.</summary>
        public List<SlabData> Roofs { get; set; } = new();

        /// <summary>The slopes of the pitched roofs over this level.</summary>
        public List<RoofPlaneData> Pitched { get; set; } = new();

        public List<FixtureData> Fixtures { get; set; } = new();

        /// <summary>Everything drawn from the walls relies on no two of them lying on top of each other, so they are sorted out as a plan is read.</summary>
        [OnDeserialized]
        void TidyWalls(StreamingContext _) => Walls = WallTidier.Tidy(Walls);
    }

    public sealed class PlanBounds
    {
        public PlanPoint Min { get; set; }
        public PlanPoint Max { get; set; }

        public Vector2 Size => Max.ToVector2() - Min.ToVector2();
    }

    public sealed class RoomData
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public RoomType Type { get; set; }
        public bool Outdoor { get; set; }
        public List<PlanPoint> Polygon { get; set; } = new();
        public List<List<PlanPoint>> Holes { get; set; } = new();
        public PlanPoint Centroid { get; set; }
        public float Area { get; set; }

        /// <summary>An empty living space that the server can suggest furniture for.</summary>
        public bool Furnishable { get; set; }
    }

    public sealed class WallData
    {
        public string Id { get; set; }
        public PlanPoint Start { get; set; }
        public PlanPoint End { get; set; }
        public WallKind Kind { get; set; }
        public float Thickness { get; set; }
        public float Height { get; set; }
        public bool Exterior { get; set; }
        public List<OpeningData> Openings { get; set; } = new();
    }

    public sealed class OpeningData
    {
        public string Id { get; set; }
        public OpeningType Type { get; set; }
        public float Offset { get; set; }
        public float Width { get; set; }
        public float Sill { get; set; }
        public float Head { get; set; }
    }

    /// <summary>A staircase, heights relative to its level's floor. One arriving from the level below has no steps, only the railing round its well.</summary>
    public sealed class StairData
    {
        public string Id { get; set; }
        public StairDirection Direction { get; set; }
        public float Riser { get; set; }
        public List<StepData> Steps { get; set; } = new();
        public List<LandingData> Landings { get; set; } = new();
        public List<List<PlanPoint3>> Railings { get; set; } = new();
        public List<PlanPoint> Footprint { get; set; } = new();
    }

    /// <summary>One step. Its first two corners are its front edge, and its underside slopes from Bottom there to BottomBack at the opposite edge.</summary>
    public sealed class StepData
    {
        public List<PlanPoint> Corners { get; set; } = new();
        public float Bottom { get; set; }
        public float BottomBack { get; set; }
        public float Top { get; set; }
    }

    public sealed class LandingData
    {
        public List<PlanPoint> Polygon { get; set; } = new();
        public float Bottom { get; set; }
        public float Height { get; set; }
    }

    public sealed class ColumnData
    {
        public PlanPoint Position { get; set; }
        public float Size { get; set; }
        public float Height { get; set; }
    }

    /// <summary>A piece of furniture or a fitting, as a rectangle on its level's floor.</summary>
    public sealed class FixtureData
    {
        public string Id { get; set; }
        public FixtureType Type { get; set; }
        public string Room { get; set; }
        public PlanPoint Position { get; set; }
        public float Width { get; set; }
        public float Depth { get; set; }
        public float Height { get; set; }

        /// <summary>Direction the front faces, in degrees anticlockwise from plan +x.</summary>
        public float Rotation { get; set; }

        public FixtureSource Source { get; set; }

        public Vector3 Size => new(Width, Height, Depth);

        /// <summary>Unit vector towards the front, in plan coordinates.</summary>
        public Vector2 Front => new(Mathf.Cos(Rotation * Mathf.Deg2Rad), Mathf.Sin(Rotation * Mathf.Deg2Rad));

        /// <summary>A plan point as (along the width, towards the front) from the piece's centre.</summary>
        public Vector2 ToLocal(Vector2 point)
        {
            var offset = point - Position.ToVector2();
            var front = Front;
            return new Vector2(offset.x * front.y - offset.y * front.x, Vector2.Dot(offset, front));
        }

        public bool Contains(Vector2 point, float margin = 0f)
        {
            var local = ToLocal(point);
            return Mathf.Abs(local.x) <= Width / 2f + margin && Mathf.Abs(local.y) <= Depth / 2f + margin;
        }

        public Vector2[] Corners()
        {
            var front = Front * (Depth / 2f);
            var side = new Vector2(Front.y, -Front.x) * (Width / 2f);
            var centre = Position.ToVector2();
            return new[] { centre - side - front, centre + side - front, centre + side + front, centre - side + front };
        }
    }

    /// <summary>One slope of a pitched roof, its corners counter-clockwise with heights from its level's floor.</summary>
    public sealed class RoofPlaneData
    {
        public List<PlanPoint3> Corners { get; set; } = new();
    }

    public sealed class SlabData
    {
        public List<PlanPoint> Outline { get; set; } = new();
        public List<List<PlanPoint>> Holes { get; set; } = new();
        public float Thickness { get; set; }
    }
}
