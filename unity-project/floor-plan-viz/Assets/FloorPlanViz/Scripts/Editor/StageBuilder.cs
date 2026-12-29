using System.Linq;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
using FloorPlanViz.Model;
using FloorPlanViz.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Editor
{
    /// <summary>Builds the 3D scene shown outside AR: its camera, the drawing's relief, the blueprint grid and the dust of light.</summary>
    static class StageBuilder
    {
        const float GridSize = 6f;

        static readonly Color SunColour = UI.Theme.Hex(0xFFAA1E);

        /// <summary>Well clear of the AR session's space, which the Editor fills with a simulated room.</summary>
        const float Depth = 100f;

        public static PlanStage Build(FloorPlanBuilder builder, Surroundings surroundings)
        {
            var host = new GameObject("PlanStage");
            host.transform.position = Vector3.down * Depth;
            var stage = host.AddComponent<PlanStage>();
            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(host.transform, false);

            SerializedWiring.Set(stage, "builder", builder);
            SerializedWiring.Set(stage, "scenery", scenery);
            var camera = AddCamera(scenery.transform);
            SerializedWiring.Set(stage, "stageCamera", camera);
            SerializedWiring.Set(stage, "compass", AddCompass(scenery.transform, camera.transform));
            SerializedWiring.Set(stage, "doorArrow", AddDoorArrow(scenery.transform));
            SerializedWiring.Set(stage, "sunPath", AddSunPath(scenery.transform, camera.transform));
            SerializedWiring.Set(stage, "surroundings", surroundings);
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
            camera.AddComponent<Skybox>().material = MaterialFactory.Stage("Sky");
            view.fieldOfView = 36f;
            view.nearClipPlane = 0.05f;
            view.farClipPlane = 30f;
            view.cullingMask = ~(1 << VirtualRoom.Layer);
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera.GetComponent<StageCamera>();
        }

        static CompassRing AddCompass(Transform parent, Transform viewer)
        {
            var ring = new GameObject("Compass", typeof(CompassRing));
            ring.transform.SetParent(parent, false);
            var renderer = ring.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Flat("Stage_Compass");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var letters = Enumerable.Range(0, Bearing.Sectors).Select(i => AddLetter(ring.transform, i, UI.Theme.WithAlpha(UI.Theme.Brand, 0.7f))).ToArray();
            var component = ring.GetComponent<CompassRing>();
            SerializedWiring.Set(component, "letters", letters);
            SerializedWiring.Set(component, "major", Color.white);
            SerializedWiring.Set(component, "minor", UI.Theme.Hex(0xF6F6F8));
            SerializedWiring.Set(component, "north", UI.Theme.Red);
            SerializedWiring.Set(component, "spoke", UI.Theme.Hex(0xD9DBE1));
            SerializedWiring.Set(component, "viewer", viewer);
            ring.SetActive(false);
            return component;
        }

        static DoorArrow AddDoorArrow(Transform parent)
        {
            var arrow = new GameObject("DoorArrow", typeof(DoorArrow));
            arrow.transform.SetParent(parent, false);
            var renderer = arrow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Flat("Stage_Compass");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Neither writes depth, and the ring would be drawn over it.
            renderer.sortingOrder = 1;
            SerializedWiring.Set(arrow.GetComponent<DoorArrow>(), "colour", UI.Theme.Accent);
            arrow.SetActive(false);
            return arrow.GetComponent<DoorArrow>();
        }

        static SunPath AddSunPath(Transform parent, Transform viewer)
        {
            var path = new GameObject("SunPath").AddComponent<SunPath>();
            path.transform.SetParent(parent, false);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disc.name = "Sun";
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(path.transform, false);
            var renderer = disc.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Stage("Sun");
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var horizon = AddLine(path.transform, "Horizon", 0.004f, UI.Theme.WithAlpha(UI.Theme.Brand, 0.22f));
            horizon.loop = true;
            SerializedWiring.Set(path, "horizon", horizon);
            SerializedWiring.Set(path, "ahead", AddLine(path.transform, "Ahead", 0.006f, UI.Theme.WithAlpha(SunColour, 0.38f)));
            SerializedWiring.Set(path, "passed", AddLine(path.transform, "Passed", 0.011f, SunColour));
            SerializedWiring.Set(path, "disc", disc.transform);
            SerializedWiring.Set(path, "letters", Enumerable.Range(0, 4).Select(i => AddLetter(path.transform, i * 2, UI.Theme.Brand)).ToArray());
            SerializedWiring.Set(path, "viewer", viewer);
            path.gameObject.SetActive(false);
            return path;
        }

        static LineRenderer AddLine(Transform parent, string name, float width, Color colour)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.sharedMaterial = MaterialFactory.Flat("Stage_Compass");
            line.widthMultiplier = width;
            line.startColor = line.endColor = colour;
            line.numCapVertices = line.numCornerVertices = 3;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.sortingOrder = -1;
            line.positionCount = 0;
            return line;
        }

        static TextMeshPro AddLetter(Transform ring, int sector, Color colour)
        {
            var letter = new GameObject(Bearing.Letter(sector)).AddComponent<TextMeshPro>();
            letter.transform.SetParent(ring, false);
            letter.font = FontFactory.Text();
            letter.text = Bearing.Letter(sector);
            letter.fontWeight = FontWeight.SemiBold;
            letter.alignment = TextAlignmentOptions.Center;
            letter.textWrappingMode = TextWrappingModes.NoWrap;
            letter.color = sector == 0 ? UI.Theme.Hex(0xFF7A70) : colour;
            letter.rectTransform.sizeDelta = new Vector2(4f, 2f);
            letter.sortingOrder = 1;
            letter.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return letter;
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
