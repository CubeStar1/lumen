using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Curtains at the windows of living spaces, gathered to either side of the glass.</summary>
    public static class SoftFurnishings
    {
        const float Clearance = 0.1f;
        const float FoldPitch = 0.085f;
        const float FoldDepth = 0.032f;
        const float SideReach = 0.12f;
        const float HeadLift = 0.16f;
        const float RodRadius = 0.011f;
        const float FloorGap = 0.015f;
        const float RoomProbe = 0.3f;
        const float WallReach = 0.35f;
        const int StepsPerFold = 8;

        static readonly RoomType[] Curtained = { RoomType.Living, RoomType.Bedroom, RoomType.Dining };

        /// <summary>The cloth of every curtain, and the rods they hang from.</summary>
        public static (MeshData cloth, MeshData rods) Curtains(LevelGeometry level)
        {
            var (cloth, rods) = (new MeshData(), new MeshData());
            OpeningMeshBuilder.Each(level.Walls, o => o == OpeningType.Window, (frame, _) =>
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    if (HangsOn(level, frame, side))
                        Hang(cloth, rods, frame, side, level.Height);
                }
            });
            return (cloth, rods);
        }

        static bool HangsOn(LevelGeometry level, OpeningFrame frame, float side)
        {
            bool Room(float along, float reach) => level.Rooms.Any(r => Curtained.Contains(r.Type) &&
                PolygonTriangulator.Contains(r.Polygon.Select(p => p.ToVector2()).ToList(),
                    frame.Wall.Plan(frame.Offset + along, side * (frame.Thickness / 2f + reach))));

            var half = frame.Width / 2f + WallReach;
            return Room(-half, RoomProbe) && Room(half, RoomProbe) && !Blocked(level, frame, side);
        }

        /// <summary>Whether furniture taller than the sill stands where the cloth would fall.</summary>
        static bool Blocked(LevelGeometry level, OpeningFrame frame, float side) => level.Fixtures.Any(f =>
            f.Height > frame.Sill && f.Contains(frame.Wall.Plan(frame.Offset, side * (frame.Thickness / 2f + Clearance)), frame.Width / 2f));

        static void Hang(MeshData cloth, MeshData rods, OpeningFrame frame, float side, float ceiling)
        {
            var across = side * (frame.Thickness / 2f + Clearance);
            var top = Mathf.Min(frame.Head + HeadLift, ceiling - 0.06f);
            var reach = frame.Width / 2f + SideReach;
            var gather = Mathf.Clamp(frame.Width * 0.24f, 0.24f, 0.5f);

            var rodLift = Vector3.up * (RodRadius * 1.5f);
            rods.AddLathe(frame.Point(-reach - 0.06f, top, across) + rodLift, frame.Wall.Rotation * Quaternion.Euler(90f, 0f, 0f),
                new[] { new Vector2(0f, 0f), new Vector2(RodRadius, 0f), new Vector2(RodRadius, reach * 2f + 0.12f), new Vector2(0f, reach * 2f + 0.12f) },
                10, Vector2.one);
            foreach (var end in new[] { -1f, 1f })
                AddCloth(cloth, frame, end * (reach - gather / 2f), across, gather, top);
        }

        /// <summary>A pleated sheet, seen from both sides, that flares slightly towards the floor.</summary>
        static void AddCloth(MeshData mesh, OpeningFrame frame, float centre, float across, float width, float top)
        {
            var folds = Mathf.Max(3, Mathf.RoundToInt(width / FoldPitch));
            var columns = folds * StepsPerFold + 1;
            const int rows = 5;
            foreach (var face in new[] { 1f, -1f })
            {
                mesh.AddPatch(columns, rows, (i, j) =>
                {
                    var (u, v) = (i / (columns - 1f), j / (rows - 1f));
                    var phase = (face > 0f ? u : 1f - u) * folds * 2f * Mathf.PI;
                    var depth = FoldDepth * Mathf.Lerp(1.25f, 0.6f, v);
                    var along = centre + face * (u - 0.5f) * width * Mathf.Lerp(1.06f, 1f, v);
                    var slope = depth * folds * 2f * Mathf.PI / width * Mathf.Cos(phase);
                    var normal = frame.Wall.Rotation * new Vector3(1f, 0f, -slope).normalized * face;
                    var position = frame.Point(along, Mathf.Lerp(FloorGap, top, v), across + depth * Mathf.Sin(phase));
                    return new SurfacePoint(position, normal, new Vector2(u * width * 2.4f, v * top));
                });
            }
        }
    }
}
