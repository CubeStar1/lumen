using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The large picture on the home page: one plan, taken on the stage in warm sunlight. The latest is kept on the device, for
    /// each look of the app, so the page has it at once the next time.
    /// </summary>
    public sealed class PortraitStore
    {
        public const int Width = 2200;
        public const int Height = 1028;

        /// <summary>Goes up when portraits are to be taken differently, so that one already kept is taken again.</summary>
        const int Look = 4;

        readonly PlanStage stage;
        readonly PictureFiles files = new("Portraits");
        string name;
        Texture2D picture;

        public PortraitStore(PlanStage stage) => this.stage = stage;

        public static string Key(PlanSummary plan) => $"{plan.Id}_{plan.UpdatedAt.ToUniversalTime().Ticks}";

        /// <summary>The portrait on hand, or null if it has yet to be taken.</summary>
        public async Awaitable<Texture2D> LoadAsync(string key, CancellationToken cancellation)
        {
            var wanted = FileName(key);
            if (name == wanted)
                return picture;
            return await files.LoadAsync(wanted, cancellation) is { } kept ? Keep(kept, wanted) : null;
        }

        /// <summary>Builds a model and takes its portrait. Null if the stage was needed for something else meanwhile.</summary>
        public async Awaitable<Texture2D> TakeAsync(string key, BuildingGeometry subject, CancellationToken cancellation)
        {
            var wanted = FileName(key);
            var taken = await stage.Photograph(subject, Width, Height, cancellation, isPortrait: true);
            if (taken == null)
                return null;
            files.Delete("", kept: Stem(key));
            files.Save(taken, wanted);
            return Keep(taken, wanted);
        }

        static string Stem(string key) => $"{key}_{Look}";

        static string FileName(string key) => Stem(key) + PictureFiles.Tone;

        Texture2D Keep(Texture2D taken, string wanted)
        {
            Clear();
            (picture, name) = (taken, wanted);
            return taken;
        }

        public void Clear()
        {
            if (picture != null)
                Object.Destroy(picture);
            (picture, name) = (null, null);
        }
    }
}
