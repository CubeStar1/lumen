using FloorPlanViz.AR;
using FloorPlanViz.Debugging;
using FloorPlanViz.Lighting;
using FloorPlanViz.Model;
using FloorPlanViz.Rendering;
using FloorPlanViz.UI;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FloorPlanViz.Editor
{
    /// <summary>Rebuilds the app's scenes from code so their setup is reproducible and reviewable.</summary>
    public static class SceneBuilder
    {
        [MenuItem("Floor Plan Viz/Rebuild Scenes")]
        public static void BuildAll()
        {
            AssetBuilder.BuildAll();
            RenderingSetup.Configure();
            BuildDebugScene();
            BuildMainScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectPaths.MainScene, true) };
        }

        public static void BuildDebugScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SurroundingsBuilder.Build();

            var camera = new GameObject("Camera", typeof(Camera), typeof(OrbitCamera));
            camera.tag = "MainCamera";
            var view = camera.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.86f, 0.87f, 0.89f);

            var builder = AddBuilder(new GameObject("Builder"));
            var loader = new GameObject("Plan").AddComponent<DebugPlanLoader>();
            SerializedWiring.Set(loader, "builder", builder);
            SerializedWiring.Set(loader, "orbitCamera", camera.GetComponent<OrbitCamera>());
            SerializedWiring.Set(loader, "plan", AssetDatabase.LoadAssetAtPath<TextAsset>(ProjectPaths.SamplePlan));

            EditorSceneManager.SaveScene(scene, ProjectPaths.DebugScene);
        }

        public static void BuildMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var surroundings = SurroundingsBuilder.Build();

            EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");
            if (Object.FindAnyObjectByType<ARSession>() == null)
                EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session");
            var session = Object.FindAnyObjectByType<ARSession>();
            var origin = Object.FindAnyObjectByType<XROrigin>();
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var viewer = ConfigureCamera(origin.Camera);

            var estimation = surroundings.gameObject.AddComponent<LightEstimator>();
            SerializedWiring.Set(estimation, "cameraManager", origin.Camera.GetComponent<ARCameraManager>());

            var planes = GetOrAdd<ARPlaneManager>(origin.gameObject);
            planes.planePrefab = AssetBuilder.PlanePrefab();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            var raycasts = GetOrAdd<ARRaycastManager>(origin.gameObject);
            var anchors = GetOrAdd<ARAnchorManager>(origin.gameObject);
            var reticle = (GameObject)PrefabUtility.InstantiatePrefab(AssetBuilder.ReticlePrefab());

            var app = new GameObject("App");
            var builder = AddBuilder(app);
            var gestures = app.AddComponent<ModelGestures>();
            var viewMode = app.AddComponent<ViewModeController>();
            SerializedWiring.Set(viewMode, "viewer", viewer);
            SerializedWiring.Set(viewMode, "gestures", gestures);

            var placement = app.AddComponent<PlacementController>();
            SerializedWiring.Set(placement, "raycastManager", raycasts);
            SerializedWiring.Set(placement, "planeManager", planes);
            SerializedWiring.Set(placement, "anchorManager", anchors);
            SerializedWiring.Set(placement, "viewer", viewer);
            SerializedWiring.Set(placement, "reticle", reticle.transform);

            UiKit.Use(AssetBuilder.Ui());
            var (backdrop, pages, overlays) = AddCanvas();
            var stage = StageBuilder.Build(builder, surroundings);
            var stack = pages.gameObject.AddComponent<PageStack>();
            var library = LibraryBuilder.Build(pages);
            var dim = UiKit.Stretch(UiKit.Node("Dim", pages), -2000f, -200f, -2000f, -200f);
            UiKit.OwnCanvas(dim);
            UiKit.Fill(dim, Color.black);
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();
            dimGroup.blocksRaycasts = false;
            var shadow = UiKit.EdgeShadow(pages);
            var detail = DetailBuilder.Build(pages, stage, stack);
            var flight = AddFlight(pages, stack);
            SerializedWiring.Set(stack, "root", library);
            SerializedWiring.Set(stack, "top", detail);
            SerializedWiring.Set(stack, "dim", dimGroup);
            SerializedWiring.Set(stack, "edgeShadow", shadow);
            var hud = HudBuilder.Build(pages);
            SerializedWiring.Set(viewMode, "walker", AddWalker("Walker", origin.Camera, hud));
            SerializedWiring.Set(detail.GetComponent<PhotoView>(), "walk", AddStageWalk(stage, detail));
            SerializedWiring.Set(viewMode, "surroundings", surroundings);
            SerializedWiring.Set(viewMode, "reflections", new GameObject("RoomReflections").AddComponent<RoomReflections>());
            app.AddComponent<FrameRateGuard>();
            OverlayBuilder.Prepare(overlays);
            var compass = VastuBuilder.Direction(overlays);
            var settingsSheet = OverlayBuilder.Settings(overlays);
            var menu = OverlayBuilder.Menu(overlays);
            var promptDialog = OverlayBuilder.Prompt(overlays);
            var pictureViewer = OverlayBuilder.Picture(overlays);
            var generation = OverlayBuilder.Generation(overlays);
            var processing = OverlayBuilder.Processing(overlays);
            var toast = OverlayBuilder.ToastBanner(overlays);

            var ar = app.AddComponent<ArExperience>();
            SerializedWiring.Set(ar, "session", session);
            SerializedWiring.Set(ar, "arCamera", origin.Camera);
            SerializedWiring.Set(ar, "builder", builder);
            SerializedWiring.Set(ar, "placement", placement);
            SerializedWiring.Set(ar, "viewMode", viewMode);
            SerializedWiring.Set(ar, "hud", hud);

            var requests = app.AddComponent<RequestRunner>();
            SerializedWiring.Set(requests, "overlay", processing);
            SerializedWiring.Set(requests, "generation", generation);
            SerializedWiring.Set(requests, "toast", toast);

            var flow = app.AddComponent<AppFlow>();
            SerializedWiring.Set(flow, "apiSettings", AssetBuilder.ApiSettings());
            SerializedWiring.Set(flow, "samplePlan", AssetDatabase.LoadAssetAtPath<TextAsset>(ProjectPaths.SamplePlan));
            SerializedWiring.Set(flow, "backdrop", backdrop);
            SerializedWiring.Set(flow, "pages", stack);
            SerializedWiring.Set(flow, "flight", flight);
            SerializedWiring.Set(flow, "stage", stage);
            SerializedWiring.Set(flow, "generation", generation);
            SerializedWiring.Set(flow, "requests", requests);
            SerializedWiring.Set(flow, "ar", ar);
            SerializedWiring.Set(flow, "library", library);
            SerializedWiring.Set(flow, "detail", detail);
            SerializedWiring.Set(flow, "hud", hud);
            SerializedWiring.Set(flow, "settingsSheet", settingsSheet);
            SerializedWiring.Set(flow, "menu", menu);
            SerializedWiring.Set(flow, "promptDialog", promptDialog);
            SerializedWiring.Set(flow, "pictureViewer", pictureViewer);
            SerializedWiring.Set(flow, "compass", compass);
            SerializedWiring.Set(flow, "toast", toast);

            foreach (var hidden in new AppScreen[] { detail, hud, compass, settingsSheet, menu, promptDialog, pictureViewer, generation, processing, toast })
                hidden.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, ProjectPaths.MainScene);
        }

        static Transform ConfigureCamera(Camera camera)
        {
            camera.tag = "MainCamera";
            camera.GetComponent<ARCameraManager>().requestedLightEstimation =
                UnityEngine.XR.ARFoundation.LightEstimation.AmbientIntensity | UnityEngine.XR.ARFoundation.LightEstimation.AmbientColor;
            var occlusion = GetOrAdd<AROcclusionManager>(camera.gameObject);
            occlusion.requestedHumanStencilMode = HumanSegmentationStencilMode.Fastest;
            occlusion.requestedHumanDepthMode = HumanSegmentationDepthMode.Fastest;
            occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Disabled;
            return camera.transform;
        }

        /// <summary>The first-person body and its camera, off until the walkthrough asks for game controls.</summary>
        /// <param name="controls">The screen with the thumbstick and look pad that move it.</param>
        static FirstPersonWalker AddWalker(string name, Camera arCamera, Component controls)
        {
            var body = new GameObject(name, typeof(CharacterController));
            var eye = new GameObject("WalkCamera", typeof(Camera));
            eye.tag = "MainCamera";
            eye.transform.SetParent(body.transform, false);
            var view = eye.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.Skybox;
            view.nearClipPlane = 0.05f;
            view.farClipPlane = 300f;
            view.fieldOfView = 70f;
            var rendering = view.GetUniversalAdditionalCameraData();
            rendering.renderPostProcessing = true;
            rendering.SetRenderer(RenderingSetup.LifeSizeRenderer);

            var walker = body.AddComponent<FirstPersonWalker>();
            SerializedWiring.Set(walker, "view", view);
            if (arCamera != null)
                SerializedWiring.Set(walker, "arView", arCamera);
            SerializedWiring.Set(walker, "joystick", controls.GetComponentInChildren<VirtualJoystick>(true));
            SerializedWiring.Set(walker, "lookPad", controls.GetComponentInChildren<LookPad>(true));
            body.SetActive(false);
            return walker;
        }

        /// <summary>The same first-person body for the model on a plan's page, whose camera draws into the page's picture.</summary>
        static StageWalk AddStageWalk(Stage.PlanStage stage, PlanDetailScreen detail)
        {
            var walk = stage.gameObject.AddComponent<StageWalk>();
            var walker = AddWalker("StageWalker", null, detail);
            walker.GetComponentInChildren<Camera>(true).tag = "Untagged";
            SerializedWiring.Set(walk, "stage", stage);
            SerializedWiring.Set(walk, "walker", walker);
            SerializedWiring.Set(walk, "reflections", new GameObject("StageReflections").AddComponent<RoomReflections>());
            return walk;
        }

        static FloorPlanBuilder AddBuilder(GameObject host)
        {
            var builder = host.AddComponent<FloorPlanBuilder>();
            SerializedWiring.Set(builder, "palette", AssetBuilder.Palette());
            SerializedWiring.Set(builder, "labelPrefab", AssetBuilder.LabelPrefab());
            SerializedWiring.Set(builder, "scanned", ScannedLibraryBuilder.Build());
            return builder;
        }

        static (GameObject backdrop, Transform pages, Transform overlays) AddCanvas()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(DensityScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var backdrop = UiKit.Stretch(UiKit.Node("Backdrop", canvas.transform));
            UiKit.Fill(backdrop, Theme.Background);
            var pages = UiKit.Stretch(UiKit.Node("Pages", canvas.transform));
            pages.gameObject.AddComponent<SafeAreaPanel>();
            var overlays = UiKit.Stretch(UiKit.Node("Overlays", canvas.transform));
            return (backdrop.gameObject, pages, overlays);
        }

        static PictureFlight AddFlight(Transform pages, PageStack stack)
        {
            var layer = UiKit.Stretch(UiKit.Node("PictureFlight", pages));
            layer.gameObject.AddComponent<Canvas>();
            var middle = Vector2.one * 0.5f;
            var picture = UiKit.Picture("Picture", layer, PictureFit.Height, radius: 16f);
            UiKit.Place(picture.rectTransform, middle, middle, middle, Vector2.zero, Vector2.zero);
            var flight = layer.gameObject.AddComponent<PictureFlight>();
            SerializedWiring.Set(flight, "stack", stack);
            SerializedWiring.Set(flight, "picture", picture);
            layer.gameObject.SetActive(false);
            return flight;
        }

        static T GetOrAdd<T>(GameObject host) where T : Component =>
            host.TryGetComponent<T>(out var component) ? component : host.AddComponent<T>();
    }
}
