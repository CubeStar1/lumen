using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Models a level's furniture, merged into one mesh per material so a furnished level costs only a few draw calls.</summary>
    public static class FurnitureMeshBuilder
    {
        /// <summary>The height of a media unit, below the television.</summary>
        public const float TvUnitTop = 0.45f;

        /// <summary><paramref name="hasModel"/> picks out pieces drawn by a scanned model, which only need what stands on them.</summary>
        public static IReadOnlyDictionary<FurnitureSlot, MeshData> Build(IReadOnlyList<FixtureData> fixtures, Func<FixtureData, bool> hasModel = null)
        {
            var canvas = new FurnitureCanvas();
            foreach (var fixture in fixtures)
            {
                canvas.MoveTo(fixture.Position.ToWorld(), Rotation(fixture));
                if (hasModel?.Invoke(fixture) == true)
                    DrawContents(canvas, fixture);
                else
                    Draw(canvas, fixture, fixtures);
            }
            return canvas.Meshes;
        }

        public static Quaternion Rotation(FixtureData fixture) =>
            Quaternion.LookRotation(new Vector3(fixture.Front.x, 0f, fixture.Front.y));

        static void DrawContents(FurnitureCanvas canvas, FixtureData fixture)
        {
            switch (fixture.Type)
            {
                case FixtureType.TvUnit: LivingRecipes.Television(canvas, fixture.Size, TvUnitTop); break;
                case FixtureType.Nightstand: BedroomRecipes.TableLamp(canvas, fixture.Size); break;
                case FixtureType.Bookshelf: LivingRecipes.ShelfBooks(canvas, fixture.Size, columns: 3, rows: 4); break;
            }
        }

        static void Draw(FurnitureCanvas canvas, FixtureData fixture, IReadOnlyList<FixtureData> all)
        {
            var size = fixture.Size;
            switch (fixture.Type)
            {
                case FixtureType.BedSingle: BedroomRecipes.Bed(canvas, size, twin: false); break;
                case FixtureType.BedDouble: BedroomRecipes.Bed(canvas, size, twin: true); break;
                case FixtureType.Wardrobe: BedroomRecipes.Wardrobe(canvas, size); break;
                case FixtureType.Nightstand: BedroomRecipes.Nightstand(canvas, size); break;
                case FixtureType.Dresser: BedroomRecipes.Dresser(canvas, size); break;
                case FixtureType.Sofa: LivingRecipes.Sofa(canvas, size); break;
                case FixtureType.Armchair: LivingRecipes.Armchair(canvas, size); break;
                case FixtureType.CoffeeTable: LivingRecipes.CoffeeTable(canvas, size); break;
                case FixtureType.TvUnit: LivingRecipes.TvUnit(canvas, size); break;
                case FixtureType.Bookshelf: LivingRecipes.Bookshelf(canvas, size); break;
                case FixtureType.Rug: LivingRecipes.Rug(canvas, size); break;
                case FixtureType.DiningTable: LivingRecipes.DiningTable(canvas, size); break;
                case FixtureType.Chair: LivingRecipes.Chair(canvas, size); break;
                case FixtureType.Desk: LivingRecipes.Desk(canvas, size); break;
                case FixtureType.OfficeChair: LivingRecipes.OfficeChair(canvas, size); break;
                case FixtureType.KitchenCounter: KitchenRecipes.Counter(canvas, size, SinksIn(fixture, all)); break;
                case FixtureType.KitchenIsland: KitchenRecipes.Counter(canvas, size, SinksIn(fixture, all), island: true); break;
                case FixtureType.Fridge: KitchenRecipes.Fridge(canvas, size); break;
                case FixtureType.WashingMachine: KitchenRecipes.WashingMachine(canvas, size); break;
                case FixtureType.Toilet: BathroomRecipes.Toilet(canvas, size); break;
                case FixtureType.Washbasin: BathroomRecipes.Washbasin(canvas, size); break;
                case FixtureType.Bathtub: BathroomRecipes.Bathtub(canvas, size); break;
                case FixtureType.Shower: BathroomRecipes.Shower(canvas, size); break;
                case FixtureType.Car: OutdoorRecipes.Car(canvas, size); break;
                case FixtureType.Plant: OutdoorRecipes.Plant(canvas, size); break;
                case FixtureType.Sink when HostOf(fixture, all) is { } host: KitchenRecipes.InsetSink(canvas, size, host.Height); break;
                case FixtureType.Sink: KitchenRecipes.SinkUnit(canvas, size); break;
                case FixtureType.Stove when HostOf(fixture, all) is { } host: KitchenRecipes.InsetHob(canvas, size, host.Height); break;
                case FixtureType.Stove: KitchenRecipes.Cooker(canvas, size); break;
                default: OutdoorRecipes.Unknown(canvas, size); break;
            }
        }

        /// <summary>The counter a sink or hob is set into, if any.</summary>
        public static FixtureData HostOf(FixtureData inset, IEnumerable<FixtureData> all) =>
            all.FirstOrDefault(f => f.Type.IsCounter() && f.Contains(inset.Position.ToVector2()));

        static Rect[] SinksIn(FixtureData counter, IReadOnlyList<FixtureData> all) =>
            all.Where(f => f.Type == FixtureType.Sink && HostOf(f, all) == counter)
                .Select(sink => KitchenRecipes.SinkHole(counter.ToLocal(sink.Position.ToVector2()), sink.Width, sink.Depth))
                .ToArray();
    }
}
