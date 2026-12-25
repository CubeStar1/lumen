using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Where a picture hangs: the point on the wall behind its centre, and the way it faces.</summary>
    public readonly struct PictureSpot
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public PictureSpot(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
        }
    }

    /// <summary>Hangs a picture on the wall behind each sofa, bed and desk, where no window or door is in the way.</summary>
    public static class PicturePlanner
    {
        const float MaxGap = 0.35f;
        const float HalfWidth = 0.55f;
        const float EyeLevel = 1.62f;

        static readonly FixtureType[] Below = { FixtureType.Sofa, FixtureType.BedDouble, FixtureType.BedSingle, FixtureType.Dresser, FixtureType.DiningTable };

        public static List<PictureSpot> Plan(LevelGeometry level)
        {
            var spots = new List<PictureSpot>();
            foreach (var fixture in level.Fixtures.Where(f => Below.Contains(f.Type)))
            {
                if (Behind(level, fixture) is { } spot)
                    spots.Add(spot);
            }
            return spots;
        }

        static PictureSpot? Behind(LevelGeometry level, FixtureData fixture)
        {
            var back = fixture.Position.ToVector2() - fixture.Front * (fixture.Depth / 2f);
            foreach (var wall in level.Walls.Where(w => w.Height > EyeLevel + 0.4f))
            {
                var frame = new WallFrame(wall);
                var offset = back - frame.Start;
                var along = Vector2.Dot(offset, frame.Direction);
                var across = Vector2.Dot(offset, frame.Normal);
                var side = Mathf.Sign(across);
                var gap = Mathf.Abs(across) - wall.Thickness / 2f;
                var isBehind = Vector2.Dot(frame.Normal * side, fixture.Front) > 0.95f && gap is > -0.1f and < MaxGap;
                if (!isBehind || along < HalfWidth || along > frame.Length - HalfWidth)
                    continue;
                if (wall.Openings.Any(o => Mathf.Abs(o.Offset - along) < o.Width / 2f + HalfWidth && o.Head > EyeLevel - 0.4f))
                    continue;
                var facing = frame.Rotation * (Vector3.right * side);
                return new PictureSpot(frame.Point(along, EyeLevel, side * wall.Thickness / 2f), Quaternion.LookRotation(facing));
            }
            return null;
        }
    }
}
