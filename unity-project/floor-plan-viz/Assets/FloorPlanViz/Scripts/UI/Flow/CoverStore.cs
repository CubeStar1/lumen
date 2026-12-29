using System.Collections.Generic;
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

        /// <summary>Goes up when pictures are to be taken differently, so that those already kept are taken again.</summary>
        const int Look = 3;

        sealed class Cover
        {
            public long Version;
            public Texture2D Picture;
        }

        readonly PlanApiClient api;
        readonly PlanStage stage;
        readonly PictureFiles files = new("Covers");
        readonly Dictionary<string, Cover> covers = new();

        public CoverStore(PlanApiClient api, PlanStage stage)
        {
            this.api = api;
            this.stage = stage;
        }

        static long Version(PlanSummary plan) => plan.UpdatedAt.ToUniversalTime().Ticks;

        static string FileName(PlanSummary plan) => $"{plan.Id}_{Version(plan)}_{Look}";

        /// <summary>The picture on hand, if any. One of an earlier state of the plan will do until <see cref="TakeAsync"/> has replaced it.</summary>
        public async Awaitable<Texture2D> LoadAsync(PlanSummary plan, CancellationToken cancellation)
        {
            if (covers.TryGetValue(plan.Id, out var known))
                return known.Picture;
            var name = files.Has(FileName(plan)) ? FileName(plan) : files.Find($"{plan.Id}_", $"_{Look}");
            if (name == null || await files.LoadAsync(name, cancellation) is not { } picture)
                return null;
            covers[plan.Id] = new Cover { Version = name == FileName(plan) ? Version(plan) : 0, Picture = picture };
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
            files.Save(picture, FileName(plan));
            return picture;
        }

        public void Forget(string id)
        {
            if (covers.Remove(id, out var cover))
                Object.Destroy(cover.Picture);
            files.Delete($"{id}_");
        }

        public void Clear()
        {
            foreach (var cover in covers.Values)
                Object.Destroy(cover.Picture);
            covers.Clear();
        }
    }
}
