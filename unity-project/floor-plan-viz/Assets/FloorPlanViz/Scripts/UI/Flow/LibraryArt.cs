using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Puts pictures on the library's cards: what is on hand first, then drawings, then a photograph of each model that has none.</summary>
    public sealed class LibraryArt
    {
        const float SettleSeconds = 0.25f;

        readonly LibraryScreen library;
        readonly PageStack pages;
        readonly CoverStore covers;
        readonly DrawingCache drawings;

        public LibraryArt(LibraryScreen library, PageStack pages, CoverStore covers, DrawingCache drawings)
        {
            this.library = library;
            this.pages = pages;
            this.covers = covers;
            this.drawings = drawings;
        }

        public async Awaitable FillAsync(IReadOnlyList<PlanSummary> plans, CancellationToken cancellation)
        {
            foreach (var plan in plans)
                Card(plan)?.SetCover(await covers.LoadAsync(plan, cancellation));

            foreach (var plan in plans.Where(p => p.HasImage))
                Card(plan)?.SetDrawing(await drawings.GetAsync(plan.Id, cancellation));

            foreach (var plan in plans.Where(p => !covers.IsCurrent(p)))
            {
                await RestAsync(cancellation);
                await TakeCover(plan, cancellation);
            }
        }

        PlanCard Card(PlanSummary plan) => library.Card(plan.Id);

        async Awaitable TakeCover(PlanSummary plan, CancellationToken cancellation)
        {
            try
            {
                var cover = await covers.TakeAsync(plan, cancellation);
                if (cover != null)
                    Card(plan)?.SetCover(cover);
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
