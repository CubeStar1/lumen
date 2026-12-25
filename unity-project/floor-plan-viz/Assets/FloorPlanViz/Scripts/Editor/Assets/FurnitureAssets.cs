using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using UnityEditor;
using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>The furniture materials: one calm palette of oak and walnut, warm grey cloth, white linen and a muted green accent.</summary>
    static class FurnitureAssets
    {
        const float WoodTile = 1.8f;

        static readonly (FurnitureSlot slot, SurfaceLook look)[] Looks =
        {
            (FurnitureSlot.Fabric, new SurfaceLook { Scan = "Weave", Tint = Hex(0xC9C0B4), TileMetres = 0.55f, Sheen = 0.35f }),
            (FurnitureSlot.Accent, new SurfaceLook { Scan = "Weave", Tint = Hex(0x7F9187), TileMetres = 0.55f, Sheen = 0.4f }),
            (FurnitureSlot.Linen, new SurfaceLook { Scan = "Linen", Tint = Hex(0xFFFBF4) * 1.2f, TileMetres = 0.45f, Sheen = 0.25f, Relief = 0.7f }),
            (FurnitureSlot.Wood, new SurfaceLook { Scan = "Oak", TileMetres = WoodTile, Tint = Hex(0xFFF2E4) }),
            (FurnitureSlot.DarkWood, new SurfaceLook { Scan = "Walnut", TileMetres = WoodTile, Tint = Hex(0xC8B4A8) }),
            (FurnitureSlot.Painted, new SurfaceLook { Tint = Hex(0xEDEAE4), Roughness = 0.42f }),
            (FurnitureSlot.Stone, new SurfaceLook { Scan = "Marble", TileMetres = 1.4f, Tint = Hex(0xFFFAF2) }),
            (FurnitureSlot.Ceramic, new SurfaceLook { Tint = Hex(0xF7F7F5), Roughness = 0.1f }),
            (FurnitureSlot.Metal, new SurfaceLook { Tint = Hex(0xC9CACC), Roughness = 0.28f, Metallic = 1f }),
            (FurnitureSlot.Black, new SurfaceLook { Tint = Hex(0x232427), Roughness = 0.5f }),
            (FurnitureSlot.Screen, new SurfaceLook { Tint = Hex(0x08090B), Roughness = 0.12f }),
            (FurnitureSlot.Rug, new SurfaceLook { Scan = "Carpet", Tint = Hex(0xE2D8C8), TileMetres = 0.9f, Sheen = 0.5f, Relief = 1.4f }),
            (FurnitureSlot.CarPaint, new SurfaceLook { Tint = Hex(0x2F4B66), Roughness = 0.14f, Metallic = 0.35f }),
            (FurnitureSlot.Shade, new SurfaceLook { Scan = "Linen", Tint = Hex(0xFFF1DC), TileMetres = 0.3f, Emission = new Color(1f, 0.76f, 0.5f) * 0.9f, TwoSided = true }),
            (FurnitureSlot.Foliage, new SurfaceLook { Tint = Hex(0x55784B), Roughness = 0.6f, TwoSided = true }),
        };

        public static void AddTo(MaterialPalette palette)
        {
            var serialized = new SerializedObject(palette);
            var entries = serialized.FindProperty("furniture");
            entries.arraySize = Looks.Length;
            for (var i = 0; i < Looks.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("slot").enumValueIndex = (int)Looks[i].slot;
                entry.FindPropertyRelative("material").objectReferenceValue = MaterialFactory.Surface($"Furniture_{Looks[i].slot}", Looks[i].look);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Color Hex(uint rgb) => UI.Theme.Hex(rgb);
    }
}
