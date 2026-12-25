using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>A wall's own axes: distances along it, and the side its normal points to.</summary>
    readonly struct WallFrame
    {
        public readonly Vector2 Start;
        public readonly Vector2 Direction;
        public readonly Quaternion Rotation;
        public readonly float Length;

        public WallFrame(WallData wall)
        {
            Start = wall.Start.ToVector2();
            var along = wall.End.ToVector2() - Start;
            Length = along.magnitude;
            Direction = along.normalized;
            Rotation = Quaternion.LookRotation(new Vector3(Direction.x, 0f, Direction.y));
        }

        /// <summary>Unit normal in plan coordinates, the wall's local +x.</summary>
        public Vector2 Normal => new(Direction.y, -Direction.x);

        public Vector2 Plan(float along, float across = 0f) => Start + Direction * along + Normal * across;

        public Vector3 Point(float along, float height, float across = 0f)
        {
            var point = Plan(along, across);
            return new Vector3(point.x, height, point.y);
        }
    }

    /// <summary>One opening in a wall, with a helper for the bars and boards that dress it.</summary>
    readonly struct OpeningFrame
    {
        public readonly WallFrame Wall;
        public readonly float Offset;
        public readonly float Width;
        public readonly float Sill;
        public readonly float Head;
        public readonly float Thickness;

        public OpeningFrame(WallFrame wall, OpeningData opening, float thickness)
        {
            Wall = wall;
            Offset = opening.Offset;
            Width = opening.Width;
            Sill = opening.Sill;
            Head = opening.Head;
            Thickness = thickness;
        }

        public Vector3 Point(float along, float height, float across = 0f) => Wall.Point(Offset + along, height, across);

        /// <summary>A box given by its centre and size, as (across the wall, up, along the wall).</summary>
        public void Box(MeshData mesh, float along, float height, float across, Vector3 size, float radius = 0f)
        {
            if (radius > 0f)
                mesh.AddRoundedBox(Point(along, height, across), Wall.Rotation, size, radius, Vector3.zero, segments: 1);
            else
                mesh.AddBox(Point(along, height, across), Wall.Rotation, size);
        }
    }
}
