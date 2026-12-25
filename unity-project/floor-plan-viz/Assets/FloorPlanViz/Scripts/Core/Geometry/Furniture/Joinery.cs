using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Details shared between recipes: legs, door and drawer fronts, worktops and taps.</summary>
    static class Joinery
    {
        const float FrontGap = 0.006f;
        const float FrontThickness = 0.018f;
        const float EdgeRadius = 0.004f;

        public static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// <summary>Four tapered legs just inside the corners of a footprint.</summary>
        public static void Legs(FurnitureCanvas canvas, FurnitureSlot slot, float width, float depth, float height, float radius,
            float inset, float splay = 0f)
        {
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                var top = V(x * (width / 2f - inset - splay), height, z * (depth / 2f - inset - splay));
                var foot = V(x * (width / 2f - inset), 0f, z * (depth / 2f - inset));
                canvas.Rod(slot, foot, top, radius * 0.7f, radius);
            }
        }

        /// <summary>
        /// A grid of door or drawer fronts over the front of a cabinet, with a dark shadow line between them.
        /// <paramref name="face"/> is the z of the carcass front.
        /// </summary>
        public static void Fronts(FurnitureCanvas canvas, FurnitureSlot slot, float width, float bottom, float top, float face,
            int columns, int rows, bool doors)
        {
            var (cellWidth, cellHeight) = (width / columns, (top - bottom) / rows);
            canvas.Box(FurnitureSlot.Black, V(0f, (bottom + top) / 2f, face), V(width - 0.004f, top - bottom - 0.004f, 0.004f));
            for (var column = 0; column < columns; column++)
            for (var row = 0; row < rows; row++)
            {
                var centre = V((column + 0.5f) * cellWidth - width / 2f, bottom + (row + 0.5f) * cellHeight, face + FrontThickness / 2f);
                canvas.Box(slot, centre, V(cellWidth - FrontGap, cellHeight - FrontGap, FrontThickness), EdgeRadius);
                if (doors)
                {
                    var hinge = column % 2 == 0 ? 1f : -1f;
                    var length = Mathf.Min(cellHeight * 0.4f, 0.3f);
                    Handle(canvas, centre + V(hinge * (cellWidth / 2f - 0.045f), 0f, FrontThickness / 2f), Vector3.up * length);
                }
                else
                    Handle(canvas, centre + V(0f, cellHeight * 0.18f, FrontThickness / 2f), Vector3.right * Mathf.Min(cellWidth * 0.35f, 0.18f));
            }
        }

        public static float FrontDepth => FrontThickness + HandleReach + HandleRadius;

        const float HandleReach = 0.02f;
        const float HandleRadius = 0.005f;

        static void Handle(FurnitureCanvas canvas, Vector3 centre, Vector3 span)
        {
            var bar = centre + Vector3.forward * HandleReach;
            canvas.Rod(FurnitureSlot.Black, bar - span / 2f, bar + span / 2f, HandleRadius);
            foreach (var side in new[] { -0.4f, 0.4f })
                canvas.Rod(FurnitureSlot.Black, centre + span * side, bar + span * side, HandleRadius * 0.8f);
        }

        /// <summary>A slab with a rectangular hole for each basin set into it.</summary>
        public static void Worktop(FurnitureCanvas canvas, FurnitureSlot slot, float width, float depth, float top, float thickness, Rect[] holes)
        {
            var y = top - thickness / 2f;
            if (holes.Length == 0)
            {
                canvas.Box(slot, V(0f, y, 0f), V(width, thickness, depth), EdgeRadius);
                return;
            }

            void Slab(float x0, float x1, float z0, float z1)
            {
                if (x1 - x0 > 0.001f && z1 - z0 > 0.001f)
                    canvas.Box(slot, V((x0 + x1) / 2f, y, (z0 + z1) / 2f), V(x1 - x0, thickness, z1 - z0));
            }

            var cursor = -width / 2f;
            System.Array.Sort(holes, (a, b) => a.xMin.CompareTo(b.xMin));
            foreach (var hole in holes)
            {
                Slab(cursor, hole.xMin, -depth / 2f, depth / 2f);
                Slab(hole.xMin, hole.xMax, -depth / 2f, hole.yMin);
                Slab(hole.xMin, hole.xMax, hole.yMax, depth / 2f);
                cursor = hole.xMax;
            }
            Slab(cursor, width / 2f, -depth / 2f, depth / 2f);
        }

        /// <summary>The inside of a rectangular basin hanging from a hole in a worktop.</summary>
        public static void Basin(FurnitureCanvas canvas, FurnitureSlot slot, Rect hole, float top, float drop)
        {
            var centre = V(hole.center.x, top - drop, hole.center.y);
            var middle = centre + Vector3.up * (drop / 2f);
            canvas.Face(slot, centre, Vector3.up, Vector3.forward, hole.width, hole.height);
            canvas.Face(slot, middle + Vector3.right * hole.width / 2f, Vector3.left, Vector3.up, hole.height, drop);
            canvas.Face(slot, middle + Vector3.left * hole.width / 2f, Vector3.right, Vector3.up, hole.height, drop);
            canvas.Face(slot, middle + Vector3.forward * hole.height / 2f, Vector3.back, Vector3.up, hole.width, drop);
            canvas.Face(slot, middle + Vector3.back * hole.height / 2f, Vector3.forward, Vector3.up, hole.width, drop);
            canvas.Cylinder(FurnitureSlot.Black, centre, 0.022f, 0.003f);
        }

        /// <summary>A swan-neck tap whose spout reaches forwards from its foot.</summary>
        public static void Tap(FurnitureCanvas canvas, Vector3 foot, float height, float reach)
        {
            const float radius = 0.011f;
            canvas.Cylinder(FurnitureSlot.Metal, foot, 0.022f, 0.02f);
            var bends = new[]
            {
                foot, foot + V(0f, height * 0.8f, 0f), foot + V(0f, height - radius, reach * 0.3f),
                foot + V(0f, height - radius, reach * 0.75f), foot + V(0f, height * 0.75f, reach),
            };
            for (var i = 0; i + 1 < bends.Length; i++)
                canvas.Rod(FurnitureSlot.Metal, bends[i], bends[i + 1], radius);
            canvas.Rod(FurnitureSlot.Metal, foot + V(0.02f, 0.03f, 0f), foot + V(0.07f, 0.05f, 0f), 0.007f);
        }
    }
}
