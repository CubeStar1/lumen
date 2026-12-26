using System.Collections.Generic;
using System.Threading;
using FloorPlanViz.Api;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The downloaded photos of the open plan, and the views they were made from.</summary>
    public sealed class PhotoCache
    {
        readonly PlanApiClient api;
        readonly Dictionary<(string photo, bool isView), Texture2D> textures = new();
        readonly HashSet<(string photo, bool isView)> loading = new();

        public PhotoCache(PlanApiClient api) => this.api = api;

        /// <summary>The picture of a photo, or the view it was made from; null if it can't be had.</summary>
        public async Awaitable<Texture2D> GetAsync(string plan, string photo, bool isView, CancellationToken cancellation)
        {
            var key = (photo, isView);
            while (loading.Contains(key))
                await Awaitable.NextFrameAsync(cancellation);
            if (textures.TryGetValue(key, out var cached))
                return cached;
            loading.Add(key);
            try
            {
                return textures[key] = await (isView ? api.PhotoSourceAsync(plan, photo, cancellation) : api.PhotoImageAsync(plan, photo, cancellation));
            }
            catch (PlanApiException)
            {
                return null;
            }
            finally
            {
                loading.Remove(key);
            }
        }

        public void Clear()
        {
            foreach (var texture in textures.Values)
                Object.Destroy(texture);
            textures.Clear();
        }
    }
}
