using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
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
        const float PreviewYaw = 32f;
        const float PreviewPitch = 42f;
        const float PreviewZoom = 1.12f;
        const float TallShare = 0.55f;
        const float RingedTallShare = 0.34f;
        const float CompassMargin = 1.06f;
        const float MostCovered = 0.25f;

        /// <summary>Room for the page's own bar above a sunlit model, whose far corner would otherwise be under it.</summary>
        const float SunMargin = 1.13f;
        const float BarShare = 0.09f;

        /// <summary>How much of a move up or down is seen from where the preview is looked at.</summary>
        const float UprightShare = 0.74f;

        /// <summary>Where a sunlit model is looked at from: the south-south-west, as the sun shines in on that side for most of the day.</summary>
        const float SunnyBearing = 28f;

        const float SunnyRoomPitch = 72f;
        const float GlancePitch = 76f;
        const float GlanceMargin = 1.12f;
        const float RoomPitch = 58f;
        const float RoomMargin = 1.45f;
        const float Reach = 30f;

        static readonly Color Night = new(0.006f, 0.012f, 0.032f);
        /// <summary>What a finished model stands on.</summary>
        public static readonly Color Paper = new(0.925f, 0.933f, 0.95f);

        [SerializeField] FloorPlanBuilder builder;
        [SerializeField] GameObject scenery;
        [SerializeField] StageCamera stageCamera;
        [SerializeField] PlanRelief relief;
        [SerializeField] GameObject grid;
        [SerializeField] ParticleSystem dust;
        [SerializeField] Volume glow;
        [SerializeField] CompassRing compass;
        [SerializeField] SunPath sunPath;
        [SerializeField] Surroundings surroundings;

        FloorPlanModel model;
        BuildingGeometry geometry;
        RenderTexture preview;
        float covered;
        SunReport sunlight;
        SunPoint sun;

        /// <summary>The live picture of the model, or null when there is none.</summary>
        public Texture Preview => preview;

        public bool HasModel => model != null;

        /// <summary>The model on the stage, or null.</summary>
        public FloorPlanModel Model => model;

        public StageCamera Camera => stageCamera;

        /// <summary>The colour behind the model.</summary>
        public Color Backdrop => stageCamera.View.backgroundColor;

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

        /// <summary>
        /// Draws the plan's model into a texture of this size, building it first if it isn't already on the stage. A new model rises from the
        /// ground if <paramref name="rises"/>, or else is there at once, as <see cref="Photograph"/> shows it. With
        /// <paramref name="keepsView"/> the camera stays where it is, for a changed version of the model that was there.
        /// </summary>
        public void ShowPreview(BuildingGeometry shown, int width, int height, bool rises, bool keepsView)
        {
            scenery.SetActive(true);
            var isNew = Load(shown);
            relief.Hide();
            SetMood(isWorking: false);
            Resize(width, height);
            stageCamera.View.targetTexture = preview;
            stageCamera.Raise = 0f;
            stageCamera.View.enabled = true;
            if (!keepsView)
            {
                stageCamera.Drift = PreviewDrift;
                FramePreview(cut: true);
            }
            if (isNew && rises)
                model.Effects.Reveal(PreviewRise);
        }

        /// <summary>Changes the size of the live picture, for when its place on the page has changed shape.</summary>
        public void SizePreview(int width, int height)
        {
            Resize(width, height);
            stageCamera.View.targetTexture = preview;
        }

        /// <summary>Moves in on one room of the model and fades the rest, or goes back to the whole of it when there is none.</summary>
        public void ShowRoom(int level, RoomData room)
        {
            model.Focus.Show(level, room);
            if (sunlight != null)
                sunPath.gameObject.SetActive(room == null);
            if (room == null)
            {
                ResetView();
                return;
            }
            var (centre, radius) = Extent(level, room);
            stageCamera.LookAt(centre, radius * RoomMargin, sunlight != null ? SunnyRoomPitch : RoomPitch);
        }

        /// <summary>The middle of a room on the stage, and how far it reaches from there.</summary>
        (Vector3 centre, float radius) Extent(int level, RoomData room)
        {
            var outline = RoomFacts.Outline(room);
            var (min, max) = (outline.Aggregate(Vector2.Min), outline.Aggregate(Vector2.Max));
            var middle = (min + max) / 2f;
            var heights = model.HeightsOf(level);
            var place = model.transform;
            var centre = place.localPosition + place.localScale.x * new Vector3(middle.x, Mathf.Lerp(heights.x, heights.y, 0.25f), middle.y);
            return (centre, (max - min).magnitude / 2f * place.localScale.x);
        }

        /// <summary>Lights the model by the sun of a day, with its path above. <see cref="MoveSun"/> then takes it along.</summary>
        /// <param name="coveredShare">How much of the view, from the bottom, has something in front of it.</param>
        public void ShowSun(SunReport report, SunPoint now, float coveredShare)
        {
            var isNew = sunlight == null;
            var isRoomPicked = !isNew && !sunPath.gameObject.activeSelf;
            (sunlight, covered) = (report, Mathf.Min(coveredShare, MostCovered));
            model.IsLidded = true;
            sunPath.Show(model, report);
            MoveSun(now);
            sunPath.gameObject.SetActive(!isRoomPicked);
            stageCamera.Drift = 0f;
            if (isNew)
                ResetView();
        }

        public void MoveSun(SunPoint now)
        {
            sun = now;
            surroundings.ShowDaylight(model.transform, Bearing.OnPlan(now.Azimuth, sunlight.Top.Value), now.Altitude);
            sunPath.Move(now);
            SetPaper(SunMood.At(now.Altitude).Paper);
        }

        public void HideSun()
        {
            if (sunlight == null)
                return;
            PutOutSun();
            model.IsLidded = false;
            ResetView();
        }

        void PutOutSun()
        {
            if (sunlight == null)
                return;
            sunlight = null;
            sunPath.Hide();
            surroundings.ShowStudio();
            SetPaper(Paper);
        }

        void SetPaper(Color colour) => stageCamera.View.backgroundColor = RoomFocus.Paper = colour;

        /// <summary>Draws one room as it looks with the sun somewhere else. The sun on the stage stays where it was.</summary>
        public void PictureRoom(int level, RoomData room, SunPoint at, RenderTexture film)
        {
            var before = sun;
            var hadPath = sunPath.gameObject.activeSelf;
            var (centre, radius) = Extent(level, room);
            MoveSun(at);
            SetPaper(Paper);
            sunPath.gameObject.SetActive(false);
            var view = stageCamera.View;
            var screen = view.targetTexture;
            view.targetTexture = film;
            stageCamera.Glance(centre, radius * GlanceMargin, SunnyBearing - sunlight.Top.Value, GlancePitch);
            RenderPipeline.SubmitRenderRequest(view, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
            view.targetTexture = screen;
            sunPath.gameObject.SetActive(hadPath);
            MoveSun(before);
        }

        /// <summary>Lays a compass around the model, whose plan's top has this bearing.</summary>
        /// <param name="coveredShare">How much of the view, from the bottom, has something in front of it.</param>
        public void ShowCompass(float top, Vector2 centre, float coveredShare)
        {
            var isNew = !compass.IsShown;
            covered = Mathf.Min(coveredShare, MostCovered);
            compass.Show(model, top, centre);
            if (isNew)
                ResetView();
        }

        public void HideCompass()
        {
            if (!compass.IsShown)
                return;
            compass.Hide();
            ResetView();
        }

        public void ResetView() => FramePreview(cut: false);

        /// <summary>The view a finished model is first seen from. A building of several floors is looked at higher up, to sit in the middle.</summary>
        void FramePreview(bool cut)
        {
            var top = model.HeightsOf(model.Levels.Count - 1).x;
            var ring = compass.IsShown ? compass.Reach : sunlight != null ? sunPath.Reach : 0f;
            var isRinged = ring > 0f;
            var zoom = Mathf.Max(PreviewZoom, ring / StageCamera.SubjectRadius * (sunlight != null ? SunMargin : CompassMargin));
            var yaw = sunlight != null ? SunnyBearing - sunlight.Top.Value : PreviewYaw;
            var height = Mathf.Max(0f, top) * (isRinged ? RingedTallShare : TallShare) * model.transform.localScale.x;
            var lowered = isRinged ? (covered - (sunlight != null ? BarShare : 0f)) * StageCamera.SubjectRadius * zoom / UprightShare : 0f;
            stageCamera.Frame(yaw, PreviewPitch, zoom, cut, height - lowered);
        }

        /// <summary>The room seen at a point of the live picture, given as shares of its width and height from the bottom left.</summary>
        public (int level, RoomData room)? RoomAt(Vector2 viewport)
        {
            if (model == null)
                return null;
            Physics.SyncTransforms();
            return Physics.Raycast(stageCamera.View.ViewportPointToRay(viewport), out var hit, Reach)
                ? model.RoomAt(hit.point, hit.normal, hit.transform)
                : null;
        }

        /// <summary>
        /// Takes a still of a plan's model from where its preview starts, then clears the stage. The light is worked out in the background
        /// meanwhile. Returns null if the stage was needed for something else before the picture was taken.
        /// </summary>
        public async Awaitable<Texture2D> Photograph(BuildingGeometry subject, int width, int height, CancellationToken cancellation)
        {
            Hide();
            scenery.SetActive(true);
            SetMood(isWorking: false);
            Load(subject, waitForLight: false);
            var sitter = model;
            var film = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true });
            try
            {
                while (!sitter.Light.IsReady)
                {
                    await Awaitable.NextFrameAsync(cancellation);
                    if (model != sitter)
                        return null;
                }
                Expose(film);
                Clear();
                var pixels = await AsyncGPUReadback.RequestAsync(film, 0, TextureFormat.RGBA32);
                cancellation.ThrowIfCancellationRequested();
                var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Plan cover", wrapMode = TextureWrapMode.Clamp };
                picture.LoadRawTextureData(pixels.GetData<byte>());
                picture.Apply(false);
                return picture;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(film);
                if (model != null && model == sitter)
                    Clear();
            }
        }

        /// <summary>Draws the stage once, now, without switching its camera on.</summary>
        void Expose(RenderTexture film)
        {
            var view = stageCamera.View;
            view.targetTexture = film;
            stageCamera.Raise = 0f;
            FramePreview(cut: true);
            RenderPipeline.SubmitRenderRequest(view, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
            view.targetTexture = null;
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
            PutOutSun();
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
            SetPaper(isWorking ? Night : Paper);
            stageCamera.View.GetUniversalAdditionalCameraData().renderPostProcessing = isWorking;
        }

        bool Load(BuildingGeometry wanted, bool waitForLight = true)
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
            model.LabelViewer = stageCamera.View;
            var scale = ModelSize / model.Footprint;
            var centre = (wanted.Bounds.Min.ToVector2() + wanted.Bounds.Max.ToVector2()) / 2f;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = new Vector3(-centre.x, model.BaseThickness, -centre.y) * scale;
            if (waitForLight)
                model.Light.Finish();
            return true;
        }

        /// <summary>Switches the old model off at once, as destroying it only takes effect at the end of the frame.</summary>
        void Discard()
        {
            compass.Hide();
            PutOutSun();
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
