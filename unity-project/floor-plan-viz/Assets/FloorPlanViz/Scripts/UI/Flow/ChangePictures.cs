using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Stage;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Pictures of what changes did to the open plan, taken on the stage from the plan's earlier versions. Versions never change, so each is
    /// taken once and kept on the device. They are taken one at a time.
    /// </summary>
    public sealed class ChangePictures
    {
        const int Width = 960;
        const int Height = 600;

        /// <summary>Goes up when pictures are to be taken differently, so that those already kept are taken again.</summary>
        const int Look = 2;

        readonly PlanApiClient api;
        readonly PlanStage stage;
        readonly PictureFiles files = new("Changes");
        readonly Dictionary<int, BuildingGeometry> plans = new();
        readonly Dictionary<string, Texture2D> pictures = new();
        CancellationTokenSource open;
        string plan;
        bool isBusy;

        public ChangePictures(PlanApiClient api, PlanStage stage) => (this.api, this.stage) = (api, stage);

        /// <summary>Starts on a plan. Pictures of the last one are only let go of now, as its page was still to be seen while it closed.</summary>
        public void Open(string id)
        {
            Close();
            plans.Clear();
            foreach (var picture in pictures.Values)
                Object.Destroy(picture);
            pictures.Clear();
            plan = id;
            open = new CancellationTokenSource();
        }

        public void Close()
        {
            open?.Cancel();
            open = null;
        }

        /// <summary>Deletes what is kept of a plan.</summary>
        public void Forget(string id) => files.Delete($"{id}_");

        /// <summary>The room that a message changed most, before and after. Null if it can't be pictured.</summary>
        public Awaitable<ChangePicture> OfAsync(ChatMessage message) => InTurn(async token =>
        {
            var room = message.Changes.Where(c => c.Room != null).OrderByDescending(c => c.Items.Count).First();
            return await PairAsync(message.Base.Value, message.Version.Value, room, token);
        });

        /// <summary>A version of the plan: the room it changed, or all of the home if there was more to it.</summary>
        public Awaitable<Texture2D> OfAsync(PlanVersion version) => InTurn(async token =>
        {
            if (version.Parent is { } parent && version.Changes.Count == 1 && version.Changes[0].Room != null)
                return (await PairAsync(parent, version.Id, version.Changes[0], token))?.After;
            return await TakeAsync($"{version.Id}", await PlanAsync(version.Id, token), null, token);
        });

        async Awaitable<ChangePicture> PairAsync(int from, int to, RoomChanges changes, CancellationToken token)
        {
            var (before, after) = (await PlanAsync(from, token), await PlanAsync(to, token));
            var levels = after.Levels.OrderBy(l => l.Elevation).ToList();
            var level = levels.FindIndex(l => l.Index == changes.Level);
            var room = level < 0 ? null : levels[level].Rooms.FirstOrDefault(r => r.Id == changes.Room);
            if (room == null)
                return null;
            var focus = ChangeFocus.Of(before.Levels.FirstOrDefault(l => l.Index == changes.Level), levels[level], room);
            var view = new StageView { Level = level, Centre = focus.Centre, Radius = focus.Radius, Yaw = focus.Yaw, Pitch = focus.Pitch };
            var name = $"{from}-{to}-{changes.Level}-{changes.Room}";
            var pair = new ChangePicture
            {
                Before = await TakeAsync($"{name}-before", before, view, token),
                After = await TakeAsync($"{name}-after", after, view, token),
                Spots = focus.Spots.Select(s => new ChangePicture.Spot(stage.Locate(after, view, s.Point, Width / (float)Height), s.Kind)).ToList(),
            };
            return pair.Before == null || pair.After == null ? null : pair;
        }

        async Awaitable<Texture2D> TakeAsync(string name, BuildingGeometry subject, StageView view, CancellationToken token)
        {
            name += PictureFiles.Tone;
            if (pictures.TryGetValue(name, out var known))
                return known;
            var file = $"{plan}_{name}_{Look}";
            var picture = await files.LoadAsync(file, token);
            if (picture == null)
            {
                picture = await stage.Depict(subject, view, Width, Height, token);
                if (picture == null)
                    return null;
                files.Save(picture, file);
            }
            return pictures[name] = picture;
        }

        async Awaitable<BuildingGeometry> PlanAsync(int version, CancellationToken token)
        {
            if (!plans.TryGetValue(version, out var known))
                plans[version] = known = (await api.VersionAsync(plan, version, token)).Geometry;
            return known;
        }

        /// <summary>Waits for the picture before to be done. One that fails is left out, as the words beside it say the same.</summary>
        async Awaitable<T> InTurn<T>(Func<CancellationToken, Awaitable<T>> take) where T : class
        {
            var token = open.Token;
            while (isBusy)
                await Awaitable.NextFrameAsync(token);
            isBusy = true;
            try
            {
                return await take(token);
            }
            catch (PlanApiException)
            {
                return null;
            }
            finally
            {
                isBusy = false;
            }
        }
    }
}
