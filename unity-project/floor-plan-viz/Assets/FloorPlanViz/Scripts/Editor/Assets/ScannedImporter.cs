using UnityEditor;
using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>Import settings for everything under Scanned, chosen by file name so newly fetched assets need no setup.</summary>
    sealed class ScannedImporter : AssetPostprocessor
    {
        const int SkyFace = 1024;

        bool IsScanned => assetPath.StartsWith(ProjectPaths.Scanned);

        void OnPreprocessTexture()
        {
            if (!IsScanned)
                return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(ProjectPaths.ScannedSky))
            {
                ConfigureSky(importer);
                return;
            }

            var isColour = assetPath.Contains("_Color.");
            importer.textureType = assetPath.Contains("_Normal.") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = isColour;
            importer.alphaSource = isColour && assetPath.EndsWith(".png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.mipMapsPreserveCoverage = importer.alphaSource == TextureImporterAlphaSource.FromInput;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.anisoLevel = assetPath.StartsWith(ProjectPaths.ScannedMaterials) ? 8 : 2;
            importer.maxTextureSize = 2048;
        }

        static void ConfigureSky(TextureImporter importer)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.TextureCube;
            settings.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
            settings.seamlessCubemap = true;
            settings.mipmapEnabled = true;
            settings.sRGBTexture = false;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = SkyFace;
        }

        void OnPreprocessModel()
        {
            if (!IsScanned)
                return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.isReadable = false;
            importer.generateMeshLods = true;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
        }
    }
}
