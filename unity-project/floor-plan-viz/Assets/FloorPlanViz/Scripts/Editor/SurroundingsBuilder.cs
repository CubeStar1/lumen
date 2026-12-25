using FloorPlanViz.Lighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Editor
{
    /// <summary>The lights, sky, lawn and colour grading shared by every scene.</summary>
    static class SurroundingsBuilder
    {
        /// <summary>Where the sun stands in the garden panorama, measured from the image.</summary>
        const float SkySunHeading = 36f;

        const float LawnSize = 60f;
        const float GrassTile = 2.2f;

        public static Surroundings Build()
        {
            var root = new GameObject("Surroundings");
            var sun = AddSun(root.transform);
            var sky = AssetBuilder.Sky();

            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = sky.GetTexture("_Tex");
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.82f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.66f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.45f, 0.42f, 0.38f);
            RenderSettings.ambientIntensity = 1f;

            var surroundings = root.AddComponent<Surroundings>();
            SerializedWiring.Set(surroundings, "sun", sun);
            SerializedWiring.Set(surroundings, "sky", sky);
            SerializedWiring.Set(surroundings, "lawn", AddLawn(root.transform));
            SerializedWiring.Set(surroundings, "grading", AddGrading(root.transform));
            SerializedWiring.Set(surroundings, "skySunHeading", SkySunHeading);
            return surroundings;
        }

        static Light AddSun(Transform parent)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.2f;
            sun.intensity = 1.05f;
            sun.useColorTemperature = true;
            sun.colorTemperature = 5400f;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.sun = sun;
            return sun;
        }

        static Transform AddLawn(Transform parent)
        {
            var lawn = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lawn.name = "Lawn";
            Object.DestroyImmediate(lawn.GetComponent<Collider>());
            lawn.transform.SetParent(parent, false);

            var path = $"{ProjectPaths.Settings}/Lawn.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Lawn" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const float half = LawnSize / 2f;
            mesh.SetVertices(new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            lawn.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = lawn.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Lawn("Lawn", "Grass", GrassTile);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            lawn.SetActive(false);
            return lawn.transform;
        }

        /// <summary>A photographic look for the garden and interiors. The camera feed in AR is never graded.</summary>
        static Volume AddGrading(Transform parent)
        {
            var volume = new GameObject("Grading").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.sharedProfile = Profile();
            volume.enabled = false;
            return volume;
        }

        static VolumeProfile Profile()
        {
            var profile = Grading.Profile("InteriorGrading");
            Grading.Override<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);

            var bloom = Grading.Override<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.62f);

            var colour = Grading.Override<ColorAdjustments>(profile);
            colour.postExposure.Override(0.7f);
            colour.contrast.Override(4f);
            colour.saturation.Override(4f);

            var balance = Grading.Override<WhiteBalance>(profile);
            balance.temperature.Override(-6f);
            balance.tint.Override(0f);

            var vignette = Grading.Override<Vignette>(profile);
            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.5f);
            return profile;
        }
    }
}
