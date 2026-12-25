using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using UnityEditor;
using UnityEngine;
using static FloorPlanViz.Editor.Procedural;

namespace FloorPlanViz.Editor
{
    /// <summary>The furniture materials: one calm palette of oak, warm grey cloth, white linen and a muted green accent.</summary>
    static class FurnitureAssets
    {
        const int ClothSize = 512;
        const int ClothThreads = 40;
        const float ClothTile = 0.22f;
        const float RugTile = 1.2f;
        const float WoodTile = 0.9f;

        public static void AddTo(MaterialPalette palette)
        {
            var cloth = AssetBuilder.Surface("Cloth", ClothSize, (x, y, s) => Cloth(x, y, s, ClothThreads, 0.3f, 4));
            var weave = Normals("ClothNormal", ClothSize, (x, y, s) => Weave(x, y, s, ClothThreads), 1.2f);
            var oak = AssetBuilder.Surface("OakGrain", 1024, (x, y, s) => Grain(x, y, s, Hex(0xD8B488), Hex(0xA97C4F), 3));
            var walnut = AssetBuilder.Surface("WalnutGrain", 1024, (x, y, s) => Grain(x, y, s, Hex(0x7A5538), Hex(0x4A3020), 8));
            var stone = AssetBuilder.Surface("Worktop", 512, (x, y, s) => Speckled(x, y, s, Color.white, 0.12f, 0.3f, 6));
            var rug = AssetBuilder.Surface("Rug", 1024, (x, y, s) => RugPattern(x, y, s, Hex(0xE6DFD2), Hex(0x6F7F7C), 5));

            var materials = new (FurnitureSlot slot, Material material)[]
            {
                (FurnitureSlot.Fabric, Lit("Fabric", 0xBDB5A9, 0.05f, cloth, ClothTile, normal: weave)),
                (FurnitureSlot.Accent, Lit("Accent", 0x74887F, 0.05f, cloth, ClothTile, normal: weave)),
                (FurnitureSlot.Linen, Lit("Linen", 0xF6F3EE, 0.05f, cloth, ClothTile * 0.6f, normal: weave, normalStrength: 0.35f)),
                (FurnitureSlot.Wood, Lit("Wood", 0xFFFFFF, 0.35f, oak, WoodTile)),
                (FurnitureSlot.DarkWood, Lit("DarkWood", 0xFFFFFF, 0.35f, walnut, WoodTile)),
                (FurnitureSlot.Painted, Lit("Painted", 0xECE9E3, 0.4f)),
                (FurnitureSlot.Stone, Lit("Stone", 0x55575B, 0.6f, stone, 0.8f)),
                (FurnitureSlot.Ceramic, Lit("Ceramic", 0xFAFAF8, 0.85f)),
                (FurnitureSlot.Metal, Lit("Metal", 0xD6D8DA, 0.7f, metallic: 0.2f)),
                (FurnitureSlot.Black, Lit("Black", 0x26272A, 0.4f)),
                (FurnitureSlot.Screen, Lit("Screen", 0x0C0E12, 0.92f)),
                (FurnitureSlot.Rug, Lit("Rug", 0xFFFFFF, 0.03f, rug, RugTile)),
                (FurnitureSlot.CarPaint, Lit("CarPaint", 0x3E5C76, 0.88f, metallic: 0.25f)),
                (FurnitureSlot.Foliage, Lit("Foliage", 0x55784B, 0.35f)),
            };

            var serialized = new SerializedObject(palette);
            var entries = serialized.FindProperty("furniture");
            entries.arraySize = materials.Length;
            for (var i = 0; i < materials.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("slot").enumValueIndex = (int)materials[i].slot;
                entry.FindPropertyRelative("material").objectReferenceValue = materials[i].material;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material Lit(string name, uint colour, float smoothness, Texture2D texture = null, float tileMetres = 1f, float metallic = 0f,
            Texture2D normal = null, float normalStrength = 1f) =>
            MaterialFactory.Lit($"Furniture_{name}", Hex(colour), smoothness, texture, tileMetres, metallic, normal, normalStrength);

        static Texture2D Normals(string name, int size, System.Func<int, int, int, float> height, float depth) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProjectPaths.Textures}/{name}.png") ?? TextureFactory.Normals(name, size, height, depth);

        static Color Hex(uint rgb) => UI.Theme.Hex(rgb);
    }
}
