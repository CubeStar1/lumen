using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using Unity.Mathematics;
using UnityEngine;

namespace FloorPlanViz.Lighting
{
    /// <summary>Describes a level of a plan to the light tracer.</summary>
    public static class LevelLighting
    {
        const float Margin = 1f;
        const float TopThickness = 0.05f;
        const float LampDrop = 0.12f;
        const float PendantDrop = 1f;

        static readonly float3 WallAlbedo = new(0.78f, 0.76f, 0.73f);
        static readonly float3 LampPower = new float3(1f, 0.86f, 0.68f) * 0.42f;

        /// <summary><paramref name="enclosed"/> puts ceilings on the rooms and turns their lamps on; otherwise the level is open to the sky like a dollhouse.</summary>
        public static LightSceneDescription Describe(LevelGeometry level, PlanBounds bounds, LightSky sky, bool enclosed)
        {
            var rooms = level.Rooms.Select(r => (room: r, outline: r.Polygon.Select(p => p.ToVector2()).ToList(),
                holes: r.Holes.Select(h => h.Select(p => p.ToVector2()).ToList()).ToList())).ToList();
            RoomData RoomAt(Vector2 point) => rooms.FirstOrDefault(r =>
                PolygonTriangulator.Contains(r.outline, point) && !r.holes.Any(h => PolygonTriangulator.Contains(h, point))).room;

            var description = new LightSceneDescription
            {
                Min = (float2)bounds.Min.ToVector2() - Margin,
                Max = (float2)bounds.Max.ToVector2() + Margin,
                Height = level.Height,
                Sky = sky,
                FloorAlbedo = point => RoomAt(point) is { } room ? FloorColour(room.Type.Base()) : null,
                HasCeiling = point => enclosed && RoomAt(point) is { Outdoor: false },
            };
            foreach (var wall in level.Walls)
                AddWall(description, wall);
            foreach (var fixture in level.Fixtures)
                AddFixture(description, fixture);
            if (enclosed)
                description.Lamps.AddRange(LampPlanner.Plan(level).Select(lamp => new LightLamp
                {
                    Position = new float3(lamp.Position.x, level.Height - (lamp.Pendant ? PendantDrop : LampDrop), lamp.Position.y),
                    Power = LampPower,
                }));
            return description;
        }

        static void AddWall(LightSceneDescription description, WallData wall)
        {
            var frame = new WallFrame(wall);
            foreach (var piece in WallSlicer.Slice(wall))
            {
                description.Boxes.Add(new LightBox
                {
                    Centre = frame.Point((piece.From + piece.To - wall.Thickness) / 2f, (piece.Bottom + piece.Top) / 2f),
                    Half = new float3(piece.Length, piece.Height, wall.Thickness) / 2f,
                    Axis = frame.Direction,
                    Albedo = WallAlbedo,
                });
            }
        }

        static void AddFixture(LightSceneDescription description, FixtureData fixture)
        {
            if (fixture.Type is FixtureType.Rug or FixtureType.Plant or FixtureType.Shower or FixtureType.Sink)
                return;
            var isTable = fixture.Type is FixtureType.CoffeeTable or FixtureType.DiningTable or FixtureType.Desk;
            var solid = SolidHeight(fixture);
            var half = isTable ? TopThickness / 2f : solid / 2f;
            description.Boxes.Add(new LightBox
            {
                Centre = fixture.Position.ToWorld(solid - half),
                Half = new float3(fixture.Width / 2f, half, fixture.Depth / 2f),
                Axis = new float2(fixture.Front.y, -fixture.Front.x),
                Albedo = FixtureColour(fixture.Type),
            });
        }

        /// <summary>The height below which a piece blocks light: a bed's mattress rather than its headboard, a seat rather than its back.</summary>
        static float SolidHeight(FixtureData fixture) => fixture.Type switch
        {
            FixtureType.BedSingle or FixtureType.BedDouble => 0.55f,
            FixtureType.Sofa or FixtureType.Armchair or FixtureType.Chair or FixtureType.OfficeChair or FixtureType.TvUnit or FixtureType.Toilet => 0.45f,
            FixtureType.Nightstand => 0.5f,
            FixtureType.Desk => 0.74f,
            FixtureType.Washbasin => 0.85f,
            _ => fixture.Height,
        };

        static float3 FloorColour(RoomType type) => type switch
        {
            RoomType.Living or RoomType.Dining => new float3(0.36f, 0.23f, 0.14f),
            RoomType.Bedroom => new float3(0.42f, 0.3f, 0.2f),
            RoomType.Kitchen or RoomType.Bathroom or RoomType.Hallway => new float3(0.62f, 0.6f, 0.57f),
            RoomType.Balcony => new float3(0.25f, 0.22f, 0.2f),
            _ => new float3(0.45f, 0.45f, 0.44f),
        };

        static float3 FixtureColour(FixtureType type) => type switch
        {
            FixtureType.BedSingle or FixtureType.BedDouble => new float3(0.7f, 0.68f, 0.65f),
            FixtureType.Sofa or FixtureType.Armchair or FixtureType.OfficeChair => new float3(0.35f, 0.34f, 0.32f),
            FixtureType.Toilet or FixtureType.Washbasin or FixtureType.Bathtub or FixtureType.WashingMachine => new float3(0.8f, 0.8f, 0.8f),
            FixtureType.KitchenCounter or FixtureType.KitchenIsland or FixtureType.Fridge or FixtureType.Wardrobe => new float3(0.6f, 0.58f, 0.55f),
            FixtureType.Car => new float3(0.08f, 0.12f, 0.18f),
            _ => new float3(0.4f, 0.28f, 0.17f),
        };
    }
}
