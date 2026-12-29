using System;
using System.Linq;
using FloorPlanViz.Lighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace FloorPlanViz.Editor
{
    /// <summary>The garden studio: a sunny room with a round table that stands in for the real room when AR runs in the Editor.</summary>
    public static class StudioBuilder
    {
        const string PrefabPath = ProjectPaths.Prefabs + "/GardenStudio.prefab";
        const string MeshPath = ProjectPaths.Settings + "/GardenStudio.asset";
        const string PreferencesPath = "Assets/XR/UserSimulationSettings/Resources/XRSimulationPreferences.asset";
        const string ScanningPath = "Assets/XR/Resources/XRSimulationRuntimeSettings.asset";
        const string EnvironmentType = "UnityEngine.XR.Simulation.SimulationEnvironment, Unity.XR.Simulation";

        const float HalfWidth = 4.2f;
        const float HalfDepth = 3.4f;
        const float Height = 3.1f;
        const float WallThickness = 0.2f;
        const float WindowMargin = 0.7f;
        const float WindowTop = Height - 0.24f;
        const int Panes = 4;

        /// <summary>Enough for a table to be found about as fast as a phone finds one.</summary>
        const int RaysPerCast = 40;

        const float TableHeight = 0.74f;
        const float TableRadius = 1.02f;
        const float ModelSize = 1.28f;

        /// <summary>Low enough to reach the table through the window.</summary>
        static readonly Vector3 SunAngles = new(25f, 208f, 0f);

        static readonly Vector3 Eye = new(-1.15f, 1.75f, -2.05f);
        static readonly Vector3 LookingAt = new(0.08f, 0.8f, 0.1f);

        [MenuItem("Floor Plan Viz/Build Garden Studio")]
        public static void Build()
        {
            var root = new GameObject("GardenStudio");
            AddShell(root.transform);
            AddFurniture(root.transform);
            AddLawn(root.transform);
            AddGrading(root.transform);
            AddLight(root);
            Describe(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Use(prefab);
            AssetDatabase.SaveAssets();
        }

        static void AddShell(Transform root)
        {
            var wall = Finish("InteriorWall", "Wall", new Color(1f, 0.95f, 0.87f), 0.1f);
            var floor = Finish("Floor_Living", "Floor", new Color(0.95f, 0.9f, 0.84f), 0.45f);
            var ceiling = Finish("Ceiling", "Ceiling", new Color(0.96f, 0.95f, 0.93f), 0.1f);
            var frame = Finish("Frame", "Frame", new Color(0.1f, 0.1f, 0.11f), 0.4f);
            var oak = Finish("Furniture_Wood", "Oak", new Color(1f, 0.95f, 0.88f), 0.4f);
            var rug = Finish("Furniture_Rug", "Rug", new Color(0.9f, 0.87f, 0.82f), 0.05f);

            var room = new RoomSculptor();
            var outerX = HalfWidth + WallThickness;
            var outerZ = HalfDepth + WallThickness;
            room.Block(floor, new Vector3(-HalfWidth, -0.1f, -HalfDepth), new Vector3(HalfWidth, 0f, HalfDepth));
            room.Block(ceiling, new Vector3(-outerX, Height, -outerZ), new Vector3(outerX, Height + 0.1f, outerZ));
            room.Block(wall, new Vector3(-outerX, 0f, -outerZ), new Vector3(-HalfWidth, Height, outerZ));
            room.Block(wall, new Vector3(HalfWidth, 0f, -outerZ), new Vector3(outerX, Height, outerZ));
            room.Block(wall, new Vector3(-HalfWidth, 0f, -outerZ), new Vector3(HalfWidth, Height, -HalfDepth));

            const float Side = HalfWidth - WindowMargin;
            room.Block(wall, new Vector3(-HalfWidth, 0f, HalfDepth), new Vector3(-Side, Height, outerZ));
            room.Block(wall, new Vector3(Side, 0f, HalfDepth), new Vector3(HalfWidth, Height, outerZ));
            room.Block(wall, new Vector3(-Side, WindowTop, HalfDepth), new Vector3(Side, Height, outerZ));
            AddWindow(room, frame, Side);

            room.Disc(rug, new Vector3(0f, 0.001f, 0f), 1.75f, 0.014f, 0.006f);
            room.Disc(oak, new Vector3(0f, 0.014f, 0f), 0.42f, 0.04f, 0.015f);
            room.Disc(oak, new Vector3(0f, 0.05f, 0f), 0.12f, TableHeight - 0.09f, 0.005f);
            room.Disc(oak, new Vector3(0f, TableHeight - 0.045f, 0f), TableRadius, 0.045f, 0.018f);
            room.Build(root, MeshPath);
        }

        static void AddWindow(RoomSculptor room, Material frame, float side)
        {
            const float HalfBar = 0.028f;
            const float Front = HalfDepth + 0.015f;
            const float Back = HalfDepth + 0.105f;
            for (var i = 0; i <= Panes; i++)
            {
                var x = Mathf.Lerp(-side, side, i / (float)Panes);
                room.Block(frame, new Vector3(x - HalfBar, 0f, Front), new Vector3(x + HalfBar, WindowTop, Back));
            }
            room.Block(frame, new Vector3(-side, 0f, Front), new Vector3(side, HalfBar * 2f, Back));
            room.Block(frame, new Vector3(-side, WindowTop - HalfBar * 2f, Front), new Vector3(side, WindowTop, Back));
        }

        static void AddFurniture(Transform root)
        {
            Place(root, "PlantLarge", new Vector3(3.2f, 0f, 2.6f), 20f);
            Place(root, "Armchair", new Vector3(2.75f, 0f, 1.15f), 235f);
            Place(root, "SideTable", new Vector3(3.65f, 0f, 0.35f), -90f);
            Place(root, "Shelves", new Vector3(HalfWidth - 0.25f, 0f, -0.85f), -90f);
            Place(root, "TvCabinet", new Vector3(1.2f, 0f, -HalfDepth + 0.3f), 0f);
            Place(root, "VaseWide", new Vector3(-3.35f, 0f, 2.75f), 0f, 1.6f);
        }

        static void Place(Transform root, string name, Vector3 position, float turn, float scale = 1f)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{ProjectPaths.Prefabs}/Scanned/{name}.prefab");
            var piece = Object.Instantiate(source, root);
            piece.name = name;
            piece.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
            piece.transform.localScale *= scale;
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => MaterialFactory.Room($"Studio_{m.name.Replace("Scanned_", "")}", m, m.GetColor("_BaseColor"), 0.35f)).ToArray();
        }

        /// <summary>The lawn of the walkthrough's garden, just below the floor.</summary>
        static void AddLawn(Transform root)
        {
            var lawn = new GameObject("Lawn", typeof(MeshFilter), typeof(MeshRenderer));
            lawn.transform.SetParent(root, false);
            lawn.transform.localPosition = Vector3.down * 0.15f;
            lawn.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ProjectPaths.Settings}/Lawn.asset");
            var renderer = lawn.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{ProjectPaths.Materials}/Lawn.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void AddGrading(Transform root)
        {
            var profile = Grading.Profile("StudioGrading");
            Grading.Override<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Grading.Override<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.62f);
            var colour = Grading.Override<ColorAdjustments>(profile);
            colour.postExposure.Override(1.05f);
            colour.contrast.Override(4f);
            colour.saturation.Override(-4f);
            Grading.Override<WhiteBalance>(profile).temperature.Override(9f);

            var volume = new GameObject("Grading").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static void AddLight(GameObject root)
        {
            var room = root.AddComponent<VirtualRoom>();
            var serialized = new SerializedObject(room);
            serialized.FindProperty("sunAngles").vector3Value = SunAngles;
            serialized.FindProperty("sunColour").colorValue = new Color(1f, 0.92f, 0.8f);
            serialized.FindProperty("sunPower").floatValue = 1.5f;
            serialized.FindProperty("modelSize").floatValue = ModelSize;
            serialized.FindProperty("lifeSizeRenderer").intValue = RenderingSetup.LifeSizeRenderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Tells AR Foundation where the viewer starts and how far they can go. Its component for that is not public.</summary>
        static void Describe(GameObject root)
        {
            var type = Type.GetType(EnvironmentType, throwOnError: true);
            var serialized = new SerializedObject(root.AddComponent(type));
            var start = serialized.FindProperty("m_CameraStartingPose");
            start.FindPropertyRelative("position").vector3Value = Eye;
            start.FindPropertyRelative("rotation").quaternionValue = Quaternion.LookRotation(LookingAt - Eye);
            serialized.FindProperty("m_CameraMovementBounds").boundsValue =
                new Bounds(new Vector3(0f, 1.6f, 0f), new Vector3(HalfWidth * 2f - 0.6f, 2.4f, HalfDepth * 2f - 0.6f));
            serialized.FindProperty("m_DefaultViewPivot").vector3Value = Vector3.up * TableHeight;
            serialized.FindProperty("m_DefaultViewSize").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Use(GameObject prefab)
        {
            var preferences = AssetDatabase.LoadMainAssetAtPath(PreferencesPath);
            SerializedWiring.Set(preferences, "m_EnvironmentPrefab", prefab);
            EditorUtility.SetDirty(preferences);

            var scanning = AssetDatabase.LoadMainAssetAtPath(ScanningPath);
            SerializedWiring.Set(scanning, "m_EnvironmentScanParams.m_RaysPerCast", RaysPerCast);
            // Surfaces are looked for when the view has moved more than this, so less than nothing has them found while it is still too.
            SerializedWiring.Set(scanning, "m_EnvironmentScanParams.m_DeltaCameraDistanceToRescan", -1f);
            EditorUtility.SetDirty(scanning);
        }

        static Material Finish(string like, string name, Color tint, float smoothness) =>
            MaterialFactory.Room($"Studio_{name}", AssetDatabase.LoadAssetAtPath<Material>($"{ProjectPaths.Materials}/{like}.mat"), tint, smoothness);
    }
}
