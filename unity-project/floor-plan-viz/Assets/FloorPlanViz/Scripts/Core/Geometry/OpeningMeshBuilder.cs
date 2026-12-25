using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>
    /// Dresses the openings in a level's walls: door linings and architraves, thresholds, window frames, panes and sills.
    /// Every board either stands proud of the wall or lines the inside of the opening, so no visible face shares a plane with it.
    /// </summary>
    public static class OpeningMeshBuilder
    {
        public const float Lining = 0.025f;

        const float LiningLip = 0.004f;
        const float CasingWidth = 0.07f;
        const float CasingDepth = 0.016f;
        const float CasingReveal = 0.008f;
        const float Threshold = 0.006f;
        const float SashWidth = 0.055f;
        const float SashDepth = 0.06f;
        const float PaneThickness = 0.012f;
        const float SillReach = 0.05f;
        const float SillThickness = 0.03f;
        const float WideWindow = 1.1f;

        /// <summary>White joinery around doors, and window boards.</summary>
        public static MeshData Trim(IEnumerable<WallData> walls)
        {
            var mesh = new MeshData();
            Each(walls, o => o.IsDoor(), (frame, _) => AddDoorway(mesh, frame));
            Each(walls, o => o == OpeningType.Window, (frame, _) => AddSill(mesh, frame));
            return mesh;
        }

        /// <summary>Slim dark window frames, with a mullion in the wide ones.</summary>
        public static MeshData Sashes(IEnumerable<WallData> walls)
        {
            var mesh = new MeshData();
            Each(walls, o => o == OpeningType.Window, (frame, _) => AddSash(mesh, frame));
            return mesh;
        }

        public static MeshData Panes(IEnumerable<WallData> walls)
        {
            var mesh = new MeshData();
            Each(walls, o => o == OpeningType.Window, (frame, _) =>
                frame.Box(mesh, 0f, (frame.Sill + frame.Head) / 2f, 0f,
                    new Vector3(PaneThickness, frame.Head - frame.Sill - SashWidth, frame.Width - SashWidth)));
            return mesh;
        }

        /// <summary>A strip across each doorway that covers the joint between two floors.</summary>
        public static MeshData Thresholds(IEnumerable<WallData> walls)
        {
            var mesh = new MeshData();
            Each(walls, o => o != OpeningType.Window, (frame, _) =>
                frame.Box(mesh, 0f, Threshold / 2f, 0f, new Vector3(frame.Thickness + 0.01f, Threshold, frame.Width - Lining * 2f), 0.002f));
            return mesh;
        }

        internal static void Each(IEnumerable<WallData> walls, Func<OpeningType, bool> include, Action<OpeningFrame, OpeningData> visit)
        {
            foreach (var wall in walls)
            {
                var frame = new WallFrame(wall);
                foreach (var opening in wall.Openings.Where(o => include(o.Type)))
                    visit(new OpeningFrame(frame, opening, wall.Thickness), opening);
            }
        }

        static void AddDoorway(MeshData mesh, OpeningFrame frame)
        {
            var depth = frame.Thickness + LiningLip * 2f;
            frame.Box(mesh, 0f, frame.Head - Lining / 2f, 0f, new Vector3(depth, Lining, frame.Width - Lining * 2f));
            foreach (var side in new[] { -1f, 1f })
                frame.Box(mesh, side * (frame.Width - Lining) / 2f, frame.Head / 2f, 0f, new Vector3(depth, frame.Head, Lining));

            var inner = frame.Width / 2f - Lining + CasingReveal;
            var top = frame.Head - Lining + CasingReveal;
            foreach (var face in new[] { -1f, 1f })
            {
                var across = face * (frame.Thickness + CasingDepth) / 2f;
                frame.Box(mesh, 0f, top + CasingWidth / 2f, across, new Vector3(CasingDepth, CasingWidth, (inner + CasingWidth) * 2f), 0.004f);
                foreach (var side in new[] { -1f, 1f })
                    frame.Box(mesh, side * (inner + CasingWidth / 2f), top / 2f, across, new Vector3(CasingDepth, top, CasingWidth), 0.004f);
            }
        }

        static void AddSill(MeshData mesh, OpeningFrame frame) =>
            frame.Box(mesh, 0f, frame.Sill + SillThickness / 2f - 0.004f, 0f,
                new Vector3(frame.Thickness + SillReach * 2f, SillThickness, frame.Width + 0.08f), 0.006f);

        static void AddSash(MeshData mesh, OpeningFrame frame)
        {
            var bottom = frame.Sill + SillThickness - 0.004f;
            var height = frame.Head - bottom;
            var middle = (bottom + frame.Head) / 2f;
            const float overlap = 0.002f;
            var full = new Vector3(SashDepth, SashWidth, frame.Width - SashWidth * 2f + overlap);
            frame.Box(mesh, 0f, bottom + SashWidth / 2f, 0f, full);
            frame.Box(mesh, 0f, frame.Head - SashWidth / 2f, 0f, full);
            foreach (var side in new[] { -1f, 1f })
                frame.Box(mesh, side * (frame.Width - SashWidth) / 2f, middle, 0f, new Vector3(SashDepth + overlap, height, SashWidth), 0.004f);
            if (frame.Width > WideWindow)
                frame.Box(mesh, 0f, middle, 0f, new Vector3(SashDepth - overlap, height, SashWidth));
        }
    }
}
