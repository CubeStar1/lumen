using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace FloorPlanViz.Lighting
{
    /// <summary>A grid of points that light is gathered at, evenly spread over a level.</summary>
    public readonly struct ProbeGrid
    {
        /// <summary>The same for every level, so a building's levels stack into one texture.</summary>
        public const int Layers = 8;

        const float TargetSpacing = 0.25f;
        const int MaxProbes = 45000;

        public readonly float2 Min;
        public readonly float2 Extent;
        public readonly float Height;
        public readonly int3 Size;

        public ProbeGrid(float2 min, float2 extent, float height)
        {
            Min = min;
            Extent = extent;
            Height = height;
            var spacing = math.max(TargetSpacing, math.sqrt(extent.x * extent.y * Layers / MaxProbes));
            var flat = math.max(2, (int2)math.ceil(extent / spacing));
            Size = new int3(flat.x, Layers, flat.y);
        }

        public int Count => Size.x * Size.y * Size.z;
        public float3 Spacing => new float3(Extent.x, Height, Extent.y) / Size;

        public int Index(int3 cell) => cell.x + Size.x * (cell.y + Size.y * cell.z);

        public int3 Cell(int index) => new(index % Size.x, index / Size.x % Size.y, index / (Size.x * Size.y));

        public float3 Position(int3 cell) => new float3(Min.x, 0f, Min.y) + ((float3)cell + 0.5f) * Spacing;

        /// <summary>A plan position in grid units, held to the outermost probes.</summary>
        public float3 Coordinate(float3 position) =>
            math.clamp((position - new float3(Min.x, 0f, Min.y)) / Spacing - 0.5f, 0f, Size - 1);
    }

    /// <summary>The light around a point: its average colour, the direction most of it comes from, and how much open sky is in view.</summary>
    public struct Probe
    {
        public float4 Colour;
        public float4 Direction;

        public float Openness
        {
            readonly get => Colour.w;
            set => Colour.w = value;
        }

        /// <summary>Light received by a surface facing <paramref name="normal"/>, ready to multiply by its colour.</summary>
        public readonly float3 Irradiance(float3 normal) => Colour.xyz * math.max(0.08f, 1f + math.dot(Direction.xyz, normal));
    }

    /// <summary>
    /// Traces light through a level. Each pass gathers one more bounce at every probe, reading the last pass's probes for the light on whatever its rays hit.
    /// Direct sunlight is left out, because the scene's own light and shadows draw it.
    /// </summary>
    public sealed class LightBake : IDisposable
    {
        static readonly int[] RaysPerPass = { 48, 48, 96 };

        readonly LightScene scene;
        NativeArray<Probe> front;
        NativeArray<Probe> back;
        JobHandle handle;

        public ProbeGrid Grid { get; }

        public bool IsDone => handle.IsCompleted;

        public LightBake(LightSceneDescription description)
        {
            Grid = new ProbeGrid(description.Min, description.Max - description.Min, description.Height);
            scene = LightScene.Create(description, Allocator.Persistent);
            front = new NativeArray<Probe>(Grid.Count, Allocator.Persistent);
            back = new NativeArray<Probe>(Grid.Count, Allocator.Persistent);
            foreach (var rays in RaysPerPass)
            {
                (front, back) = (back, front);
                handle = new GatherJob { Scene = scene, Grid = Grid, Rays = rays, Previous = back, Result = front }.Schedule(Grid.Count, 64, handle);
                handle = new FillJob { Grid = Grid, Probes = front }.Schedule(handle);
            }
            JobHandle.ScheduleBatchedJobs();
        }

        /// <summary>Waits for the bake to finish and returns its probes, which live as long as this object.</summary>
        public NativeArray<Probe> Complete()
        {
            handle.Complete();
            return front;
        }

        public void Dispose()
        {
            handle.Complete();
            scene.Dispose();
            front.Dispose();
            back.Dispose();
        }

        [BurstCompile(FloatPrecision.Low, FloatMode.Fast)]
        struct GatherJob : IJobParallelFor
        {
            const float Reach = 60f;
            const float LampShadowMargin = 0.12f;

            [ReadOnly] public LightScene Scene;
            [ReadOnly] public NativeArray<Probe> Previous;
            [WriteOnly] public NativeArray<Probe> Result;
            public ProbeGrid Grid;
            public int Rays;

            public void Execute(int index)
            {
                var position = Grid.Position(Grid.Cell(index));
                if (Scene.IsInsideBox(position))
                {
                    Result[index] = new Probe { Colour = new float4(0f, 0f, 0f, -1f) };
                    return;
                }

                var colour = float3.zero;
                var direction = float3.zero;
                var open = 0f;
                var turn = Random.CreateFromIndex((uint)index).NextFloat() * 2f * math.PI;
                for (var i = 0; i < Rays; i++)
                {
                    var ray = Spiral(i, Rays, turn);
                    var isHit = Scene.Trace(position, ray, Reach, out var hit);
                    var radiance = isHit ? Reflected(hit) : Scene.Sky.Radiance(ray);
                    colour += radiance;
                    direction += ray * Luminance(radiance);
                    if (!isHit && ray.y > 0f)
                        open += 1f;
                }
                colour /= Rays;
                direction /= Rays;
                AddLamps(position, ref colour, ref direction);

                Result[index] = new Probe
                {
                    Colour = new float4(colour, math.saturate(open * 2f / Rays)),
                    Direction = new float4(direction * 2f / math.max(Luminance(colour), 1e-4f), 0f),
                };
            }

            float3 Reflected(in LightScene.Hit hit)
            {
                var light = Sample(hit.Position + hit.Normal * Grid.Spacing).Irradiance(hit.Normal);
                var facing = math.dot(hit.Normal, Scene.Sky.SunDirection);
                if (facing > 0f && !Scene.IsBlocked(hit.Position, Scene.Sky.SunDirection, Reach))
                    light += Scene.Sky.Sun * facing;
                return hit.Albedo * light;
            }

            void AddLamps(float3 position, ref float3 colour, ref float3 direction)
            {
                for (var i = 0; i < Scene.Lamps.Length; i++)
                {
                    var lamp = Scene.Lamps[i];
                    var towards = lamp.Position - position;
                    var distance = math.length(towards);
                    towards /= distance;
                    if (Scene.IsBlocked(position, towards, distance - LampShadowMargin))
                        continue;
                    var spread = 0.2f + 0.8f * math.max(0f, towards.y);
                    var radiance = lamp.Power * (spread / (distance * distance + 0.15f));
                    colour += radiance;
                    direction += towards * Luminance(radiance);
                }
            }

            Probe Sample(float3 position)
            {
                var at = Grid.Coordinate(position);
                var low = (int3)math.floor(at);
                var high = math.min(low + 1, Grid.Size - 1);
                var part = at - low;
                var result = new Probe();
                for (var corner = 0; corner < 8; corner++)
                {
                    var pick = new bool3((corner & 1) != 0, (corner & 2) != 0, (corner & 4) != 0);
                    var weights = math.select(1f - part, part, pick);
                    var probe = Previous[Grid.Index(math.select(low, high, pick))];
                    var weight = weights.x * weights.y * weights.z;
                    result.Colour += probe.Colour * weight;
                    result.Direction += probe.Direction * weight;
                }
                return result;
            }

            static float3 Spiral(int index, int count, float turn)
            {
                const float golden = 2.39996323f;
                var y = 1f - (index + 0.5f) * 2f / count;
                var radius = math.sqrt(1f - y * y);
                math.sincos(index * golden + turn, out var sin, out var cos);
                return new float3(cos * radius, y, sin * radius);
            }

            static float Luminance(float3 colour) => math.dot(colour, new float3(0.2126f, 0.7152f, 0.0722f));
        }

        /// <summary>Gives probes buried in walls and furniture the average light of their neighbours, so nothing dark bleeds onto nearby surfaces.</summary>
        [BurstCompile(FloatPrecision.Low, FloatMode.Fast)]
        struct FillJob : IJob
        {
            const int Rounds = 4;

            public ProbeGrid Grid;
            [NativeDisableContainerSafetyRestriction] public NativeArray<Probe> Probes;

            public void Execute()
            {
                var filled = new NativeList<int>(Allocator.Temp);
                var values = new NativeList<Probe>(Allocator.Temp);
                for (var round = 0; round < Rounds; round++)
                {
                    filled.Clear();
                    values.Clear();
                    for (var i = 0; i < Probes.Length; i++)
                    {
                        if (Probes[i].Openness < 0f && Average(Grid.Cell(i), out var probe))
                        {
                            filled.Add(i);
                            values.Add(probe);
                        }
                    }
                    for (var i = 0; i < filled.Length; i++)
                        Probes[filled[i]] = values[i];
                }
                for (var i = 0; i < Probes.Length; i++)
                {
                    if (Probes[i].Openness < 0f)
                        Probes[i] = default;
                }
            }

            bool Average(int3 cell, out Probe average)
            {
                average = default;
                var count = 0;
                for (var axis = 0; axis < 3; axis++)
                for (var side = -1; side <= 1; side += 2)
                {
                    var neighbour = cell;
                    neighbour[axis] += side;
                    if (neighbour[axis] < 0 || neighbour[axis] >= Grid.Size[axis])
                        continue;
                    var probe = Probes[Grid.Index(neighbour)];
                    if (probe.Openness < 0f)
                        continue;
                    average.Colour += probe.Colour;
                    average.Direction += probe.Direction;
                    count++;
                }
                if (count == 0)
                    return false;
                average.Colour /= count;
                average.Direction /= count;
                return true;
            }
        }
    }
}
