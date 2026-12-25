using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Pictures of the plans' 3D models. Each is taken once on the stage and kept on the device, named after the plan and the moment it last
    /// changed, so a changed plan gets a new one.
    /// </summary>
    public sealed class CoverStore
    {
        const int Width = 800;
        const int Height = 600;
        const int JpegQuality = 90;

        /// <summary>Goes up when pictures are to be taken differently, so that those already kept are taken again.</summary>
        const int Look = 2;

        sealed class Cover
        {
            public long Version;
            public Texture2D Picture;
        }

        readonly PlanApiClient api;
        readonly PlanStage stage;
        readonly string folder = Path.Combine(Application.persistentDataPath, "Covers");
        readonly Dictionary<string, Cover> covers = new();

        public CoverStore(PlanApiClient api, PlanStage stage)
        {
            this.api = api;
            this.stage = stage;
            Directory.CreateDirectory(folder);
        }

        static long Version(PlanSummary plan) => plan.UpdatedAt.ToUniversalTime().Ticks;

        string FilePath(string id, long version) => Path.Combine(folder, $"{id}_{version}_{Look}.jpg");

        /// <summary>The picture on hand, if any. One of an earlier state of the plan will do until <see cref="TakeAsync"/> has replaced it.</summary>
        public async Awaitable<Texture2D> LoadAsync(PlanSummary plan, CancellationToken cancellation)
        {
            if (covers.TryGetValue(plan.Id, out var known))
                return known.Picture;
            var path = FilePath(plan.Id, Version(plan));
            if (!File.Exists(path))
                path = Directory.EnumerateFiles(folder, $"{plan.Id}_*.jpg").FirstOrDefault();
            if (path == null)
                return null;
            var bytes = await File.ReadAllBytesAsync(path, cancellation);
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (!picture.LoadImage(bytes, markNonReadable: true))
            {
                Object.Destroy(picture);
                File.Delete(path);
                return null;
            }
            var version = path == FilePath(plan.Id, Version(plan)) ? Version(plan) : 0;
            covers[plan.Id] = new Cover { Version = version, Picture = picture };
            return picture;
        }

        public bool IsCurrent(PlanSummary plan) => covers.TryGetValue(plan.Id, out var known) && known.Version == Version(plan);

        /// <summary>Builds the plan's model and takes its picture. Null if the stage was needed for something else meanwhile.</summary>
        public async Awaitable<Texture2D> TakeAsync(PlanSummary plan, CancellationToken cancellation)
        {
            var saved = await api.GetAsync(plan.Id, cancellation);
            var picture = await stage.Photograph(saved.Plan.Geometry, Width, Height, cancellation);
            if (picture == null)
                return null;
            Forget(plan.Id);
            covers[plan.Id] = new Cover { Version = Version(plan), Picture = picture };
            Save(picture, FilePath(plan.Id, Version(plan)));
            return picture;
        }

        public void Forget(string id)
        {
            if (covers.Remove(id, out var cover))
                Object.Destroy(cover.Picture);
            foreach (var path in Directory.EnumerateFiles(folder, $"{id}_*.jpg").ToList())
                File.Delete(path);
        }

        public void Clear()
        {
            foreach (var cover in covers.Values)
                Object.Destroy(cover.Picture);
            covers.Clear();
        }

        /// <summary>Compresses and writes on another thread, then lets go of the main memory copy.</summary>
        static async void Save(Texture2D picture, string path)
        {
            var pixels = picture.GetRawTextureData();
            picture.Apply(false, makeNoLongerReadable: true);
            var (format, width, height) = (picture.graphicsFormat, (uint)picture.width, (uint)picture.height);
            await Awaitable.BackgroundThreadAsync();
            try
            {
                File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(pixels, format, width, height, 0, JpegQuality));
            }
            catch (IOException error)
            {
                Debug.LogWarning($"Couldn't keep a plan's picture: {error.Message}");
            }
        }
    }
}
