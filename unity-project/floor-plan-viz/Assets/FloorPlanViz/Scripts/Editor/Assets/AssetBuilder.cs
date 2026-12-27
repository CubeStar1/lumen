using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static FloorPlanViz.Editor.Procedural;

namespace FloorPlanViz.Editor
{
    /// <summary>The generated sprites and fonts the UI is built from.</summary>
    sealed class UiAssets
    {
        public const float RoundedBorder = 48f;

        public Sprite Rounded;
        public Sprite Shadow;
        public Sprite Spinner;
        public Material Glass;
        public TMP_FontAsset Font;
        public TMP_FontAsset IconFont;
        public TMP_FontAsset BrandFont;
    }

    /// <summary>Creates or updates the project's generated assets. Safe to run repeatedly.</summary>
    public static class AssetBuilder
    {
        /// <summary>Tintable scans average 80% grey; this brings paint back to full white.</summary>
        const float PaintBoost = 1.16f;

        [MenuItem("Floor Plan Viz/Build Assets")]
        public static void BuildAll()
        {
            Palette();
            ScannedLibraryBuilder.Build();
            Sky();
            LabelPrefab();
            PlanePrefab();
            ReticlePrefab();
            ApiSettings();
            AssetDatabase.SaveAssets();
        }

        internal static UiAssets Ui() => new()
        {
            Rounded = LoadOr("Rounded", () => TextureFactory.Sprite("Rounded", 128, (x, y, s) => Rounded(x, y, s, UiAssets.RoundedBorder), UiAssets.RoundedBorder)),
            Shadow = LoadOr("Shadow", () => TextureFactory.Sprite("Shadow", 128, (x, y, s) => Shadow(x, y, s, 40f, 16f, 36f), 60f)),
            Spinner = LoadOr("Spinner", () => TextureFactory.Sprite("Spinner", 128, (x, y, s) => SpinnerRing(x, y, s, 12f))),
            Glass = MaterialFactory.GlassPanel("GlassPanel"),
            Font = FontFactory.Text(),
            IconFont = FontFactory.Icons(),
            BrandFont = FontFactory.Brand(FontFactory.Text()),
        };

        public static MaterialPalette Palette()
        {
            var palette = LoadOrCreate<MaterialPalette>($"{ProjectPaths.Settings}/MaterialPalette.asset");
            void Assign(string field, SurfaceLook look) =>
                SerializedWiring.Set(palette, field, MaterialFactory.Surface(char.ToUpperInvariant(field[0]) + field[1..], look));

            Assign("exteriorWall", new SurfaceLook { Scan = "Stucco", Tint = Theme(0xF8F4EE) * PaintBoost, TileMetres = 2f });
            Assign("interiorWall", new SurfaceLook { Scan = "Plaster", Tint = Theme(0xFFFAF4) * PaintBoost, TileMetres = 2.4f, Relief = 0.35f });
            Assign("ceiling", new SurfaceLook { Tint = Theme(0xF4F2EE), Roughness = 0.95f });
            Assign("trim", new SurfaceLook { Tint = Theme(0xF1EFEB), Roughness = 0.38f });
            Assign("wallCap", new SurfaceLook { Tint = Theme(0x37383C), Roughness = 0.8f });
            Assign("frame", new SurfaceLook { Tint = Theme(0x2B2C2F), Roughness = 0.42f });
            Assign("doorHandle", new SurfaceLook { Tint = Theme(0x3A3835), Roughness = 0.32f, Metallic = 1f });
            Assign("threshold", new SurfaceLook { Scan = "Oak", Tint = Theme(0xD8C8B8), TileMetres = 1.8f });
            Assign("roof", new SurfaceLook { Scan = "Concrete", Tint = Theme(0xDAD5CD), TileMetres = 2f });
            Assign("baseBoard", new SurfaceLook { Tint = Theme(0xF2F0EC), Roughness = 0.45f });
            Assign("stair", new SurfaceLook { Scan = "Oak", Tint = Theme(0xF0E4D8), TileMetres = 1.8f, Roughness = 0.9f });
            Assign("railing", new SurfaceLook { Tint = Theme(0x2B2C2F), Roughness = 0.35f, Metallic = 0.8f });
            Assign("slab", new SurfaceLook { Tint = Theme(0xF4F2EE), Roughness = 0.95f });
            Assign("column", new SurfaceLook { Scan = "Plaster", Tint = Theme(0xF3EFE8), TileMetres = 2.4f, Relief = 0.4f });
            Assign("curtain", new SurfaceLook { Scan = "Linen", Tint = Theme(0xF8F2E8) * PaintBoost, TileMetres = 0.5f, Sheen = 0.5f });
            Assign("lampGlow", new SurfaceLook { Tint = Color.white, Emission = new Color(1f, 0.88f, 0.7f) * 4.5f });
            Assign("defaultFloor", new SurfaceLook { Scan = "Concrete", Tint = Theme(0xDEDCD7), TileMetres = 2f, Roughness = 0.8f });
            var tiles = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProjectPaths.Textures}/RoofTiles.png")
                ?? TextureFactory.Surface("RoofTiles", 512, Procedural.RoofTiles);
            SerializedWiring.Set(palette, "roofTile", MaterialFactory.Textured("RoofTile", tiles, roughness: 0.85f, tileMetres: 1.4f));
            SerializedWiring.Set(palette, "glass", MaterialFactory.Glass("Glass", new Color(0.7f, 0.82f, 0.84f, 0.05f)));
            SerializedWiring.Set(palette, "shadowCatcher", MaterialFactory.ShadowCatcher("ShadowCatcher", 0.38f));

            Material Floor(RoomType type, string scan, float tile, float roughness = 1f, uint tint = 0xFFFFFF) =>
                MaterialFactory.Surface($"Floor_{type}", new SurfaceLook { Scan = scan, Tint = Theme(tint), TileMetres = tile, Roughness = roughness });
            var floors = new (RoomType type, Material material)[]
            {
                (RoomType.Living, Floor(RoomType.Living, "FloorOak", 1.7f, 0.85f)),
                (RoomType.Dining, Floor(RoomType.Dining, "FloorOak", 1.7f, 0.85f)),
                (RoomType.Bedroom, Floor(RoomType.Bedroom, "FloorAsh", 1.7f)),
                (RoomType.Hallway, Floor(RoomType.Hallway, "TileStone", 3.6f, 0.9f)),
                (RoomType.Kitchen, Floor(RoomType.Kitchen, "TileKitchen", 3.6f, 0.9f)),
                (RoomType.Bathroom, Floor(RoomType.Bathroom, "TileBath", 2.4f, tint: 0xDCE4E4)),
                (RoomType.Balcony, Floor(RoomType.Balcony, "Deck", 1f, tint: 0xE6D8C8)),
                (RoomType.Utility, Floor(RoomType.Utility, "Concrete", 2f, tint: 0xC8C8C4)),
            };

            var serialized = new SerializedObject(palette);
            var entries = serialized.FindProperty("floors");
            entries.arraySize = floors.Length;
            for (var i = 0; i < floors.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("type").enumValueIndex = (int)floors[i].type;
                entry.FindPropertyRelative("material").objectReferenceValue = floors[i].material;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            FurnitureAssets.AddTo(palette);
            return palette;
        }

        /// <summary>The garden seen from the windows, also reflected in every shiny surface.</summary>
        public static Material Sky() =>
            MaterialFactory.Sky("Sky", AssetDatabase.LoadAssetAtPath<Cubemap>($"{ProjectPaths.ScannedSky}/Garden.hdr"), 1f);

        public static RoomLabel LabelPrefab()
        {
            var path = $"{ProjectPaths.Prefabs}/RoomLabel.prefab";
            if (AssetDatabase.LoadAssetAtPath<RoomLabel>(path) == null)
                SaveAsPrefab(new GameObject("RoomLabel", typeof(TextMeshPro), typeof(RoomLabel)), path);

            var font = FontFactory.Text();
            var pill = LoadOr("LabelPill", () => TextureFactory.Sprite("LabelPill", 128, (x, y, s) => Rounded(x, y, s, UiAssets.RoundedBorder), UiAssets.RoundedBorder, 320f));
            using (var prefab = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var root = prefab.prefabContentsRoot;
                var text = root.GetComponent<TextMeshPro>();
                text.font = font;
                text.fontSharedMaterial = font.material;
                text.text = "Room";
                text.fontSize = 2.4f;
                text.fontWeight = FontWeight.SemiBold;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.color = UI.Theme.Label;
                text.rectTransform.sizeDelta = new Vector2(4f, 1f);
                text.sortingOrder = 1;
                var textRenderer = root.GetComponent<MeshRenderer>();
                textRenderer.shadowCastingMode = ShadowCastingMode.Off;
                textRenderer.receiveShadows = false;

                var background = root.GetComponentInChildren<SpriteRenderer>() ?? AddLabelBackground(root.transform);
                background.sprite = pill;
                background.drawMode = SpriteDrawMode.Sliced;
                background.color = new Color(1f, 1f, 1f, 0.92f);
                background.sortingOrder = 0;
                background.shadowCastingMode = ShadowCastingMode.Off;
                SerializedWiring.Set(root.GetComponent<RoomLabel>(), "background", background);
            }
            return AssetDatabase.LoadAssetAtPath<RoomLabel>(path);
        }

        static SpriteRenderer AddLabelBackground(Transform label)
        {
            var background = new GameObject("Background", typeof(SpriteRenderer));
            background.transform.SetParent(label, false);
            return background.GetComponent<SpriteRenderer>();
        }

        public static GameObject PlanePrefab()
        {
            var path = $"{ProjectPaths.Prefabs}/ARPlane.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                EditorApplication.ExecuteMenuItem("GameObject/XR/AR Default Plane");
                SaveAsPrefab(Selection.activeGameObject, path);
            }

            var dots = TextureFactory.Mask("PlaneDots", 64, (x, y, s) => Dot(x, y, s, 3.2f), repeat: true);
            using (var prefab = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var root = prefab.prefabContentsRoot;
                var surface = root.GetComponent<MeshRenderer>();
                surface.sharedMaterial = MaterialFactory.Unlit("PlaneDots", new Color(1f, 1f, 1f, 0.75f), dots, 12f);
                surface.shadowCastingMode = ShadowCastingMode.Off;
                var outline = root.GetComponent<LineRenderer>();
                outline.sharedMaterial = MaterialFactory.Unlit("PlaneOutline", new Color(1f, 1f, 1f, 0.6f), null);
                outline.startWidth = outline.endWidth = 0.004f;
                outline.startColor = outline.endColor = Color.white;
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        public static GameObject ReticlePrefab()
        {
            var path = $"{ProjectPaths.Prefabs}/Reticle.prefab";
            var texture = TextureFactory.Mask("Reticle", 256, Reticle);
            var root = new GameObject("Reticle");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Ring";
            quad.transform.SetParent(root.transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = Vector3.one * 0.16f;
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Unlit("Reticle", Color.white, texture);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return SaveAsPrefab(root, path);
        }

        public static ApiSettings ApiSettings() =>
            LoadOrCreate<ApiSettings>($"{ProjectPaths.Settings}/ApiSettings.asset");

        static Color Theme(uint rgb) => UI.Theme.Hex(rgb);

        static Sprite LoadOr(string name, System.Func<Sprite> create) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ProjectPaths.Sprites}/{name}.png") ?? create();

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static GameObject SaveAsPrefab(GameObject instance, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }
    }
}
