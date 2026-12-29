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
    /// changed, so a changed plan gets a new one. The app's light and dark looks each have their own.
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
            public string Tone;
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

        /// <summary>What a picture of the plan as it is now is called, but for the look it goes with.</summary>
        static string Stem(PlanSummary plan) => $"{plan.Id}_{Version(plan)}_{Look}";

        static string FileName(PlanSummary plan) => Stem(plan) + PictureFiles.Tone;

        /// <summary>The picture on hand, if any. One of an earlier state of the plan, or for the other look, will do until <see cref="TakeAsync"/> has replaced it.</summary>
        public async Awaitable<Texture2D> LoadAsync(PlanSummary plan, CancellationToken cancellation)
        {
            var tone = PictureFiles.Tone;
            if (covers.TryGetValue(plan.Id, out var known) && known.Tone == tone)
                return known.Picture;
            var wanted = FileName(plan);
            var name = files.Has(wanted) ? wanted : files.Find($"{plan.Id}_", $"_{Look}{tone}");
            if (name == null && known != null)
                return known.Picture;
            name ??= files.Find($"{plan.Id}_", $"_{Look}{PictureFiles.OtherTone}");
            if (name == null || await files.LoadAsync(name, cancellation) is not { } picture)
                return known?.Picture;
            Drop(plan.Id);
            covers[plan.Id] = new Cover { Version = name == wanted ? Version(plan) : 0, Tone = tone, Picture = picture };
            return picture;
        }

        public bool IsCurrent(PlanSummary plan) => covers.TryGetValue(plan.Id, out var known) && known.Version == Version(plan) && known.Tone == PictureFiles.Tone;

        /// <summary>Builds the plan's model and takes its picture. Null if the stage was needed for something else meanwhile.</summary>
        public async Awaitable<Texture2D> TakeAsync(PlanSummary plan, CancellationToken cancellation)
        {
            var saved = await api.GetAsync(plan.Id, cancellation);
            var tone = PictureFiles.Tone;
            var picture = await stage.Photograph(saved.Plan.Geometry, Width, Height, cancellation);
            if (picture == null)
                return null;
            Drop(plan.Id);
            files.Delete($"{plan.Id}_", kept: Stem(plan));
            covers[plan.Id] = new Cover { Version = Version(plan), Tone = tone, Picture = picture };
            files.Save(picture, Stem(plan) + tone);
            return picture;
        }

        public void Forget(string id)
        {
            Drop(id);
            files.Delete($"{id}_");
        }

        void Drop(string id)
        {
            if (covers.Remove(id, out var cover))
                Object.Destroy(cover.Picture);
        }

        public void Clear()
        {
            foreach (var cover in covers.Values)
                Object.Destroy(cover.Picture);
            covers.Clear();
        }
    }
}
