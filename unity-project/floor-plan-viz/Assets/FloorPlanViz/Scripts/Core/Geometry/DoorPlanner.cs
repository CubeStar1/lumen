using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>A door leaf: where it hangs, its size and the turn that opens it. Closed, the leaf runs along local +x from the hinge.</summary>
    public readonly struct DoorLeaf
    {
        public readonly Vector3 Hinge;
        public readonly Quaternion Closed;
        public readonly Vector2 Size;
        public readonly float Swing;
        public readonly bool Glazed;

        /// <summary>For a sliding leaf, how far it travels along local +x to open. Zero for a hinged one.</summary>
        public readonly float Slide;

        public DoorLeaf(Vector3 hinge, Quaternion closed, Vector2 size, float swing, bool glazed, float slide = 0f)
        {
            Hinge = hinge;
            Closed = closed;
            Size = size;
            Swing = swing;
            Glazed = glazed;
            Slide = slide;
        }
    }

    /// <summary>Hangs a leaf in every doorway, opening into the room it serves and against the nearest side wall.</summary>
    public static class DoorPlanner
    {
        public const float LeafThickness = 0.04f;

        const float Gap = 0.004f;
        const float FloorGap = 0.01f;
        const float DoubleDoorWidth = 1.3f;
        const float OpenAngle = 82f;
        const float RoomProbe = 0.4f;

        public static List<DoorLeaf> Plan(LevelGeometry level)
        {
            var leaves = new List<DoorLeaf>();
            OpeningMeshBuilder.Each(level.Walls, o => o.IsDoor(), (frame, opening) =>
            {
                if (opening.Type == OpeningType.SlidingDoor)
                    AddSliding(leaves, frame);
                else
                    AddHinged(leaves, frame, level);
            });
            return leaves;
        }

        static void AddHinged(List<DoorLeaf> leaves, OpeningFrame frame, LevelGeometry level)
        {
            var clear = frame.Width - OpeningMeshBuilder.Lining * 2f - Gap * 2f;
            var height = frame.Head - OpeningMeshBuilder.Lining - Gap - FloorGap;
            var into = OpensTowards(frame, level);
            if (frame.Width > DoubleDoorWidth)
            {
                leaves.Add(Hang(frame, -1f, clear / 2f - Gap / 2f, height, into));
                leaves.Add(Hang(frame, 1f, clear / 2f - Gap / 2f, height, into));
                return;
            }
            var hingeEnd = frame.Offset < frame.Wall.Length / 2f ? -1f : 1f;
            leaves.Add(Hang(frame, hingeEnd, clear, height, into));
        }

        static DoorLeaf Hang(OpeningFrame frame, float end, float width, float height, float into)
        {
            var along = end * (frame.Width / 2f - OpeningMeshBuilder.Lining - Gap);
            var hinge = frame.Point(along, FloorGap, into * (frame.Thickness - LeafThickness) / 2f);
            var run = frame.Wall.Rotation * (Vector3.forward * -end);
            var closed = Quaternion.LookRotation(Vector3.Cross(run, Vector3.up), Vector3.up);
            var towards = frame.Wall.Rotation * (Vector3.right * into);
            var swing = Vector3.Dot(Vector3.Cross(run, towards), Vector3.up) > 0f ? OpenAngle : -OpenAngle;
            return new DoorLeaf(hinge, closed, new Vector2(width, height), swing, glazed: false);
        }

        static void AddSliding(List<DoorLeaf> leaves, OpeningFrame frame)
        {
            const float overlap = 0.05f;
            var clear = frame.Width - OpeningMeshBuilder.Lining * 2f;
            var width = (clear + overlap) / 2f;
            var height = frame.Head - OpeningMeshBuilder.Lining - Gap - FloorGap;
            foreach (var end in new[] { -1f, 1f })
            {
                var hinge = frame.Point(end * clear / 2f, FloorGap, end * (LeafThickness / 2f + 0.002f));
                var run = frame.Wall.Rotation * (Vector3.forward * -end);
                var closed = Quaternion.LookRotation(Vector3.Cross(run, Vector3.up), Vector3.up);
                leaves.Add(new DoorLeaf(hinge, closed, new Vector2(width, height), 0f, glazed: true, slide: end < 0f ? width - overlap * 2f : 0f));
            }
        }

        /// <summary>Which side of the wall the door opens to: indoors rather than out, and a room rather than a hallway.</summary>
        static float OpensTowards(OpeningFrame frame, LevelGeometry level)
        {
            int Rank(float side)
            {
                var point = frame.Wall.Plan(frame.Offset, side * (frame.Thickness / 2f + RoomProbe));
                var room = level.Rooms.FirstOrDefault(r => PolygonTriangulator.Contains(r.Polygon.Select(p => p.ToVector2()).ToList(), point));
                return room == null || room.Outdoor ? 0 : room.Type.Base() is RoomType.Hallway or RoomType.Living ? 1 : 2;
            }
            return Rank(1f) >= Rank(-1f) ? 1f : -1f;
        }
    }
}
