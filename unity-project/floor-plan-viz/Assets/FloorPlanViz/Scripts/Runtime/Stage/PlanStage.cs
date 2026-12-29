using System;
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
    /// model into a texture for the plan's page, from outside or, at life size, as someone standing in it sees it.
    /// </summary>
    public sealed partial class PlanStage : MonoBehaviour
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

        /// <summary>Closer, where there is a panel beside the model for it to run on under.</summary>
        const float BesideZoom = 0.98f;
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
        const int CaptureQuality = 92;

        /// <summary>How a portrait is framed, closer than a preview, with more room for every storey.</summary>
        const float PortraitPitch = 35f;
        const float PortraitZoom = 0.86f;
        const float PortraitZoomPerHeight = 0.5f;

        /// <summary>Where the sun of a portrait stands: how high, and how far round to the viewer's right from straight behind them, in degrees.</summary>
        const float PortraitSunAltitude = 16f;
        const float PortraitSunSide = 52f;

        static readonly Color Night = new(0.006f, 0.012f, 0.032f);

        /// <summary>What a finished model stands on in a still, in either look of the app.</summary>
        public static readonly Color LightPaper = new(0.925f, 0.933f, 0.95f);
        public static readonly Color DarkPaper = new(0.341f, 0.392f, 0.482f);
        public static Color Paper => Appearance.IsDark ? DarkPaper : LightPaper;

        /// <summary>What a model stands before in a portrait: the sky of a warm day, or a slate one.</summary>
        public static readonly Color LightSky = SunMood.At(PortraitSunAltitude).Paper;
        public static readonly Color DarkSky = new(0.4f, 0.459f, 0.557f);
        public static Color PortraitSky => Appearance.IsDark ? DarkSky : LightSky;

        [SerializeField] FloorPlanBuilder builder;
        [SerializeField] GameObject scenery;
        [SerializeField] StageCamera stageCamera;
        [SerializeField] PlanRelief relief;
        [SerializeField] GameObject grid;
        [SerializeField] ParticleSystem dust;
        [SerializeField] Volume glow;
        [SerializeField] CompassRing compass;
        [SerializeField] DoorArrow doorArrow;
        [SerializeField] SunPath sunPath;
        [SerializeField] Surroundings surroundings;

        FloorPlanModel model;
        BuildingGeometry geometry;
        RenderTexture preview;
        Camera visitor;
        float covered;
        SunReport sunlight;
        SunPoint sun;
        SkyTone sky;
        CancellationTokenSource building;
        bool isFresh;

        /// <summary>The live picture of the model, or null when there is none.</summary>
        public Texture Preview => preview;

        public bool HasModel => model != null;

        /// <summary>The model on the stage, or null.</summary>
        public FloorPlanModel Model => model;

        public StageCamera Camera => stageCamera;

        /// <summary>Whether the model is being seen from inside, at life size.</summary>
        public bool IsInside => visitor != null || IsAround;

        /// <summary>The model is about to go, or to be seen from outside again, while someone stands in it.</summary>
        public event Action Emptied;

        /// <summary>The camera the stage is seen through.</summary>
        Camera Viewer => visitor != null ? visitor : IsInRoom ? room : stageCamera.View;

        /// <summary>Stops redrawing the preview, so the page can scroll without paying for it.</summary>
        public bool IsPaused
        {
            set
            {
                if (!ShowsRoom)
                    Viewer.enabled = scenery.activeSelf && model != null && !value;
            }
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
        /// Builds a plan's model out of sight, a little in each frame, for <see cref="ShowPreview"/> to have it at once. Returns false if the
        /// stage was needed for something else before it was done.
        /// </summary>
        public async Awaitable<bool> PrepareAsync(BuildingGeometry wanted)
        {
            if (model != null && ReferenceEquals(geometry, wanted))
                return true;
            Discard();
            geometry = wanted;
            relief.Hide();
            stageCamera.View.enabled = false;
            scenery.SetActive(true);
            building = new CancellationTokenSource();
            var built = await builder.BuildAsync(wanted, scenery.transform, building.Token);
            if (built == null)
                return false;
            Receive(built);
            isFresh = true;
            while (model == built && !built.Light.IsBaked)
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            return model == built;
        }

        /// <summary>
        /// Draws the plan's model into a texture of this size, building it first if it isn't already on the stage. A new model rises from the
        /// ground if <paramref name="rises"/>, or else is there at once, as <see cref="Photograph"/> shows it. With
        /// <paramref name="keepsView"/> the camera stays where it is, for a changed version of the model that was there.
        /// </summary>
        /// <param name="clear">The part of the texture that nothing is in front of, as shares of its size.</param>
        public void ShowPreview(BuildingGeometry shown, int width, int height, Rect clear, bool rises, bool keepsView)
        {
            scenery.SetActive(true);
            var isNew = Load(shown) || isFresh;
            isFresh = false;
            relief.Hide();
            SetMood(isWorking: false);
            SetSky(SkyTone.Studio);
            Resize(width, height);
            stageCamera.Raise = 0f;
            stageCamera.Clear = clear;
            if (IsInRoom)
                ShowPlainLight();
            else
            {
                stageCamera.View.targetTexture = preview;
                stageCamera.View.enabled = true;
            }
            if (!keepsView)
            {
                stageCamera.Drift = PreviewDrift;
                FramePreview(cut: true, PreviewZoom);
                ResetView();
            }
            if (isNew && rises)
                model.Effects.Reveal(PreviewRise);
        }

        /// <summary>Changes the size of the live picture, for when its place on the page has changed shape.</summary>
        /// <param name="clear">The part of it that nothing is in front of, as shares of its size.</param>
        public void SizePreview(int width, int height, Rect clear)
        {
            Resize(width, height);
            stageCamera.Clear = clear;
            if (!ShowsRoom)
                Viewer.targetTexture = preview;
            if (visitor != null)
                ClearView.Apply(visitor, clear);
        }

        /// <summary>
        /// Brings the model to life size, dressed to be stood in, and draws the live picture through a camera inside it from now on. It
        /// leads back out with <see cref="ComeOut"/>.
        /// </summary>
        public void GoInside(Camera eyes)
        {
            HideCompass();
            HideSun();
            Viewer.enabled = false;
            stageCamera.View.targetTexture = null;
            visitor = eyes;
            visitor.targetTexture = preview;
            ClearView.Apply(visitor, stageCamera.Clear);
            PutAway();
            Dress(eyes.transform);
            surroundings.ShowGarden(model.transform, model.Light);
            Physics.SyncTransforms();
        }

        /// <summary>Puts the model back on the stage, to be seen from outside as it was before.</summary>
        public void ComeOut()
        {
            if (!IsInside)
                return;
            IsAround = false;
            if (visitor != null)
            {
                visitor.targetTexture = null;
                ClearView.Apply(visitor, ClearView.Whole);
                visitor.enabled = false;
                visitor = null;
            }
            Emptied?.Invoke();
            ShowPlainLight();
            Lay();
            if (IsInRoom)
                room.enabled = true;
            else
            {
                stageCamera.View.targetTexture = preview;
                stageCamera.View.enabled = scenery.activeSelf;
            }
            if (model == null)
                return;
            model.SetOccupant(null);
            model.BaseVisible = true;
            Seat(ScaleOf(geometry));
            Physics.SyncTransforms();
        }

        /// <summary>Takes a picture of just what the clear part of the live one shows, with about this many pixels, as a JPEG.</summary>
        public async Awaitable<byte[]> Capture(int pixels, CancellationToken cancellation)
        {
            var isThroughRoom = ShowsRoom;
            var viewer = isThroughRoom ? stageCamera.View : Viewer;
            var clear = isThroughRoom ? ClearView.Whole : stageCamera.Clear;
            var seen = isThroughRoom ? new Vector2(room.pixelWidth, room.pixelHeight) : new Vector2(preview.width, preview.height);
            var size = Vector2.Scale(clear.size, seen);
            size *= Mathf.Sqrt(pixels / (size.x * size.y));
            var film = Film(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y));
            try
            {
                model.Light.Finish();
                // A photo is made from this one, so it is taken in the same light whatever the app looks like.
                if (!IsInside)
                {
                    SetPaper(LightPaper);
                    model.IsBoardDark = false;
                }
                viewer.targetTexture = film;
                ClearView.Apply(viewer, ClearView.Whole);
                if (isThroughRoom)
                    StandIn();
                RenderPipeline.SubmitRenderRequest(viewer, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
                viewer.targetTexture = isThroughRoom ? null : preview;
                ClearView.Apply(viewer, clear);
                if (!IsInside)
                {
                    SetSky(SkyTone.Studio);
                    model.IsBoardDark = Appearance.IsDark;
                }
                var picture = await Develop(film, cancellation);
                var jpeg = picture.EncodeToJPG(CaptureQuality);
                Destroy(picture);
                return jpeg;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(film);
            }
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
            var view = SunMood.At(now.Altitude).View;
            SetSky(Appearance.IsDark ? view.Dimmed : view);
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
            ShowPlainLight();
            SetSky(SkyTone.Studio);
        }

        /// <summary>Has the sky go with the look of the app, once that has changed.</summary>
        public void Repaint()
        {
            if (model == null || !scenery.activeSelf || grid.activeSelf)
                return;
            model.IsBoardDark = Appearance.IsDark;
            if (sunlight != null)
                MoveSun(sun);
            else
                SetSky(SkyTone.Studio);
        }

        void SetSky(SkyTone tone)
        {
            sky = tone;
            StageSky.Show(ShowsRoom ? Pale : tone);
            stageCamera.View.clearFlags = CameraClearFlags.Skybox;
        }

        /// <summary>Has the model stand before one colour, as in stills.</summary>
        void SetPaper(Color colour)
        {
            sky = SkyTone.Plain(colour);
            StageSky.Show(sky);
            stageCamera.View.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.View.backgroundColor = colour;
        }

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

        /// <summary>
        /// Draws the model that is up as in a portrait, in warm sunlight. The stage is as it was by the end of the frame. False if it is in use in
        /// a way that can't be put back.
        /// </summary>
        public bool Portray(RenderTexture film)
        {
            if (!CanDepict || model.Effects.IsRevealing || sunlight != null || compass.IsShown || model.Focus.IsOn)
                return false;
            var camera = stageCamera.View;
            var (screen, before) = (camera.targetTexture, sky);
            var (labels, upTo) = (model.LabelsVisible, model.VisibleUpTo);
            (model.LabelsVisible, model.VisibleUpTo) = (false, model.Levels.Count - 1);
            camera.targetTexture = film;
            var (height, zoom) = LightPortrait();
            stageCamera.Glance(Vector3.up * height, zoom * StageCamera.SubjectRadius, PreviewYaw, PortraitPitch);
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
            camera.targetTexture = screen;
            model.IsLidded = false;
            (model.LabelsVisible, model.VisibleUpTo) = (labels, upTo);
            ShowPlainLight();
            SetSky(before);
            return true;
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

        /// <summary>Has an arrow lead out of the door that a compass is read by, or takes it away when there is none.</summary>
        /// <param name="level">The place of the door's level in the building.</param>
        public void ShowDoor(int level, VastuEntrance door)
        {
            if (door == null)
                doorArrow.Hide();
            else
                doorArrow.Show(model, level, door.Position.ToVector2(), door.Facing);
        }

        /// <summary>The front of the compass and the foot of the door's arrow, as shares of the live picture's size from the bottom left; null for what isn't up.</summary>
        public (Vector2? ring, Vector2? door) Marks =>
            (compass.IsShown ? Viewer.WorldToViewportPoint(compass.Front) : null, doorArrow.IsShown ? Viewer.WorldToViewportPoint(doorArrow.Foot) : null);

        public void HideCompass()
        {
            doorArrow.Hide();
            if (!compass.IsShown)
                return;
            compass.Hide();
            ResetView();
        }

        public void ResetView() => FramePreview(cut: false, stageCamera.Clear.width < 1f ? BesideZoom : PreviewZoom);

        /// <summary>The view a finished model is first seen from. A building of several floors is looked at higher up, to sit in the middle.</summary>
        void FramePreview(bool cut, float closest)
        {
            var top = model.HeightsOf(model.Levels.Count - 1).x;
            var ring = compass.IsShown ? compass.Reach : sunlight != null ? sunPath.Reach : 0f;
            var isRinged = ring > 0f;
            var zoom = Mathf.Max(closest, ring / StageCamera.SubjectRadius * (sunlight != null ? SunMargin : CompassMargin));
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
            return Physics.Raycast(Viewer.ViewportPointToRay(viewport), out var hit, Reach)
                ? model.RoomAt(hit.point, hit.normal, hit.transform)
                : null;
        }

        /// <summary>
        /// Takes a still of a plan's model from where its preview starts, then clears the stage. The light is worked out in the background
        /// meanwhile. Returns null if the stage was needed for something else before the picture was taken.
        /// </summary>
        /// <param name="isPortrait">Whether to take it from closer by in warm sunlight, rather than in the light of the studio.</param>
        public async Awaitable<Texture2D> Photograph(BuildingGeometry subject, int width, int height, CancellationToken cancellation, bool isPortrait = false)
        {
            Hide();
            scenery.SetActive(true);
            SetMood(isWorking: false);
            Load(subject, waitForLight: false);
            var sitter = model;
            var film = Film(width, height);
            try
            {
                while (!sitter.Light.IsReady)
                {
                    await Awaitable.NextFrameAsync(cancellation);
                    if (model != sitter)
                        return null;
                }
                Expose(film, isPortrait);
                Clear();
                return await Develop(film, cancellation);
            }
            finally
            {
                RenderTexture.ReleaseTemporary(film);
                if (model != null && model == sitter)
                    Clear();
            }
        }

        /// <summary>
        /// Takes a still of a plan other than the one that is up, whose model comes back within the same frame. Without a view it shows the
        /// whole plan. Returns null if the stage has been cleared by the time it could be taken.
        /// </summary>
        public async Awaitable<Texture2D> Depict(BuildingGeometry subject, StageView view, int width, int height, CancellationToken cancellation)
        {
            while (HasModel && model.Effects.IsRevealing)
                await Awaitable.NextFrameAsync(cancellation);
            if (!CanDepict)
                return null;
            var live = model;
            var sitter = builder.Build(subject, scenery.transform);
            sitter.gameObject.SetActive(false);
            Reinstate(live);
            var film = Film(width, height);
            try
            {
                while (!sitter.Light.IsBaked)
                    await Awaitable.NextFrameAsync(cancellation);
                if (!CanDepict)
                    return null;
                Pose(sitter, view, film);
                return await Develop(film, cancellation);
            }
            finally
            {
                Destroy(sitter.gameObject);
                RenderTexture.ReleaseTemporary(film);
            }
        }

        /// <summary>Where a point of a plan is in a still of it, as shares of the still's width and height from the bottom left.</summary>
        /// <param name="aspect">The still's width for each unit of its height.</param>
        public Vector2 Locate(BuildingGeometry subject, StageView view, Vector3 point, float aspect) =>
            stageCamera.Locate(OnStage(subject, view.Level, point), OnStage(subject, view.Level, view.Centre), view.Radius * ScaleOf(subject), view.Yaw, view.Pitch, aspect);

        static float ScaleOf(BuildingGeometry subject) => ModelSize / Mathf.Max(subject.Bounds.Size.x, subject.Bounds.Size.y);

        /// <summary>A point above a level's floor, where it is once the plan's model stands on the stage.</summary>
        static Vector3 OnStage(BuildingGeometry subject, int level, Vector3 point)
        {
            var floor = subject.Levels.OrderBy(l => l.Elevation).ElementAt(level).Elevation;
            return Seat(subject, ScaleOf(subject)) + (point + Vector3.up * floor) * ScaleOf(subject);
        }

        bool CanDepict => scenery.activeSelf && model != null && !IsInside && !grid.activeSelf;

        /// <summary>Draws a model in place of the one that is up, in plain light and with nothing around it.</summary>
        void Pose(FloorPlanModel sitter, StageView view, RenderTexture film)
        {
            var live = model;
            var around = new[] { compass.gameObject, sunPath.gameObject }.Where(o => o.activeSelf).ToList();
            var camera = stageCamera.View;
            var (screen, before) = (camera.targetTexture, sky);
            around.ForEach(o => o.SetActive(false));
            live.gameObject.SetActive(false);
            if (sunlight != null || IsInRoom)
                surroundings.ShowStudio();
            try
            {
                var subject = sitter.Geometry;
                Seat(sitter, ScaleOf(subject));
                sitter.LabelsVisible = false;
                sitter.VisibleUpTo = view?.Level ?? sitter.Levels.Count - 1;
                sitter.gameObject.SetActive(true);
                sitter.Light.Finish();
                camera.targetTexture = film;
                SetPaper(Paper);
                if (view == null)
                    stageCamera.Glance(Vector3.zero, PreviewZoom * StageCamera.SubjectRadius, PreviewYaw, PreviewPitch);
                else
                    stageCamera.Glance(OnStage(subject, view.Level, view.Centre), view.Radius * ScaleOf(subject), view.Yaw, view.Pitch);
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
            }
            finally
            {
                sitter.gameObject.SetActive(false);
                camera.targetTexture = screen;
                SetSky(before);
                Reinstate(live);
                around.ForEach(o => o.SetActive(true));
                if (sunlight != null)
                    MoveSun(sun);
                else if (IsInRoom)
                    ShowPlainLight();
            }
        }

        /// <summary>Puts a model up again, which has the shaders take their light from it.</summary>
        static void Reinstate(FloorPlanModel live)
        {
            live.gameObject.SetActive(false);
            live.gameObject.SetActive(true);
        }

        static RenderTexture Film(int width, int height) =>
            RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true });

        /// <summary>Turns what has been drawn on a film into a picture that can be kept.</summary>
        static async Awaitable<Texture2D> Develop(RenderTexture film, CancellationToken cancellation)
        {
            var print = Print(film);
            try
            {
                var pixels = await AsyncGPUReadback.RequestAsync(print, 0, TextureFormat.RGBA32);
                cancellation.ThrowIfCancellationRequested();
                var picture = new Texture2D(print.width, print.height, TextureFormat.RGBA32, false) { name = "Plan picture", wrapMode = TextureWrapMode.Clamp };
                picture.LoadRawTextureData(pixels.GetData<byte>());
                picture.Apply(false);
                return picture;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(print);
            }
        }

        /// <summary>Copies a film to a texture with a single sample for each pixel. Reading a film itself gives plain magenta on iOS.</summary>
        static RenderTexture Print(RenderTexture film)
        {
            var print = RenderTexture.GetTemporary(new RenderTextureDescriptor(film.width, film.height, RenderTextureFormat.ARGB32, 0) { sRGB = true });
            var active = RenderTexture.active;
            Graphics.Blit(film, print);
            RenderTexture.active = active;
            return print;
        }

        /// <summary>Draws the stage once, now, without switching its camera on.</summary>
        void Expose(RenderTexture film, bool isPortrait)
        {
            var view = stageCamera.View;
            view.targetTexture = film;
            stageCamera.Raise = 0f;
            stageCamera.Clear = ClearView.Whole;
            if (isPortrait)
                PoseForPortrait();
            else
                FramePreview(cut: true, PreviewZoom);
            RenderPipeline.SubmitRenderRequest(view, new UniversalRenderPipeline.SingleCameraRequest { destination = film });
            view.targetTexture = null;
            if (!isPortrait)
                return;
            surroundings.ShowStudio();
            SetPaper(Paper);
        }

        /// <summary>Moves in on the model and lights it by a low, warm sun.</summary>
        void PoseForPortrait()
        {
            dust.Clear();
            var (height, zoom) = LightPortrait();
            stageCamera.Frame(PreviewYaw, PortraitPitch, zoom, cut: true, height);
        }

        /// <summary>Puts a low, warm sun behind the viewer. Returns how high to look and from how far.</summary>
        (float height, float zoom) LightPortrait()
        {
            var sunFrom = (PreviewYaw + 180f - PortraitSunSide) * Mathf.Deg2Rad;
            model.IsLidded = true;
            surroundings.ShowDaylight(model.transform, new Vector2(Mathf.Sin(sunFrom), Mathf.Cos(sunFrom)), PortraitSunAltitude);
            SetPaper(PortraitSky);
            var top = Mathf.Max(0f, model.HeightsOf(model.Levels.Count - 1).x) * model.transform.localScale.x;
            return (top * TallShare, PortraitZoom + top * PortraitZoomPerHeight);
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
            ComeOut();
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
            stageCamera.Clear = ClearView.Whole;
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
            Receive(builder.Build(wanted, scenery.transform));
            if (waitForLight)
                model.Light.Finish();
            return true;
        }

        void Receive(FloorPlanModel built)
        {
            model = built;
            model.LabelsVisible = false;
            model.LabelViewer = Viewer;
            Seat(ScaleOf(geometry));
        }

        /// <summary>Stands the model in the middle of the stage at this scale.</summary>
        void Seat(float scale) => Seat(model, scale);

        static void Seat(FloorPlanModel seated, float scale)
        {
            seated.transform.localScale = Vector3.one * scale;
            seated.transform.localPosition = Seat(seated.Geometry, scale);
        }

        /// <summary>Where a plan's own origin comes to be when the middle of it is the middle of the stage.</summary>
        static Vector3 Seat(BuildingGeometry seated, float scale)
        {
            var centre = (seated.Bounds.Min.ToVector2() + seated.Bounds.Max.ToVector2()) / 2f;
            return new Vector3(-centre.x, FloorPlanBuilder.BaseThickness, -centre.y) * scale;
        }

        /// <summary>Switches the old model off at once, as destroying it only takes effect at the end of the frame.</summary>
        void Discard()
        {
            building?.Cancel();
            building = null;
            isFresh = false;
            ComeOut();
            compass.Hide();
            doorArrow.Hide();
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
            if (!ShowsRoom)
                Viewer.targetTexture = null;
            preview.Release();
            Destroy(preview);
        }

        void OnDestroy() => ReleasePreview();
    }
}
