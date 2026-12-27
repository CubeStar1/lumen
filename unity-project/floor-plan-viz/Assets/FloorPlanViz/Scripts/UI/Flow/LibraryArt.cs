using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Puts pictures on the home page: what is on hand first, then drawings, then the portrait at its top and a photograph of each model that has none.</summary>
    public sealed class LibraryArt
    {
        const float SettleSeconds = 0.25f;

        readonly LibraryScreen library;
        readonly PageStack pages;
        readonly CoverStore covers;
        readonly DrawingCache drawings;
        readonly PlanApiClient api;
        readonly PortraitStore portraits;
        readonly Func<BuildingGeometry> sample;

        /// <param name="sample">The plan whose model welcomes someone without any of their own.</param>
        public LibraryArt(LibraryScreen library, PageStack pages, CoverStore covers, DrawingCache drawings, PlanApiClient api, PortraitStore portraits,
            Func<BuildingGeometry> sample)
        {
            this.api = api;
            this.portraits = portraits;
            this.sample = sample;
            this.library = library;
            this.pages = pages;
            this.covers = covers;
            this.drawings = drawings;
        }

        public async Awaitable FillAsync(IReadOnlyList<PlanSummary> plans, CancellationToken cancellation)
        {
            if (plans.Count == 0)
            {
                library.WelcomePicture = await PortraitAsync("sample", _ => Ready(sample()), cancellation);
                return;
            }

            var latest = library.Latest;
            var key = PortraitStore.Key(latest);
            if (await portraits.LoadAsync(key, cancellation) is { } kept)
                library.HeroPicture = kept;
            foreach (var plan in plans)
                Card(plan)?.SetCover(await covers.LoadAsync(plan, cancellation));

            foreach (var plan in plans.Where(p => p.HasImage))
                Card(plan)?.SetDrawing(await drawings.GetAsync(plan.Id, cancellation));

            await Try(latest, async () => library.HeroPicture = await PortraitAsync(key, async token => (await api.GetAsync(latest.Id, token)).Plan.Geometry, cancellation));
            foreach (var plan in plans.Where(p => !covers.IsCurrent(p)))
            {
                await RestAsync(cancellation);
                await Try(plan, async () =>
                {
                    if (await covers.TakeAsync(plan, cancellation) is { } cover)
                        Card(plan)?.SetCover(cover);
                });
            }
        }

        PlanCard Card(PlanSummary plan) => library.Card(plan.Id);

        /// <summary>The portrait on hand, or else a new one, taken when there is time for it.</summary>
        async Awaitable<Texture2D> PortraitAsync(string key, Func<CancellationToken, Awaitable<BuildingGeometry>> subject, CancellationToken cancellation)
        {
            if (await portraits.LoadAsync(key, cancellation) is { } kept)
                return kept;
            var geometry = await subject(cancellation);
            await RestAsync(cancellation);
            return await portraits.TakeAsync(key, geometry, cancellation);
        }

        static async Awaitable<BuildingGeometry> Ready(BuildingGeometry geometry)
        {
            await Awaitable.NextFrameAsync();
            return geometry;
        }

        static async Awaitable Try(PlanSummary plan, Func<Awaitable> take)
        {
            try
            {
                await take();
            }
            catch (PlanApiException error)
            {
                Debug.LogWarning($"No picture for {plan.Id}: {error.Message}");
            }
        }

        /// <summary>Waits for a moment when nothing moves, as building a model can hold up a frame.</summary>
        async Awaitable RestAsync(CancellationToken cancellation)
        {
            var restedFor = 0f;
            while (restedFor < SettleSeconds)
            {
                await Awaitable.NextFrameAsync(cancellation);
                restedFor = library.IsAtRest && !pages.IsMoving ? restedFor + Time.unscaledDeltaTime : 0f;
            }
        }
    }
}
