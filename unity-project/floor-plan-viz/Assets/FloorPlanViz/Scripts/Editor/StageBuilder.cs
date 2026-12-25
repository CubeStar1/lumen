using FloorPlanViz.Model;
using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the 3D scene shown outside AR: its camera, the drawing's relief, the blueprint grid and the dust of light.</summary>
    static class StageBuilder
    {
        const float GridSize = 6f;

        /// <summary>Well clear of the AR session's space, which the Editor fills with a simulated room.</summary>
        const float Depth = 100f;

        public static PlanStage Build(FloorPlanBuilder builder)
        {
            var host = new GameObject("PlanStage");
            host.transform.position = Vector3.down * Depth;
            var stage = host.AddComponent<PlanStage>();
            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(host.transform, false);

            SerializedWiring.Set(stage, "builder", builder);
            SerializedWiring.Set(stage, "scenery", scenery);
            SerializedWiring.Set(stage, "stageCamera", AddCamera(scenery.transform));
            SerializedWiring.Set(stage, "relief", AddRelief(scenery.transform));
            SerializedWiring.Set(stage, "grid", AddGrid(scenery.transform));
            SerializedWiring.Set(stage, "dust", AddDust(scenery.transform));
            SerializedWiring.Set(stage, "glow", AddGlow(scenery.transform));
            scenery.SetActive(false);
            return stage;
        }

        static StageCamera AddCamera(Transform parent)
        {
            var camera = new GameObject("StageCamera", typeof(Camera), typeof(StageCamera));
            camera.transform.SetParent(parent, false);
            var view = camera.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.fieldOfView = 36f;
            view.nearClipPlane = 0.05f;
            view.farClipPlane = 30f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera.GetComponent<StageCamera>();
        }

        static PlanRelief AddRelief(Transform parent)
        {
            var relief = new GameObject("Relief", typeof(PlanRelief));
            relief.transform.SetParent(parent, false);
            var renderer = relief.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Stage("Relief");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var component = relief.GetComponent<PlanRelief>();
            SerializedWiring.Set(component, "inkMaterial", MaterialFactory.Stage("InkMap"));
            relief.SetActive(false);
            return component;
        }

        static GameObject AddGrid(Transform parent)
        {
            var grid = GameObject.CreatePrimitive(PrimitiveType.Quad);
            grid.name = "Grid";
            Object.DestroyImmediate(grid.GetComponent<Collider>());
            grid.transform.SetParent(parent, false);
            grid.transform.localPosition = Vector3.down * 0.03f;
            grid.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            grid.transform.localScale = Vector3.one * GridSize;
            var renderer = grid.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Stage("Grid");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return grid;
        }

        static ParticleSystem AddDust(Transform parent)
        {
            var dust = new GameObject("Dust", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            dust.transform.SetParent(parent, false);
            var main = dust.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.011f);
            main.maxParticles = 420;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = dust.emission;
            emission.rateOverTime = 130f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;

            var velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            var noise = dust.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 1.4f;

            var colour = dust.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.4f, 0.7f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MaterialFactory.Stage("Mote");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return dust;
        }

        static Volume AddGlow(Transform parent)
        {
            var volume = new GameObject("Glow").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.enabled = false;

            var profile = Grading.Profile("StageGrading");
            Grading.Override<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Grading.Override<Bloom>(profile);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.7f);
            Grading.Override<ColorAdjustments>(profile).postExposure.Override(0.3f);
            Grading.Override<Vignette>(profile).intensity.Override(0.32f);
            volume.sharedProfile = profile;
            return volume;
        }
    }
}
