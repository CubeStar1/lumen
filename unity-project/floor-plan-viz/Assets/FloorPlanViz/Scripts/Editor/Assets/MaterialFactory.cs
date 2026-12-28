using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.Editor
{
    /// <summary>The look of a surface material. Textures come from the scanned set named <see cref="Scan"/>.</summary>
    sealed class SurfaceLook
    {
        public string Scan;
        public Color Tint = Color.white;
        public float TileMetres = 1f;
        public float Roughness = 1f;
        public float Metallic;
        public float Relief = 1f;
        public float Sheen;
        public Color Emission = Color.black;
        public bool TwoSided;
    }

    /// <summary>Creates or updates materials in the project's Materials folder.</summary>
    static class MaterialFactory
    {
        const string SurfaceShader = "FloorPlanViz/Surface";

        const string UnlitShader = "Universal Render Pipeline/Unlit";

        public static Material Surface(string name, SurfaceLook look)
        {
            var path = $"{ProjectPaths.ScannedMaterials}/{look.Scan}";
            var material = Surface(name, look.Scan == null ? null : path, "jpg");
            material.SetColor("_BaseColor", look.Tint);
            material.SetTextureScale("_BaseMap", Vector2.one / look.TileMetres);
            material.SetFloat("_BumpScale", look.Relief);
            material.SetFloat("_Roughness", look.Roughness);
            material.SetFloat("_Metallic", look.Metallic);
            material.SetFloat("_Sheen", look.Sheen);
            material.SetColor("_EmissionColor", look.Emission);
            material.SetFloat("_Cull", (float)(look.TwoSided ? CullMode.Off : CullMode.Back));
            return Save(material);
        }

        /// <summary>A material for a scanned model, from the texture set at <paramref name="path"/>. Colour maps with transparency are cut out and drawn from both sides.</summary>
        public static Material Scanned(string name, string path, Color glow)
        {
            var isCutout = System.IO.File.Exists($"{path}_Color.png");
            var material = Surface(name, path, isCutout ? "png" : "jpg");
            material.SetFloat("_Metallic", 1f);
            material.SetColor("_EmissionColor", glow);
            material.SetFloat("_Cull", (float)(isCutout ? CullMode.Off : CullMode.Back));
            SetKeyword(material, "_ALPHATEST_ON", isCutout);
            material.renderQueue = (int)(isCutout ? RenderQueue.AlphaTest : RenderQueue.Geometry);
            return Save(material);
        }

        public static Material Textured(string name, Texture2D colour, float roughness, float tileMetres = 1f)
        {
            var material = Surface(name, null, "png");
            material.SetTexture("_BaseMap", colour);
            material.SetTextureScale("_BaseMap", Vector2.one / tileMetres);
            material.SetFloat("_Roughness", roughness);
            return Save(material);
        }

        static Material Surface(string name, string path, string colourType)
        {
            var material = Load(name, SurfaceShader);
            Texture2D Map(string file) => path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{path}_{file}");
            var (normal, mask) = (Map("Normal.jpg"), Map("Mask.jpg"));
            material.SetTexture("_BaseMap", Map($"Color.{colourType}"));
            material.SetTexture("_BumpMap", normal);
            material.SetTexture("_MaskMap", mask);
            SetKeyword(material, "_NORMALMAP", normal != null);
            SetKeyword(material, "_MASKMAP", mask != null);
            material.renderQueue = -1;
            return material;
        }

        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
                material.EnableKeyword(keyword);
            else
                material.DisableKeyword(keyword);
        }

        public static Material Sky(string name, Cubemap sky, float exposure)
        {
            var material = Load(name, "Skybox/Cubemap");
            material.SetTexture("_Tex", sky);
            material.SetFloat("_Exposure", exposure);
            material.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            return Save(material);
        }

        public static Material Lawn(string name, string scan, float tileMetres)
        {
            var material = Load(name, "FloorPlanViz/Lawn");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ProjectPaths.ScannedMaterials}/{scan}_Color.jpg"));
            material.SetTextureScale("_BaseMap", Vector2.one / tileMetres);
            material.SetColor("_BaseColor", new Color(0.62f, 0.72f, 0.7f));
            return Save(material);
        }

        public static Material Glass(string name, Color tint)
        {
            var material = Load(name, "FloorPlanViz/Glass");
            material.SetColor("_Tint", tint);
            material.renderQueue = -1;
            return Save(material);
        }

        /// <summary>A material for one of the generation scene's own shaders, which carry their settings as defaults.</summary>
        public static Material Stage(string shader) => Save(Load($"Stage_{shader}", $"FloorPlanViz/Stage/{shader}"));

        /// <summary>Draws a mesh in the colours of its vertices, without light.</summary>
        public static Material Flat(string name) => Save(Load(name, "Sprites/Default"));

        public static Material Unlit(string name, Color colour, Texture2D texture, float tiling = 1f)
        {
            var material = Load(name, UnlitShader);
            material.SetColor("_BaseColor", colour);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one * tiling);
            MakeTransparent(material);
            return Save(material);
        }

        public static Material ShadowCatcher(string name, float strength)
        {
            var material = Load(name, "FloorPlanViz/Shadow Catcher");
            material.SetFloat("_ShadowStrength", strength);
            return Save(material);
        }

        /// <summary>The glass that controls are made of. How each looks is up to the control.</summary>
        public static Material Portal(string name) => Save(Load(name, "FloorPlanViz/UI/Portal"));

        /// <summary>Lays a photo out to fill a page.</summary>
        public static Material PhotoPrint(string name) => Save(Load(name, "FloorPlanViz/UI/PhotoPrint"));

        public static Material GlassPanel(string name) => Save(Load(name, "FloorPlanViz/UI/GlassPanel"));

        public static Material Terraform(string name) => Save(Load(name, "FloorPlanViz/Ar/Terraform"));

        /// <summary>A surface of the virtual room in the look of one of the model's own. Those take their light from the plan on show, and a room has none.</summary>
        public static Material Room(string name, Material like, Color tint, float smoothness)
        {
            var material = Load(name, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", like.GetTexture("_BaseMap"));
            material.SetTextureScale("_BaseMap", like.GetTextureScale("_BaseMap"));
            material.SetTexture("_BumpMap", like.GetTexture("_BumpMap"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Cull", like.GetFloat("_Cull"));
            SetKeyword(material, "_NORMALMAP", like.GetTexture("_BumpMap") != null);
            var isCutout = like.IsKeywordEnabled("_ALPHATEST_ON");
            SetKeyword(material, "_ALPHATEST_ON", isCutout);
            material.SetFloat("_AlphaClip", isCutout ? 1f : 0f);
            material.renderQueue = like.renderQueue;
            return Save(material);
        }

        static Material Load(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName) ?? throw new System.InvalidOperationException($"Shader '{shaderName}' not found.");
            var path = $"{ProjectPaths.Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            ResetTo(shader, material);
            return material;
        }

        /// <summary>Starts a material afresh, or it would keep hold of textures from whatever it used before.</summary>
        static void ResetTo(Shader shader, Material material)
        {
            var blank = new Material(shader) { name = material.name };
            EditorUtility.CopySerialized(blank, material);
            Object.DestroyImmediate(blank);
        }

        static void MakeTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
        }

        static Material Save(Material material)
        {
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
