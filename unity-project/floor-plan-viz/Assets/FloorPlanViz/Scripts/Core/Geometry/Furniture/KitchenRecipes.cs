using System.Linq;
using UnityEngine;
using static FloorPlanViz.Geometry.Joinery;

namespace FloorPlanViz.Geometry
{
    static class KitchenRecipes
    {
        const float WorktopHeight = 0.9f;
        const float WorktopThickness = 0.035f;
        const float Plinth = 0.1f;
        const float BasinDrop = 0.17f;
        const float HobLift = 0.006f;

        /// <summary>A run of base units under a worktop. <paramref name="sinks"/> are the basins to cut into it, as (x, z) rectangles.</summary>
        public static void Counter(FurnitureCanvas canvas, Vector3 size, Rect[] sinks, bool island = false)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            var under = h - WorktopThickness;
            const float overhang = 0.015f;
            var carcass = d - FrontDepth - overhang;
            var z = -(FrontDepth + overhang) / 2f;
            var units = Mathf.Max(1, Mathf.RoundToInt(w / 0.6f));

            canvas.Box(FurnitureSlot.Black, V(0f, Plinth / 2f, z - 0.025f), V(w - (island ? 0.08f : 0f), Plinth, carcass - 0.05f));
            foreach (var side in new[] { -1f, 1f })
                canvas.Box(FurnitureSlot.Painted, V(side * (w / 2f - 0.01f), (Plinth + under) / 2f, z), V(0.02f, under - Plinth, carcass));
            canvas.Box(FurnitureSlot.Painted, V(0f, (Plinth + under) / 2f, z - carcass / 2f + 0.01f), V(w, under - Plinth, 0.02f));
            Fronts(canvas, FurnitureSlot.Painted, w, Plinth, under - 0.004f, z + carcass / 2f, units, 1, doors: true);

            Worktop(canvas, FurnitureSlot.Stone, w, d, h, WorktopThickness, sinks.ToArray());
            foreach (var sink in sinks)
                Basin(canvas, FurnitureSlot.Metal, sink, h - 0.002f, BasinDrop);
        }

        /// <summary>The opening a sink of this footprint needs, leaving room behind it for the tap.</summary>
        public static Rect SinkHole(Vector2 centre, float width, float depth)
        {
            const float tapLedge = 0.07f;
            return new Rect(centre.x - width / 2f, centre.y - depth / 2f + tapLedge, width, depth - tapLedge);
        }

        /// <summary>The tap of a sink set into a counter; the counter draws the basin itself.</summary>
        public static void InsetSink(FurnitureCanvas canvas, Vector3 size, float worktop) =>
            Tap(canvas, V(0f, worktop, -size.z / 2f + 0.03f), Mathf.Max(size.y - WorktopHeight, 0.2f), Mathf.Min(0.2f, size.z * 0.45f));

        /// <summary>A sink with a unit of its own.</summary>
        public static void SinkUnit(FurnitureCanvas canvas, Vector3 size)
        {
            Counter(canvas, V(size.x, WorktopHeight, size.z), new[] { SinkHole(Vector2.zero, size.x * 0.7f, size.z * 0.85f) });
            InsetSink(canvas, V(size.x, size.y, size.z * 0.85f), WorktopHeight);
        }

        /// <summary>A glass hob lying on a worktop.</summary>
        public static void InsetHob(FurnitureCanvas canvas, Vector3 size, float worktop)
        {
            canvas.Box(FurnitureSlot.Screen, V(0f, worktop + HobLift / 2f, 0f), V(size.x, HobLift, size.z), 0.002f);
            var top = worktop + HobLift;
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
                Burner(canvas, V(x * size.x * 0.24f, top, z * size.z * 0.23f), x * z > 0f ? 0.09f : 0.07f);
        }

        static void Burner(FurnitureCanvas canvas, Vector3 centre, float radius)
        {
            canvas.Lathe(FurnitureSlot.Metal, centre, new Vector2[] { new(radius, 0f), new(radius, 0.002f), new(radius - 0.006f, 0.002f), new(radius - 0.006f, 0f) });
            canvas.Cylinder(FurnitureSlot.Black, centre, radius * 0.45f, 0.004f);
        }

        /// <summary>A free-standing cooker: hob, control panel and a glass oven door.</summary>
        public static void Cooker(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y - 0.012f, size.z);
            var body = d - 0.05f;
            var front = body / 2f - 0.025f;
            canvas.Box(FurnitureSlot.Black, V(0f, 0.04f, -0.05f), V(w - 0.02f, 0.08f, body - 0.05f));
            canvas.Box(FurnitureSlot.Metal, V(0f, (h + 0.08f) / 2f, -0.025f), V(w - 0.004f, h - 0.08f, body), 0.006f);
            canvas.Box(FurnitureSlot.Screen, V(0f, 0.43f, front + 0.008f), V(w - 0.05f, 0.5f, 0.02f), 0.006f);
            canvas.Rod(FurnitureSlot.Metal, V(-w * 0.36f, 0.64f, front + 0.04f), V(w * 0.36f, 0.64f, front + 0.04f), 0.009f);
            for (var i = 0; i < 5; i++)
                canvas.Rod(FurnitureSlot.Black, V((i - 2f) * w * 0.16f, h - 0.08f, front), V((i - 2f) * w * 0.16f, h - 0.08f, front + 0.03f), 0.018f, 0.015f);
            InsetHob(canvas, V(w - 0.02f, 0f, body - 0.03f), h);
        }

        public static void Fridge(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float door = 0.06f;
            const float reach = 0.045f;
            var split = h * 0.36f;
            var front = d / 2f - reach;
            canvas.Box(FurnitureSlot.Black, V(0f, h / 2f, -(door + reach) / 2f), V(w - 0.01f, h - 0.02f, d - door - reach), 0.006f);
            void Door(float bottom, float top, float handleFrom, float handleTo)
            {
                canvas.Box(FurnitureSlot.Metal, V(0f, (bottom + top) / 2f, front - door / 2f), V(w, top - bottom, door), 0.012f);
                var x = -w / 2f + 0.06f;
                canvas.Rod(FurnitureSlot.Black, V(x, handleFrom, front + 0.03f), V(x, handleTo, front + 0.03f), 0.009f);
                foreach (var y in new[] { handleFrom + 0.04f, handleTo - 0.04f })
                    canvas.Rod(FurnitureSlot.Black, V(x, y, front), V(x, y, front + 0.03f), 0.007f);
            }
            Door(0.03f, split - 0.004f, split - 0.34f, split - 0.06f);
            Door(split + 0.004f, h, split + 0.06f, split + 0.5f);
        }

        public static void WashingMachine(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float reach = 0.035f;
            var front = d / 2f - reach;
            canvas.Box(FurnitureSlot.Ceramic, V(0f, h / 2f + 0.01f, -reach / 2f), V(w, h - 0.02f, d - reach), 0.012f);
            Legs(canvas, FurnitureSlot.Black, w, d - reach * 2f, 0.03f, 0.02f, 0.05f);

            var hub = V(0f, h * 0.45f, front);
            var towardsFront = Quaternion.Euler(90f, 0f, 0f);
            var radius = w * 0.31f;
            canvas.Lathe(FurnitureSlot.Metal, hub, new Vector2[] { new(radius, 0f), new(radius, 0.018f), new(radius - 0.02f, 0.03f), new(radius - 0.035f, 0.02f) },
                tilt: towardsFront, segments: 32);
            canvas.Lathe(FurnitureSlot.Screen, hub, new Vector2[] { new(radius - 0.034f, 0.02f), new(radius * 0.5f, 0.03f), new(0f, 0.034f) },
                tilt: towardsFront, segments: 32);
            canvas.Box(FurnitureSlot.Screen, V(w * 0.12f, h - 0.075f, front), V(w * 0.5f, 0.06f, 0.006f), 0.002f);
            canvas.Rod(FurnitureSlot.Metal, V(-w * 0.28f, h - 0.075f, front), V(-w * 0.28f, h - 0.075f, front + 0.02f), 0.028f, 0.025f);
        }
    }
}
