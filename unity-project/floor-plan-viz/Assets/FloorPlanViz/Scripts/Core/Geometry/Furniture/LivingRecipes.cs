using UnityEngine;
using static FloorPlanViz.Geometry.Joinery;

namespace FloorPlanViz.Geometry
{
    static class LivingRecipes
    {
        const float Lift = 0.12f;
        const float SeatTop = 0.44f;

        public static void Sofa(FurnitureCanvas canvas, Vector3 size)
        {
            Seating(canvas, size, FurnitureSlot.Fabric, Mathf.Max(2, Mathf.RoundToInt((size.x - 0.36f) / 0.75f)), 0.17f);
            var x = size.x / 2f - 0.17f - 0.2f;
            Cushion(canvas, FurnitureSlot.Accent, V(-x, 0.6f, -size.z / 2f + 0.41f), 0.42f, 12f);
            Cushion(canvas, FurnitureSlot.Linen, V(x, 0.6f, -size.z / 2f + 0.41f), 0.42f, -10f);
        }

        public static void Armchair(FurnitureCanvas canvas, Vector3 size) =>
            Seating(canvas, size, FurnitureSlot.Accent, 1, 0.13f);

        /// <summary>An upholstered seat: a plinth on legs, two arms, a back, and loose seat and back cushions.</summary>
        static void Seating(FurnitureCanvas canvas, Vector3 size, FurnitureSlot slot, int seats, float arm)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float back = 0.17f;
            const float baseTop = 0.28f;
            var inner = w - arm * 2f;

            Legs(canvas, FurnitureSlot.DarkWood, w, d, Lift + 0.01f, 0.022f, 0.07f);
            canvas.Box(slot, V(0f, (Lift + baseTop) / 2f, 0f), V(w - 0.02f, baseTop - Lift, d - 0.02f), 0.025f);
            canvas.Box(slot, V(0f, (Lift + h - 0.06f) / 2f, (back - d) / 2f), V(w - 0.02f, h - 0.06f - Lift, back), 0.05f);
            foreach (var side in new[] { -1f, 1f })
                canvas.Box(slot, V(side * (w - arm) / 2f, (Lift + 0.6f) / 2f, 0f), V(arm, 0.6f - Lift, d), 0.05f, V(0f, 0.006f, 0f));

            var seat = inner / seats;
            var seatDepth = d - back - 0.01f;
            for (var i = 0; i < seats; i++)
            {
                var x = (i + 0.5f) * seat - inner / 2f;
                canvas.Box(slot, V(x, (baseTop + SeatTop) / 2f, (d - seatDepth) / 2f - 0.005f), V(seat - 0.008f, SeatTop - baseTop, seatDepth - 0.01f),
                    0.045f, V(0f, 0.022f, 0f));
                canvas.Box(slot, V(x, (SeatTop + h) / 2f - 0.005f, back - d / 2f + 0.07f), V(seat - 0.012f, h - SeatTop - 0.03f, 0.15f),
                    0.06f, V(0f, 0f, 0.03f), Quaternion.Euler(-9f, 0f, 0f));
            }
        }

        static void Cushion(FurnitureCanvas canvas, FurnitureSlot slot, Vector3 centre, float side, float turn) =>
            canvas.Box(slot, centre, V(side, side * 0.85f, 0.07f), 0.034f, V(0f, 0f, 0.045f), Quaternion.Euler(-20f, turn, 0f));

        public static void CoffeeTable(FurnitureCanvas canvas, Vector3 size)
        {
            Legs(canvas, FurnitureSlot.Black, size.x, size.z, size.y - 0.03f, 0.014f, 0.05f);
            canvas.Box(FurnitureSlot.Wood, V(0f, size.y - 0.0175f, 0f), V(size.x, 0.035f, size.z), 0.014f);
            canvas.Box(FurnitureSlot.Wood, V(0f, 0.13f, 0f), V(size.x - 0.12f, 0.02f, size.z - 0.12f), 0.006f);
            canvas.Box(FurnitureSlot.Linen, V(-size.x * 0.2f, 0.155f, 0f), V(0.3f, 0.03f, 0.22f), 0.004f);
            canvas.Box(FurnitureSlot.Accent, V(-size.x * 0.2f, 0.182f, 0.01f), V(0.26f, 0.025f, 0.19f), 0.004f, tilt: Quaternion.Euler(0f, 12f, 0f));
        }

        /// <summary>A low media unit with a flat television standing on it.</summary>
        public static void TvUnit(FurnitureCanvas canvas, Vector3 size)
        {
            const float unitTop = 0.45f;
            BedroomRecipes.Cabinet(canvas, FurnitureSlot.Wood, FurnitureSlot.Painted, size.x, size.z, 0.12f, unitTop,
                Mathf.Max(2, Mathf.RoundToInt(size.x / 0.55f)), 1, doors: false);
            Television(canvas, size, unitTop);
        }

        public static void Television(FurnitureCanvas canvas, Vector3 size, float unitTop)
        {
            var screenHeight = Mathf.Min(size.y - unitTop - 0.06f, size.x * 0.9f * 9f / 16f);
            var screenWidth = screenHeight * 16f / 9f;
            var centre = V(0f, unitTop + 0.05f + screenHeight / 2f, -size.z * 0.12f);
            canvas.Box(FurnitureSlot.Black, centre, V(screenWidth, screenHeight, 0.035f), 0.008f);
            canvas.Box(FurnitureSlot.Screen, centre + V(0f, 0.004f, 0.0175f), V(screenWidth - 0.02f, screenHeight - 0.028f, 0.004f));
            foreach (var side in new[] { -0.32f, 0.32f })
                canvas.Box(FurnitureSlot.Black, V(side * screenWidth, unitTop + 0.03f, centre.z), V(0.03f, 0.06f, size.z * 0.55f), 0.006f);
        }

        /// <summary>An open bookcase with books on its shelves. The books vary but are the same every time it is built.</summary>
        public static void Bookshelf(FurnitureCanvas canvas, Vector3 size)
        {
            const float board = 0.025f;
            var (w, h, d) = (size.x, size.y, size.z);
            canvas.Box(FurnitureSlot.Wood, V(0f, h / 2f, -d / 2f + 0.006f), V(w - 0.01f, h - 0.01f, 0.012f));
            foreach (var side in new[] { -1f, 1f })
                canvas.Box(FurnitureSlot.Wood, V(side * (w - board) / 2f, h / 2f, 0f), V(board, h, d), 0.004f);

            var shelves = Mathf.Max(2, Mathf.RoundToInt(h / 0.37f));
            var bays = Mathf.Max(1, Mathf.RoundToInt(w / 0.8f));
            var pitch = (h - board - 0.05f) / shelves;
            var bay = (w - board) / bays;
            for (var i = 0; i <= shelves; i++)
                canvas.Box(FurnitureSlot.Wood, V(0f, 0.05f + board / 2f + i * pitch, 0.003f), V(w - board * 2f, board, d - 0.01f), 0.003f);
            for (var b = 1; b < bays; b++)
                canvas.Box(FurnitureSlot.Wood, V(b * bay - (w - board) / 2f, h / 2f, 0.003f), V(board, h - 0.06f, d - 0.012f));

            var random = new System.Random(7);
            for (var shelf = 0; shelf < shelves; shelf++)
            for (var b = 0; b < bays; b++)
            {
                var left = b * bay - (w - board) / 2f + board;
                Books(canvas, random, V(left, 0.05f + board + shelf * pitch, -d / 2f + 0.02f), bay - board * 2f, pitch - board, d - 0.06f);
            }
        }

        /// <summary>Books for a square-celled shelf whose bottom row holds boxes.</summary>
        public static void ShelfBooks(FurnitureCanvas canvas, Vector3 size, int columns, int rows)
        {
            const float board = 0.03f;
            var (cell, pitch) = (size.x / columns, size.y / rows);
            var random = new System.Random(7);
            for (var row = 1; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                if (random.NextDouble() < 0.25)
                    continue;
                var corner = V(column * cell - size.x / 2f + board, row * pitch + board / 2f, -size.z * 0.35f);
                Books(canvas, random, corner, cell - board * 2f, pitch - board * 1.5f, size.z * 0.75f);
            }
        }

        static void Books(FurnitureCanvas canvas, System.Random random, Vector3 corner, float width, float height, float depth)
        {
            var covers = new[] { FurnitureSlot.Accent, FurnitureSlot.Linen, FurnitureSlot.DarkWood, FurnitureSlot.Fabric, FurnitureSlot.Black };
            float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

            var end = width * Between(0.45f, 0.9f);
            for (var x = 0.01f; x < end;)
            {
                var thick = Between(0.018f, 0.042f);
                var tall = height * Between(0.6f, 0.86f);
                var deep = depth * Between(0.7f, 0.95f);
                canvas.Box(covers[random.Next(covers.Length)], corner + V(x + thick / 2f, tall / 2f, deep / 2f), V(thick - 0.002f, tall, deep));
                x += thick;
            }
            if (width - end > 0.16f)
                canvas.Lathe(FurnitureSlot.Ceramic, corner + V(end + (width - end) / 2f + 0.02f, 0f, depth * 0.5f), new Vector2[]
                {
                    new(0f, 0f), new(0.03f, 0f), new(0.052f, 0.05f), new(0.045f, 0.1f), new(0.02f, 0.14f), new(0.026f, 0.17f),
                }, segments: 16);
        }

        public static void Rug(FurnitureCanvas canvas, Vector3 size)
        {
            canvas.Box(FurnitureSlot.Linen, V(0f, size.y * 0.4f, 0f), V(size.x, size.y * 0.8f, size.z), 0.004f);
            canvas.Box(FurnitureSlot.Rug, V(0f, size.y * 0.5f, 0f), V(size.x - 0.12f, size.y, size.z - 0.12f), 0.004f);
        }

        public static void DiningTable(FurnitureCanvas canvas, Vector3 size)
        {
            Legs(canvas, FurnitureSlot.Wood, size.x, size.z, size.y - 0.03f, 0.032f, 0.07f, splay: 0.03f);
            canvas.Box(FurnitureSlot.Wood, V(0f, size.y - 0.075f, 0f), V(size.x - 0.24f, 0.07f, size.z - 0.24f), 0.004f);
            canvas.Box(FurnitureSlot.Wood, V(0f, size.y - 0.02f, 0f), V(size.x, 0.04f, size.z), 0.016f);
        }

        public static void Chair(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float seat = 0.46f;
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (w / 2f - 0.03f);
                canvas.Rod(FurnitureSlot.Wood, V(x, 0f, d / 2f - 0.03f), V(x * 0.9f, seat - 0.04f, d / 2f - 0.05f), 0.013f, 0.018f);
                canvas.Rod(FurnitureSlot.Wood, V(x, 0f, -d / 2f + 0.02f), V(x * 0.9f, seat - 0.04f, -d / 2f + 0.07f), 0.013f, 0.018f);
                canvas.Rod(FurnitureSlot.Wood, V(x * 0.9f, seat - 0.05f, -d / 2f + 0.07f), V(x * 0.9f, h - 0.08f, -d / 2f + 0.035f), 0.017f, 0.013f);
            }
            canvas.Box(FurnitureSlot.Wood, V(0f, seat - 0.045f, 0.01f), V(w - 0.04f, 0.03f, d - 0.07f), 0.012f);
            canvas.Box(FurnitureSlot.Fabric, V(0f, seat - 0.015f, 0.015f), V(w - 0.03f, 0.05f, d - 0.07f), 0.022f, V(0f, 0.01f, 0f));
            canvas.Box(FurnitureSlot.Wood, V(0f, h - 0.11f, -d / 2f + 0.045f), V(w - 0.03f, 0.2f, 0.024f), 0.011f, tilt: Quaternion.Euler(-5f, 0f, 0f));
        }

        /// <summary>A writing desk with drawers on one side and a laptop open on top.</summary>
        public static void Desk(FurnitureCanvas canvas, Vector3 size)
        {
            const float top = 0.73f;
            const float lid = 0.18f;
            var (w, d) = (size.x, size.z);
            canvas.Box(FurnitureSlot.Wood, V(0f, top - 0.0175f, 0f), V(w, 0.035f, d), 0.01f);
            var drawers = Mathf.Min(0.4f, w * 0.32f);
            var x = (w - drawers) / 2f - 0.02f;
            var carcass = d - 0.04f - FrontDepth;
            canvas.Box(FurnitureSlot.Painted, V(x, (top - 0.035f + 0.08f) / 2f, -FrontDepth / 2f), V(drawers, top - 0.115f, carcass), 0.004f);
            for (var i = 0; i < 3; i++)
            {
                var pitch = (top - 0.125f) / 3f;
                var centre = V(x, 0.085f + (i + 0.5f) * pitch, (carcass - FrontDepth) / 2f + 0.009f);
                canvas.Box(FurnitureSlot.Painted, centre, V(drawers - 0.008f, pitch - 0.008f, 0.018f), 0.004f);
                canvas.Rod(FurnitureSlot.Black, centre + V(-0.06f, pitch * 0.2f, 0.02f), centre + V(0.06f, pitch * 0.2f, 0.02f), 0.005f);
            }
            foreach (var z in new[] { -1f, 1f })
            {
                canvas.Rod(FurnitureSlot.Black, V(-w / 2f + 0.04f, 0f, z * (d / 2f - 0.05f)), V(-w / 2f + 0.06f, top - 0.03f, z * (d / 2f - 0.06f)), 0.012f, 0.016f);
                canvas.Rod(FurnitureSlot.Black, V(x + z * (drawers / 2f - 0.03f), 0f, 0f), V(x + z * (drawers / 2f - 0.03f), 0.09f, 0f), 0.014f);
            }

            var laptop = V(-w * 0.1f, top, 0.02f);
            canvas.Box(FurnitureSlot.Metal, laptop + V(0f, 0.008f, 0f), V(0.32f, 0.014f, 0.22f), 0.005f);
            canvas.Box(FurnitureSlot.Black, laptop + V(0f, 0.0155f, -0.02f), V(0.28f, 0.002f, 0.11f));
            var tilt = Quaternion.Euler(-18f, 0f, 0f);
            var hinge = laptop + V(0f, 0.012f, -0.11f);
            canvas.Box(FurnitureSlot.Metal, hinge + tilt * V(0f, lid / 2f - 0.01f, 0f), V(0.32f, lid - 0.02f, 0.008f), 0.003f, tilt: tilt);
            canvas.Box(FurnitureSlot.Screen, hinge + tilt * V(0f, lid / 2f - 0.01f, 0.0045f), V(0.3f, lid - 0.04f, 0.002f), tilt: tilt);
        }

        public static void OfficeChair(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float seat = 0.5f;
            var reach = Mathf.Min(w, d) / 2f - 0.03f;
            for (var i = 0; i < 5; i++)
            {
                var foot = Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, reach);
                canvas.Rod(FurnitureSlot.Black, V(0f, 0.12f, 0f), foot + V(0f, 0.065f, 0f), 0.02f, 0.012f);
                canvas.Rod(FurnitureSlot.Black, foot + V(-0.018f, 0.028f, 0f), foot + V(0.018f, 0.028f, 0f), 0.028f);
            }
            canvas.Rod(FurnitureSlot.Metal, V(0f, 0.1f, 0f), V(0f, seat - 0.08f, 0f), 0.022f);
            canvas.Box(FurnitureSlot.Accent, V(0f, seat - 0.04f, 0.02f), V(w - 0.14f, 0.08f, d - 0.14f), 0.036f, V(0f, 0.014f, 0f));
            canvas.Box(FurnitureSlot.Black, V(0f, seat + 0.06f, -d / 2f + 0.07f), V(0.06f, 0.24f, 0.02f), 0.008f);
            canvas.Box(FurnitureSlot.Accent, V(0f, (seat + 0.1f + h) / 2f, -d / 2f + 0.08f), V(w - 0.18f, h - seat - 0.12f, 0.06f), 0.028f,
                V(0f, 0f, 0.015f), Quaternion.Euler(-6f, 0f, 0f));
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (w / 2f - 0.05f);
                canvas.Rod(FurnitureSlot.Black, V(x * 0.75f, seat - 0.05f, 0f), V(x, seat + 0.18f, 0f), 0.012f);
                canvas.Box(FurnitureSlot.Black, V(x, seat + 0.19f, 0.02f), V(0.05f, 0.025f, 0.24f), 0.012f);
            }
        }
    }
}
