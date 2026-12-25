using UnityEngine;
using static FloorPlanViz.Geometry.Joinery;

namespace FloorPlanViz.Geometry
{
    static class BathroomRecipes
    {
        public static void Toilet(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float tank = 0.17f;
            const float rim = 0.4f;
            canvas.Box(FurnitureSlot.Ceramic, V(0f, (rim - 0.02f + h - 0.03f) / 2f, (tank - d) / 2f), V(w, h - rim - 0.01f, tank), 0.03f);
            canvas.Box(FurnitureSlot.Ceramic, V(0f, h - 0.02f, (tank - d) / 2f), V(w, 0.035f, tank), 0.014f);
            canvas.Cylinder(FurnitureSlot.Metal, V(0f, h - 0.004f, (tank - d) / 2f), 0.02f, 0.004f);
            canvas.Box(FurnitureSlot.Ceramic, V(0f, rim / 2f, tank - d / 2f + 0.03f), V(w * 0.62f, rim, 0.26f), 0.05f);

            var bowlLength = d - tank - 0.01f;
            var centre = V(0f, 0f, d / 2f - bowlLength / 2f);
            var oval = new Vector2(w / bowlLength, 1f);
            var r = bowlLength / 2f;
            canvas.Lathe(FurnitureSlot.Ceramic, centre, new Vector2[]
            {
                new(r * 0.62f, 0f), new(r * 0.6f, 0.06f), new(r * 0.62f, 0.16f), new(r * 0.78f, 0.27f), new(r * 0.95f, 0.35f), new(r * 0.98f, rim - 0.01f), new(0f, rim),
            }, oval, segments: 28);
            canvas.Lathe(FurnitureSlot.Ceramic, centre, new Vector2[]
            {
                new(r * 0.97f, rim + 0.004f), new(r, rim + 0.012f), new(r, rim + 0.03f), new(r * 0.95f, rim + 0.042f), new(0f, rim + 0.047f),
            }, oval, segments: 28);
        }

        /// <summary>A vanity unit with one basin, or two when it is wide enough.</summary>
        public static void Washbasin(FurnitureCanvas canvas, Vector3 size)
        {
            const float top = 0.84f;
            const float slab = 0.045f;
            var (w, d) = (size.x, size.z);
            var carcass = d - FrontDepth - 0.01f;
            var z = -(d - carcass) / 2f;
            var basins = w >= 1.25f ? 2 : 1;

            canvas.Box(FurnitureSlot.Black, V(0f, 0.04f, z - 0.02f), V(w - 0.06f, 0.08f, carcass - 0.06f));
            foreach (var side in new[] { -1f, 1f })
                canvas.Box(FurnitureSlot.Wood, V(side * (w / 2f - 0.02f), (0.08f + top - slab) / 2f, z), V(0.02f, top - slab - 0.08f, carcass));
            Fronts(canvas, FurnitureSlot.Wood, w - 0.02f, 0.08f, top - slab - 0.004f, z + carcass / 2f, Mathf.Max(basins, Mathf.RoundToInt(w / 0.45f)), 2, doors: false);

            var pitch = w / basins;
            var holes = new Rect[basins];
            for (var i = 0; i < basins; i++)
            {
                var x = (i + 0.5f) * pitch - w / 2f;
                holes[i] = new Rect(x - Mathf.Min(pitch * 0.72f, 0.52f) / 2f, -d / 2f + 0.11f, Mathf.Min(pitch * 0.72f, 0.52f), d - 0.16f);
                Tap(canvas, V(x, top, -d / 2f + 0.055f), size.y - top, d * 0.36f);
            }
            Worktop(canvas, FurnitureSlot.Ceramic, w, d, top, slab, holes);
            foreach (var hole in holes)
                Basin(canvas, FurnitureSlot.Ceramic, hole, top - 0.002f, 0.12f);
        }

        /// <summary>A bathtub with its taps at one end.</summary>
        public static void Bathtub(FurnitureCanvas canvas, Vector3 size)
        {
            const float rim = 0.56f;
            var plan = new Vector2(size.x, size.z);
            canvas.Loft(FurnitureSlot.Ceramic, Vector3.zero, plan, 0.12f, new Vector2[]
            {
                new(-0.035f, 0f), new(-0.02f, 0.1f), new(-0.012f, rim - 0.05f), new(0f, rim - 0.035f), new(0f, rim - 0.01f), new(-0.012f, rim),
                new(-0.06f, rim), new(-0.075f, rim - 0.015f), new(-0.1f, 0.3f), new(-0.13f, 0.19f), new(-0.19f, 0.15f),
            });
            var end = -size.x / 2f + 0.04f;
            canvas.Rod(FurnitureSlot.Metal, V(end, rim, 0f), V(end, size.y - 0.02f, 0f), 0.014f);
            canvas.Rod(FurnitureSlot.Metal, V(end, size.y - 0.03f, 0f), V(end + 0.15f, size.y - 0.05f, 0f), 0.013f);
            foreach (var side in new[] { -0.09f, 0.09f })
                canvas.Cylinder(FurnitureSlot.Metal, V(end, rim, side), 0.02f, 0.05f, 0.016f);
            canvas.Cylinder(FurnitureSlot.Metal, V(end + 0.32f, 0.15f, 0f), 0.025f, 0.004f);
        }

        /// <summary>A shower tray in a glass corner, with a rain head on the back wall.</summary>
        public static void Shower(FurnitureCanvas canvas, Vector3 size)
        {
            const float tray = 0.07f;
            const float glass = 0.01f;
            var (w, h, d) = (size.x, size.y, size.z);
            canvas.Loft(FurnitureSlot.Ceramic, Vector3.zero, new Vector2(w, d), 0.03f, new Vector2[]
            {
                new(0f, 0f), new(0f, tray - 0.01f), new(-0.01f, tray), new(-0.05f, tray), new(-0.06f, tray - 0.025f),
            });
            canvas.Cylinder(FurnitureSlot.Metal, V(0f, tray - 0.025f, 0f), 0.045f, 0.004f);

            var paneHeight = h - 0.12f - tray;
            var y = tray + paneHeight / 2f;
            var panel = w * 0.55f;
            var front = d / 2f - 0.025f;
            var side = w / 2f - 0.025f;
            canvas.Box(FurnitureSlot.Glass, V(-w / 2f + 0.025f + panel / 2f, y, front), V(panel, paneHeight, glass));
            canvas.Box(FurnitureSlot.Glass, V(side, y, 0f), V(glass, paneHeight, d - 0.05f));
            var posts = new[] { V(-side, 0f, front), V(-side + panel, 0f, front), V(side, 0f, front), V(side, 0f, -front) };
            foreach (var post in posts)
                canvas.Rod(FurnitureSlot.Metal, post + Vector3.up * tray, post + Vector3.up * (tray + paneHeight), 0.009f);
            canvas.Rod(FurnitureSlot.Metal, posts[0] + Vector3.up * (tray + paneHeight), posts[2] + Vector3.up * (tray + paneHeight), 0.009f);
            canvas.Rod(FurnitureSlot.Metal, posts[2] + Vector3.up * (tray + paneHeight), posts[3] + Vector3.up * (tray + paneHeight), 0.009f);

            var wall = -d / 2f + 0.03f;
            canvas.Rod(FurnitureSlot.Metal, V(0f, 1f, wall), V(0f, h - 0.03f, wall), 0.011f);
            canvas.Rod(FurnitureSlot.Metal, V(0f, h - 0.03f, wall), V(0f, h - 0.03f, wall + d * 0.35f), 0.011f);
            canvas.Cylinder(FurnitureSlot.Metal, V(0f, h - 0.065f, wall + d * 0.35f), 0.11f, 0.014f);
            canvas.Rod(FurnitureSlot.Metal, V(-0.1f, 1.05f, wall + 0.02f), V(0.1f, 1.05f, wall + 0.02f), 0.02f);
        }
    }
}
