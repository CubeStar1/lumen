using UnityEngine;
using static FloorPlanViz.Geometry.Joinery;

namespace FloorPlanViz.Geometry
{
    public static class BedroomRecipes
    {
        public const float LampHeight = 0.35f;

        public static void Bed(FurnitureCanvas canvas, Vector3 size, bool twin)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float board = 0.09f;
            const float frameTop = 0.3f;
            const float mattressTop = 0.52f;
            var back = -d / 2f;

            var panels = twin ? 4 : 2;
            for (var i = 0; i < panels; i++)
            {
                var x = ((i + 0.5f) / panels - 0.5f) * w;
                canvas.Box(FurnitureSlot.Fabric, V(x, h / 2f + 0.04f, back + board / 2f), V(w / panels - 0.004f, h - 0.08f, board - 0.02f),
                    0.03f, V(0f, 0f, 0.01f));
            }

            Legs(canvas, FurnitureSlot.Black, w, d, 0.12f, 0.022f, 0.08f);
            var bodyDepth = d - board;
            var middle = board / 2f;
            canvas.Box(FurnitureSlot.Wood, V(0f, (0.1f + frameTop) / 2f, middle), V(w, frameTop - 0.1f, bodyDepth), 0.015f);
            canvas.Box(FurnitureSlot.Linen, V(0f, (frameTop + mattressTop) / 2f - 0.02f, middle - 0.01f),
                V(w - 0.08f, mattressTop - frameTop + 0.04f, bodyDepth - 0.06f), 0.06f, V(0f, 0.008f, 0f));

            var coverLength = bodyDepth * 0.68f;
            var front = d / 2f - 0.01f;
            canvas.Box(FurnitureSlot.Linen, V(0f, mattressTop - 0.075f, front - coverLength / 2f), V(w - 0.02f, 0.21f, coverLength), 0.055f, V(0f, 0.022f, 0f));
            canvas.Box(FurnitureSlot.Fabric, V(0f, mattressTop + 0.022f, front - coverLength - 0.03f), V(w - 0.03f, 0.05f, 0.3f), 0.024f, V(0f, 0.006f, 0f));
            canvas.Box(FurnitureSlot.Accent, V(0f, mattressTop - 0.07f, front - coverLength * 0.26f), V(w - 0.006f, 0.255f, coverLength * 0.3f), 0.06f, V(0f, 0.012f, 0f));

            var pillows = twin ? 2 : 1;
            var pillowWidth = Mathf.Min(w / pillows - 0.12f, 0.7f);
            for (var i = 0; i < pillows; i++)
            {
                var x = ((i + 0.5f) / pillows - 0.5f) * (w - 0.08f);
                canvas.Box(FurnitureSlot.Linen, V(x, mattressTop + 0.15f, back + board + 0.15f), V(pillowWidth, 0.1f, 0.4f), 0.048f,
                    V(0f, 0.045f, 0f), Quaternion.Euler(48f, 0f, 0f));
                canvas.Box(FurnitureSlot.Accent, V(x, mattressTop + 0.13f, back + board + 0.31f), V(pillowWidth * 0.62f, 0.07f, 0.3f), 0.034f,
                    V(0f, 0.04f, 0f), Quaternion.Euler(55f, 0f, 0f));
            }
        }

        /// <summary>A bedside cabinet with a lamp on it.</summary>
        public static void Nightstand(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, d) = (size.x, size.z);
            var top = size.y - LampHeight;
            Cabinet(canvas, FurnitureSlot.Wood, FurnitureSlot.Wood, w, d, 0.12f, top, 1, 2, doors: false);
            TableLamp(canvas, size);
        }

        /// <summary>The lamp on its own, for a bedside table that is already modelled.</summary>
        public static void TableLamp(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, d) = (size.x, size.z);
            var top = size.y - LampHeight;
            var foot = V(0f, top, 0f);
            var radius = Mathf.Min(w, d) * 0.33f;
            canvas.Lathe(FurnitureSlot.Ceramic, foot, new Vector2[]
            {
                new(0f, 0f), new(0.045f, 0f), new(0.065f, 0.03f), new(0.07f, 0.07f), new(0.05f, 0.12f), new(0.018f, 0.15f), new(0.012f, 0.19f),
            });
            var shade = new Vector2[] { new(radius, 0.17f), new(radius * 0.72f, LampHeight), new(radius * 0.7f, LampHeight), new(radius * 0.98f, 0.17f) };
            canvas.Lathe(FurnitureSlot.Shade, foot, shade);
        }

        public static void Wardrobe(FurnitureCanvas canvas, Vector3 size)
        {
            var doors = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.5f));
            var carcass = size.z - FrontDepth;
            var z = -FrontDepth / 2f;
            canvas.Box(FurnitureSlot.Black, V(0f, 0.035f, z - 0.02f), V(size.x - 0.04f, 0.07f, carcass - 0.04f));
            canvas.Box(FurnitureSlot.Wood, V(0f, (size.y + 0.07f) / 2f, z), V(size.x, size.y - 0.07f, carcass), 0.004f);
            Fronts(canvas, FurnitureSlot.Painted, size.x - 0.04f, 0.09f, size.y - 0.02f, z + carcass / 2f, doors, 1, doors: true);
        }

        public static void Dresser(FurnitureCanvas canvas, Vector3 size) =>
            Cabinet(canvas, FurnitureSlot.Wood, FurnitureSlot.Wood, size.x, size.z, 0.14f, size.y, size.x > 0.9f ? 2 : 1, 3, doors: false);

        /// <summary>A cabinet raised on four slim legs.</summary>
        public static void Cabinet(FurnitureCanvas canvas, FurnitureSlot body, FurnitureSlot front, float width, float depth, float bottom, float top,
            int columns, int rows, bool doors)
        {
            var carcass = depth - FrontDepth;
            var z = -FrontDepth / 2f;
            Legs(canvas, FurnitureSlot.Black, width, carcass, bottom + 0.01f, 0.014f, 0.03f);
            canvas.Box(body, V(0f, (bottom + top) / 2f, z), V(width, top - bottom, carcass), 0.006f);
            Fronts(canvas, front, width - 0.03f, bottom + 0.015f, top - 0.025f, z + carcass / 2f, columns, rows, doors);
        }
    }
}
