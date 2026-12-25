using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>The surfaces of a level's walls, split by finish.</summary>
    public sealed class WallMeshes
    {
        public readonly MeshData Interior = new();
        public readonly MeshData Exterior = new();

        /// <summary>The flat tops of full-height pieces, drawn as a section cut.</summary>
        public readonly MeshData Caps = new();

        public readonly MeshData Skirting = new();
    }

    /// <summary>Builds walls with paint on the sides that face a room, render on the sides that face outdoors, and skirting along the rooms.</summary>
    public static class WallMeshBuilder
    {
        const float TopTolerance = 0.001f;
        const float ProbeStep = 0.25f;
        const float ProbeReach = 0.12f;
        const float SkirtingHeight = 0.09f;
        const float SkirtingDepth = 0.012f;
        const float MinRun = 0.02f;

        public static WallMeshes Build(LevelGeometry level)
        {
            var meshes = new WallMeshes();
            var indoors = level.Rooms.Where(r => !r.Outdoor).Select(r => r.Polygon.Select(p => p.ToVector2()).ToList()).ToList();
            foreach (var wall in level.Walls)
                AddWall(meshes, wall, indoors);
            return meshes;
        }

        static void AddWall(WallMeshes meshes, WallData wall, List<List<Vector2>> indoors)
        {
            var frame = new WallFrame(wall);
            var half = wall.Thickness / 2f;
            foreach (var piece in WallSlicer.Slice(wall))
            {
                var (from, to) = (piece.From - half, piece.To - half);
                foreach (var side in new[] { -1f, 1f })
                foreach (var (start, end, inside) in Runs(frame, from, to, side * (half + ProbeReach), indoors))
                {
                    AddSide(inside ? meshes.Interior : meshes.Exterior, frame, start, end, piece.Bottom, piece.Top, side * half);
                    if (inside && piece.Bottom <= TopTolerance && piece.Top > SkirtingHeight)
                        AddSkirting(meshes.Skirting, frame, start, end, side, half);
                }

                MeshData End(bool outermost) => outermost && wall.Exterior ? meshes.Exterior : meshes.Interior;
                AddEnd(End(piece.From <= MinRun), frame, from, -1f, piece, wall.Thickness);
                AddEnd(End(piece.To >= WallSlicer.ExtendedLength(wall) - MinRun), frame, to, 1f, piece, wall.Thickness);

                var middle = (from + to) / 2f;
                var forward = frame.Rotation * Vector3.forward;
                if (piece.Bottom > TopTolerance)
                    meshes.Interior.AddFace(frame.Point(middle, piece.Bottom), Vector3.down, forward, wall.Thickness, piece.Length);
                var isTop = piece.Top >= wall.Height - TopTolerance;
                (isTop ? meshes.Caps : meshes.Interior).AddFace(frame.Point(middle, piece.Top), Vector3.up, forward, wall.Thickness, piece.Length);
            }
        }

        static void AddSide(MeshData mesh, WallFrame frame, float from, float to, float bottom, float top, float across)
        {
            var normal = frame.Rotation * (Vector3.right * Mathf.Sign(across));
            mesh.AddFace(frame.Point((from + to) / 2f, (bottom + top) / 2f, across), normal, Vector3.up, to - from, top - bottom);
        }

        static void AddEnd(MeshData mesh, WallFrame frame, float along, float direction, WallPiece piece, float thickness) =>
            mesh.AddFace(frame.Point(along, (piece.Bottom + piece.Top) / 2f), frame.Rotation * (Vector3.forward * direction), Vector3.up, thickness, piece.Height);

        static void AddSkirting(MeshData mesh, WallFrame frame, float from, float to, float side, float half) =>
            mesh.AddRoundedBox(frame.Point((from + to) / 2f, SkirtingHeight / 2f, side * (half + SkirtingDepth / 2f)), frame.Rotation,
                new Vector3(SkirtingDepth, SkirtingHeight, to - from), 0.003f, Vector3.zero, segments: 1);

        /// <summary>Splits a wall side into stretches that face a room and stretches that face outdoors.</summary>
        static IEnumerable<(float from, float to, bool inside)> Runs(WallFrame frame, float from, float to, float across, List<List<Vector2>> indoors)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt((to - from) / ProbeStep));
            var step = (to - from) / steps;
            bool Inside(int i) => indoors.Any(room => PolygonTriangulator.Contains(room, frame.Plan(from + (i + 0.5f) * step, across)));

            var start = 0;
            var current = Inside(0);
            for (var i = 1; i <= steps; i++)
            {
                if (i < steps && Inside(i) == current)
                    continue;
                if ((i - start) * step > MinRun)
                    yield return (from + start * step, from + i * step, current);
                start = i;
                current = !current;
            }
        }
    }
}
