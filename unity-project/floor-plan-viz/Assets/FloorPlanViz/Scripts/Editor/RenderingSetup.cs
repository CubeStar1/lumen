using FloorPlanViz.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Editor
{
    /// <summary>
    /// Render quality for close-up models: full resolution, MSAA, crisp soft shadows that also fall on the transparent shadow catcher, and
    /// contact shadows. Models are seen at two very different sizes, so there is a renderer for each, with its own contact shadow radius.
    /// </summary>
    public static class RenderingSetup
    {
        /// <summary>Index of the renderer for walking through a model at full size; the default one is for models on a table.</summary>
        public const int LifeSizeRenderer = 1;

        const float LifeSizeContact = 0.2f;
        const float TabletopContact = 0.014f;

        [MenuItem("Floor Plan Viz/Configure Rendering")]
        public static void Configure()
        {
            ConfigurePipeline("Mobile");
            ConfigurePipeline("PC");
            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = true;
            PlayerSettings.statusBarHidden = false;
            AssetDatabase.SaveAssets();
        }

        static void ConfigurePipeline(string name)
        {
            const string folder = "Assets/Settings";
            var lifeSizePath = $"{folder}/{name}_LifeSize_Renderer.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(lifeSizePath) == null)
                AssetDatabase.CopyAsset($"{folder}/{name}_Renderer.asset", lifeSizePath);
            var tabletop = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"{folder}/{name}_Renderer.asset");
            var lifeSize = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(lifeSizePath);
            ConfigureRenderer(tabletop, TabletopContact);
            RendererFeatures.GetOrAdd<ViewCopy>(tabletop);
            ConfigureRenderer(lifeSize, LifeSizeContact);
            ConfigureAsset(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{folder}/{name}_RPAsset.asset"), tabletop, lifeSize);
        }

        static void ConfigureRenderer(UniversalRendererData renderer, float contactRadius)
        {
            renderer.shadowTransparentReceive = true;
            var occlusion = new SerializedObject(RendererFeatures.GetOrAdd<ScreenSpaceAmbientOcclusion>(renderer));
            void Set(string field, System.Action<SerializedProperty> assign) => assign(occlusion.FindProperty($"m_Settings.{field}"));
            Set("AOMethod", p => p.enumValueIndex = 1);
            Set("Downsample", p => p.boolValue = false);
            Set("AfterOpaque", p => p.boolValue = false);
            Set("Source", p => p.enumValueIndex = 1);
            Set("Intensity", p => p.floatValue = 0.55f);
            Set("DirectLightingStrength", p => p.floatValue = 0.2f);
            Set("Radius", p => p.floatValue = contactRadius);
            Set("Samples", p => p.enumValueIndex = 1);
            Set("BlurQuality", p => p.enumValueIndex = 1);
            occlusion.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        static void ConfigureAsset(UniversalRenderPipelineAsset asset, UniversalRendererData tabletop, UniversalRendererData lifeSize)
        {
            var serialized = new SerializedObject(asset);
            var renderers = serialized.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = tabletop;
            renderers.GetArrayElementAtIndex(LifeSizeRenderer).objectReferenceValue = lifeSize;
            serialized.FindProperty("m_SupportsHDR").boolValue = true;
            serialized.FindProperty("m_MSAA").intValue = 4;
            serialized.FindProperty("m_RenderScale").floatValue = 1f;
            serialized.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            serialized.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            serialized.FindProperty("m_ShadowDistance").floatValue = 20f;
            serialized.FindProperty("m_ShadowCascadeCount").intValue = 2;
            serialized.FindProperty("m_Cascade2Split").floatValue = 0.25f;
            serialized.FindProperty("m_SoftShadowsSupported").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
