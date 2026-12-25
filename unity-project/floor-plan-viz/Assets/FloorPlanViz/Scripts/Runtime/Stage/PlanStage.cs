using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Stage
{
    /// <summary>
    /// The 3D scene outside AR. It fills the screen while a plan is being made, from the photo to the finished model, and afterwards draws that
    /// model into a texture for the plan's page.
    /// </summary>
    public sealed class PlanStage : MonoBehaviour
    {
        const float ModelSize = 1f;
        const float RevealSeconds = 2.6f;
        const float RevealDelay = 0.45f;
        const float AdmireSeconds = 0.9f;
        const float PreviewRise = 1.3f;
        const float WorkingDrift = 7f;
        const float PreviewDrift = 9f;

        static readonly Color Night = new(0.006f, 0.012f, 0.032f);
        static readonly Color Paper = new(0.925f, 0.933f, 0.95f);

        [SerializeField] FloorPlanBuilder builder;
        [SerializeField] GameObject scenery;
        [SerializeField] StageCamera stageCamera;
        [SerializeField] PlanRelief relief;
        [SerializeField] GameObject grid;
        [SerializeField] ParticleSystem dust;
        [SerializeField] Volume glow;

        FloorPlanModel model;
        BuildingGeometry geometry;
        RenderTexture preview;

        /// <summary>The live picture of the model, or null when there is none.</summary>
        public Texture Preview => preview;

        public bool HasModel => model != null;

        public StageCamera Camera => stageCamera;

        /// <summary>Stops redrawing the preview, so the page can scroll without paying for it.</summary>
        public bool IsPaused
        {
            set => stageCamera.View.enabled = scenery.activeSelf && !value;
        }

        void Awake() => Hide();

        /// <summary>Fills the screen with the user's drawing being read.</summary>
        public void Read(Texture photo)
        {
            Discard();
            geometry = null;
            Fill();
            relief.Show(photo);
            stageCamera.Frame(-24f, 62f, 1.5f, cut: true);
            stageCamera.Frame(16f, 42f, 1.12f);
        }

        /// <summary>Fills the screen with a finished plan that is being changed.</summary>
        public void Rework(BuildingGeometry current)
        {
            Fill();
            Load(current);
            relief.Hide();
            model.Effects.IsScanning = true;
            stageCamera.Frame(-30f, 48f, 1.25f, cut: true);
            stageCamera.Frame(10f, 40f, 1.12f);
        }

        /// <summary>Builds the finished plan out of light in place of whatever is on the stage. Returns once it has been admired.</summary>
        public async Awaitable Finish(BuildingGeometry finished)
        {
            relief.Dissolve();
            var token = destroyCancellationToken;
            await Awaitable.WaitForSecondsAsync(relief.gameObject.activeSelf ? RevealDelay : 0f, token);
            Load(finished);
            model.Effects.Reveal(RevealSeconds);
            stageCamera.Frame(52f, 38f, 1.14f);
            await Awaitable.WaitForSecondsAsync(RevealSeconds + AdmireSeconds, token);
        }

        /// <summary>Draws the plan's model into a texture of this size, building it first if it isn't already on the stage.</summary>
        public void ShowPreview(BuildingGeometry shown, int width, int height)
        {
            scenery.SetActive(true);
            var isNew = Load(shown);
            relief.Hide();
            SetMood(isWorking: false);
            Resize(width, height);
            stageCamera.View.targetTexture = preview;
            stageCamera.Raise = 0f;
            stageCamera.Drift = PreviewDrift;
            stageCamera.View.enabled = true;
            stageCamera.Frame(32f, 42f, 1.12f, cut: true);
            if (isNew)
                model.Effects.Reveal(PreviewRise);
        }

        /// <summary>Clears the stage: nothing is drawn and the model is gone.</summary>
        public void Clear()
        {
            Hide();
            Discard();
            geometry = null;
        }

        void Hide()
        {
            relief.Hide();
            glow.enabled = false;
            stageCamera.View.enabled = false;
            stageCamera.View.targetTexture = null;
            scenery.SetActive(false);
        }

        void Fill()
        {
            SetMood(isWorking: true);
            stageCamera.View.targetTexture = null;
            stageCamera.Raise = 0.09f;
            stageCamera.Drift = WorkingDrift;
            scenery.SetActive(true);
            stageCamera.View.enabled = true;
        }

        void SetMood(bool isWorking)
        {
            grid.SetActive(isWorking);
            glow.enabled = isWorking;
            stageCamera.View.backgroundColor = isWorking ? Night : Paper;
            stageCamera.View.GetUniversalAdditionalCameraData().renderPostProcessing = isWorking;
        }

        bool Load(BuildingGeometry wanted)
        {
            if (model != null && ReferenceEquals(geometry, wanted))
            {
                model.Effects.IsScanning = false;
                return false;
            }
            Discard();
            geometry = wanted;
            model = builder.Build(wanted, scenery.transform);
            model.LabelsVisible = false;
            var scale = ModelSize / model.Footprint;
            var centre = (wanted.Bounds.Min.ToVector2() + wanted.Bounds.Max.ToVector2()) / 2f;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(-centre.x, model.BaseThickness, -centre.y) * scale;
            model.Light.Finish();
            return true;
        }

        /// <summary>Switches the old model off at once, as destroying it only takes effect at the end of the frame.</summary>
        void Discard()
        {
            if (model == null)
                return;
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            model = null;
        }

        void Resize(int width, int height)
        {
            if (preview != null && preview.width == width && preview.height == height)
                return;
            ReleasePreview();
            preview = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Plan preview", antiAliasing = 4 };
        }

        void Update()
        {
            if (!scenery.activeSelf)
                return;
            var emission = dust.emission;
            emission.enabled = grid.activeSelf;
            var shape = dust.shape;
            var alongBeam = relief.IsReading;
            shape.position = new Vector3(alongBeam ? relief.BeamOffset : 0f, 0f, 0f);
            shape.scale = alongBeam ? new Vector3(0.03f, 0.02f, 0.9f) : new Vector3(1.6f, 0.02f, 1.6f);
        }

        void ReleasePreview()
        {
            if (preview == null)
                return;
            stageCamera.View.targetTexture = null;
            preview.Release();
            Destroy(preview);
        }

        void OnDestroy() => ReleasePreview();
    }
}
