using UnityEngine;
using static FloorPlanViz.Geometry.Joinery;

namespace FloorPlanViz.Geometry
{
    static class OutdoorRecipes
    {
        /// <summary>A plain modern hatchback; its nose is towards the front.</summary>
        public static void Car(FurnitureCanvas canvas, Vector3 size)
        {
            var (w, h, d) = (size.x, size.y, size.z);
            const float wheel = 0.32f;
            var waist = h * 0.6f;
            var body = new Vector2(w - 0.04f, d - 0.03f);
            canvas.Loft(FurnitureSlot.Black, Vector3.zero, body, 0.35f, new Vector2[] { new(-0.12f, 0.16f), new(-0.05f, 0.2f), new(-0.03f, 0.3f) });
            canvas.Loft(FurnitureSlot.CarPaint, Vector3.zero, body, 0.4f, new Vector2[]
            {
                new(-0.03f, 0.27f), new(0f, 0.34f), new(0f, 0.55f), new(-0.03f, waist - 0.12f), new(-0.09f, waist - 0.03f), new(-0.2f, waist),
            });

            var cabin = new Vector2(w - 0.2f, d * 0.6f);
            var seat = V(0f, 0f, -d * 0.09f);
            canvas.Loft(FurnitureSlot.Screen, seat, cabin, 0.35f, new Vector2[]
            {
                new(0f, waist - 0.02f), new(-0.05f, waist + (h - waist) * 0.35f), new(-0.17f, h - 0.09f),
            });
            canvas.Loft(FurnitureSlot.CarPaint, seat, cabin, 0.35f, new Vector2[] { new(-0.165f, h - 0.1f), new(-0.18f, h - 0.06f), new(-0.24f, h - 0.02f), new(-0.4f, h) });

            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -0.31f, 0.31f })
            {
                var outer = V(x * w / 2f, wheel, z * d);
                canvas.Rod(FurnitureSlot.Black, outer - V(x * 0.24f, 0f, 0f), outer, wheel);
                canvas.Rod(FurnitureSlot.Metal, outer - V(x * 0.02f, 0f, 0f), outer + V(x * 0.001f, 0f, 0f), wheel * 0.62f);
                canvas.Rod(FurnitureSlot.Black, outer - V(x * 0.02f, 0f, 0f), outer + V(x * 0.002f, 0f, 0f), wheel * 0.16f);
            }
            foreach (var x in new[] { -1f, 1f })
            {
                canvas.Box(FurnitureSlot.Ceramic, V(x * w * 0.27f, 0.6f, d / 2f - 0.05f), V(0.32f, 0.07f, 0.06f), 0.02f, tilt: Quaternion.Euler(0f, x * 8f, 0f));
                canvas.Box(FurnitureSlot.Screen, V(x * w * 0.27f, 0.62f, 0.05f - d / 2f), V(0.32f, 0.07f, 0.06f), 0.02f, tilt: Quaternion.Euler(0f, -x * 8f, 0f));
            }
            canvas.Box(FurnitureSlot.Black, V(0f, 0.42f, d / 2f - 0.025f), V(w * 0.5f, 0.14f, 0.05f), 0.02f);
            canvas.Box(FurnitureSlot.Ceramic, V(0f, 0.45f, 0.028f - d / 2f), V(0.5f, 0.11f, 0.05f), 0.006f);
        }

        /// <summary>A leafy plant in a tapered pot. The leaves turn by the golden angle so they never line up.</summary>
        public static void Plant(FurnitureCanvas canvas, Vector3 size)
        {
            var spread = Mathf.Min(size.x, size.z);
            var pot = spread * 0.3f;
            var potHeight = Mathf.Min(size.y * 0.3f, pot * 2.1f);
            canvas.Lathe(FurnitureSlot.Ceramic, Vector3.zero, new Vector2[]
            {
                new(0f, 0f), new(pot * 0.7f, 0f), new(pot, potHeight), new(pot * 0.9f, potHeight), new(pot * 0.88f, potHeight - 0.03f),
            });
            canvas.Cylinder(FurnitureSlot.DarkWood, V(0f, potHeight - 0.05f, 0f), pot * 0.88f, 0.02f);

            const int leaves = 18;
            var stem = size.y - potHeight;
            for (var i = 0; i < leaves; i++)
            {
                var age = i / (leaves - 1f);
                var turn = Quaternion.Euler(0f, i * 137.5f, 0f);
                var lean = Mathf.Lerp(52f, 8f, age);
                var root = V(0f, potHeight + stem * 0.42f * age, 0f);
                var reach = spread * 0.46f / Mathf.Max(Mathf.Sin((lean + 25f) * Mathf.Deg2Rad), 0.5f);
                var length = Mathf.Min(reach, (size.y - root.y) * 0.96f);
                canvas.Rod(FurnitureSlot.Foliage, root - V(0f, 0.05f, 0f), root + turn * Quaternion.Euler(lean, 0f, 0f) * V(0f, length * 0.25f, 0f), 0.005f);
                canvas.Leaf(FurnitureSlot.Foliage, root, turn * Quaternion.Euler(lean, 0f, 0f), length, length * 0.36f, 0.7f);
            }
        }

        /// <summary>Something drawn on the plan that isn't a known piece: a plain low cabinet.</summary>
        public static void Unknown(FurnitureCanvas canvas, Vector3 size) =>
            canvas.Box(FurnitureSlot.Painted, V(0f, size.y / 2f, 0f), size, 0.015f);
    }
}
