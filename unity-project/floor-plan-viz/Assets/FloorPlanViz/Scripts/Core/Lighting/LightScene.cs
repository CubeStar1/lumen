using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;

namespace FloorPlanViz.Lighting
{
    /// <summary>A solid block standing on a level, turned about the vertical axis.</summary>
    public struct LightBox
    {
        public float3 Centre;
        public float3 Half;

        /// <summary>Unit direction of the block's local x axis in plan coordinates.</summary>
        public float2 Axis;

        public float3 Albedo;
    }

    public struct LightLamp
    {
        public float3 Position;
        public float3 Power;
    }

    /// <summary>The light arriving from outside a level, in the units of Unity's light intensities.</summary>
    public struct LightSky
    {
        public float3 Zenith;
        public float3 Horizon;
        public float3 Ground;
        public float3 SunDirection;
        public float3 Sun;

        /// <summary>Radiance seen along a direction that leaves the building.</summary>
        public float3 Radiance(float3 direction) =>
            direction.y > 0f ? math.lerp(Horizon, Zenith, math.sqrt(direction.y)) : Ground;
    }

    /// <summary>What a level looks like to the light tracer: blocks, a floor and ceiling given on a coarse grid, and lamps.</summary>
    public sealed class LightSceneDescription
    {
        public readonly List<LightBox> Boxes = new();
        public readonly List<LightLamp> Lamps = new();

        public float2 Min;
        public float2 Max;
        public float Height;
        public LightSky Sky;

        /// <summary>The floor's colour at a plan point, or null where there is no floor.</summary>
        public Func<float2, float3?> FloorAlbedo;

        /// <summary>Whether a ceiling covers a plan point.</summary>
        public Func<float2, bool> HasCeiling;
    }

    /// <summary>The description flattened for Burst, with the blocks sorted into cells so a ray only tests those near its path.</summary>
    public struct LightScene : IDisposable
    {
        public const float CellSize = 1f;

        const float FloorCell = 0.25f;
        const float CeilingAlbedo = 0.82f;
        const float Nudge = 0.004f;

        public float2 Min;
        public int2 Cells;
        public float Height;
        public LightSky Sky;

        [ReadOnly] public NativeArray<LightBox> Boxes;
        [ReadOnly] public NativeArray<LightLamp> Lamps;
        [ReadOnly] NativeArray<int2> cellRanges;
        [ReadOnly] NativeArray<int> cellBoxes;

        /// <summary>Floor colour, with w set where there is a ceiling. A negative red means no floor.</summary>
        [ReadOnly] NativeArray<float4> surfaces;

        int2 surfaceCells;

        public static LightScene Create(LightSceneDescription source, Allocator allocator)
        {
            var scene = new LightScene
            {
                Min = source.Min,
                Height = source.Height,
                Sky = source.Sky,
                Cells = math.max(1, (int2)math.ceil((source.Max - source.Min) / CellSize)),
                surfaceCells = math.max(1, (int2)math.ceil((source.Max - source.Min) / FloorCell)),
                Boxes = new NativeArray<LightBox>(source.Boxes.ToArray(), allocator),
                Lamps = new NativeArray<LightLamp>(source.Lamps.ToArray(), allocator),
            };
            scene.FillCells(source, allocator);
            scene.FillSurfaces(source, allocator);
            return scene;
        }

        void FillCells(LightSceneDescription source, Allocator allocator)
        {
            var lists = new List<int>[Cells.x * Cells.y];
            for (var i = 0; i < source.Boxes.Count; i++)
            {
                var box = source.Boxes[i];
                var extent = math.abs(box.Axis) * box.Half.x + math.abs(box.Axis.yx) * box.Half.z;
                var from = math.clamp((int2)math.floor((box.Centre.xz - extent - Min) / CellSize), 0, Cells - 1);
                var to = math.clamp((int2)math.floor((box.Centre.xz + extent - Min) / CellSize), 0, Cells - 1);
                for (var y = from.y; y <= to.y; y++)
                for (var x = from.x; x <= to.x; x++)
                    (lists[y * Cells.x + x] ??= new List<int>()).Add(i);
            }

            cellRanges = new NativeArray<int2>(lists.Length, allocator);
            var items = new List<int>();
            for (var i = 0; i < lists.Length; i++)
            {
                cellRanges[i] = new int2(items.Count, items.Count + (lists[i]?.Count ?? 0));
                if (lists[i] != null)
                    items.AddRange(lists[i]);
            }
            cellBoxes = new NativeArray<int>(items.ToArray(), allocator);
        }

        void FillSurfaces(LightSceneDescription source, Allocator allocator)
        {
            surfaces = new NativeArray<float4>(surfaceCells.x * surfaceCells.y, allocator);
            for (var y = 0; y < surfaceCells.y; y++)
            for (var x = 0; x < surfaceCells.x; x++)
            {
                var point = Min + (new float2(x, y) + 0.5f) * FloorCell;
                surfaces[y * surfaceCells.x + x] = new float4(source.FloorAlbedo(point) ?? -1f, source.HasCeiling(point) ? 1f : 0f);
            }
        }

        public struct Hit
        {
            public float Distance;
            public float3 Position;
            public float3 Normal;
            public float3 Albedo;
        }

        /// <summary>Finds the first surface along a ray. Returns false when the ray escapes to the sky or the ground outside.</summary>
        public readonly bool Trace(float3 origin, float3 direction, float reach, out Hit hit)
        {
            hit = new Hit { Distance = reach };
            var found = TraceSlabs(origin, direction, ref hit);
            found |= TraceBoxes(origin, direction, ref hit);
            hit.Position = origin + direction * hit.Distance + hit.Normal * Nudge;
            return found;
        }

        public readonly bool IsBlocked(float3 origin, float3 direction, float reach) => Trace(origin, direction, reach, out _);

        public readonly bool IsInsideBox(float3 point)
        {
            var cell = (int2)math.floor((point.xz - Min) / CellSize);
            if (math.any(cell < 0) || math.any(cell >= Cells))
                return false;
            var range = cellRanges[cell.y * Cells.x + cell.x];
            for (var i = range.x; i < range.y; i++)
            {
                var box = Boxes[cellBoxes[i]];
                if (math.all(math.abs(ToLocal(box, point - box.Centre)) < box.Half))
                    return true;
            }
            return false;
        }

        readonly bool TraceSlabs(float3 origin, float3 direction, ref Hit hit)
        {
            var up = direction.y > 0f;
            var distance = ((up ? Height : 0f) - origin.y) / direction.y;
            if (!(distance > 0f) || distance >= hit.Distance)
                return false;
            var surface = Surface((origin + direction * distance).xz);
            if (up ? surface.w < 0.5f : surface.x < 0f)
                return false;
            hit.Distance = distance;
            hit.Normal = new float3(0f, up ? -1f : 1f, 0f);
            hit.Albedo = up ? CeilingAlbedo : surface.xyz;
            return true;
        }

        readonly float4 Surface(float2 point)
        {
            var cell = (int2)math.floor((point - Min) / FloorCell);
            return math.any(cell < 0) || math.any(cell >= surfaceCells) ? new float4(-1f, -1f, -1f, 0f) : surfaces[cell.y * surfaceCells.x + cell.x];
        }

        /// <summary>Walks the grid cells under the ray in order, stopping at the first cell whose nearest hit lies within it.</summary>
        readonly bool TraceBoxes(float3 origin, float3 direction, ref Hit hit)
        {
            var flat = direction.xz;
            flat = math.select(flat, 1e-6f, math.abs(flat) < 1e-6f);
            var inverse = 1f / flat;
            var low = (Min - origin.xz) * inverse;
            var high = (Min + (float2)Cells * CellSize - origin.xz) * inverse;
            var enter = math.max(0f, math.cmax(math.min(low, high)));
            var leave = math.min(hit.Distance, math.cmin(math.max(low, high)));
            if (enter > leave)
                return false;

            var start = (origin.xz + flat * enter - Min) / CellSize;
            var cell = math.clamp((int2)math.floor(start), 0, Cells - 1);
            var step = (int2)math.sign(flat);
            var delta = math.abs(CellSize * inverse);
            var next = (Min + ((float2)cell + math.max(step, 0)) * CellSize - origin.xz) * inverse;
            var found = false;
            while (true)
            {
                var range = cellRanges[cell.y * Cells.x + cell.x];
                for (var i = range.x; i < range.y; i++)
                    found |= IntersectBox(Boxes[cellBoxes[i]], origin, direction, ref hit);

                var exit = math.cmin(next);
                if (exit >= hit.Distance || exit >= leave)
                    return found;
                if (next.x < next.y)
                {
                    cell.x += step.x;
                    next.x += delta.x;
                }
                else
                {
                    cell.y += step.y;
                    next.y += delta.y;
                }
                if (math.any(cell < 0) || math.any(cell >= Cells))
                    return found;
            }
        }

        static bool IntersectBox(in LightBox box, float3 origin, float3 direction, ref Hit hit)
        {
            var from = ToLocal(box, origin - box.Centre);
            var along = ToLocal(box, direction);
            along = math.select(along, 1e-6f, math.abs(along) < 1e-6f);
            var inverse = 1f / along;
            var a = (-box.Half - from) * inverse;
            var b = (box.Half - from) * inverse;
            var near = math.min(a, b);
            var entry = math.cmax(near);
            if (entry <= 0f || entry >= hit.Distance || entry > math.cmin(math.max(a, b)))
                return false;

            var axis = math.select(0f, 1f, near >= entry);
            var local = -math.sign(along) * axis;
            hit.Distance = entry;
            hit.Normal = math.normalize(FromLocal(box, local));
            hit.Albedo = box.Albedo;
            return true;
        }

        static float3 ToLocal(in LightBox box, float3 v) =>
            new(math.dot(v.xz, box.Axis), v.y, math.dot(v.xz, new float2(-box.Axis.y, box.Axis.x)));

        static float3 FromLocal(in LightBox box, float3 v)
        {
            var flat = box.Axis * v.x + new float2(-box.Axis.y, box.Axis.x) * v.z;
            return new float3(flat.x, v.y, flat.y);
        }

        public void Dispose()
        {
            Boxes.Dispose();
            Lamps.Dispose();
            cellRanges.Dispose();
            cellBoxes.Dispose();
            surfaces.Dispose();
        }
    }
}
