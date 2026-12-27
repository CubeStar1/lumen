using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace FloorPlanViz.Lighting
{
    public enum LightSetting
    {
        /// <summary>Open from above under an even, neutral sky, for a model on a table.</summary>
        Dollhouse,

        /// <summary>Ceilings on, daylight at the windows and lamps lit, for standing inside.</summary>
        Interior,
    }

    /// <summary>
    /// The baked light of one plan. Bakes run on worker threads; until the first is ready the surfaces fall back to the scene's ambient light.
    /// Only one plan is lit at a time, so its textures are set for all shaders at once.
    /// </summary>
    public sealed class PlanLight : MonoBehaviour
    {
        const int MaxLevels = 8;

        static readonly int ColourId = Shader.PropertyToID("_PlanLightColour");
        static readonly int DirectionId = Shader.PropertyToID("_PlanLightDirection");
        static readonly int FromWorldId = Shader.PropertyToID("_PlanFromWorld");
        static readonly int AreaId = Shader.PropertyToID("_PlanLightArea");
        static readonly int GridId = Shader.PropertyToID("_PlanLightGrid");
        static readonly int LevelsId = Shader.PropertyToID("_PlanLevels");

        static readonly LightSky NeutralSky = new()
        {
            Zenith = new float3(0.98f, 1.02f, 1.08f),
            Horizon = new float3(0.92f, 0.92f, 0.92f),
            Ground = new float3(0.4f, 0.39f, 0.37f),
            SunDirection = new float3(0f, 1f, 0f),
            Sun = new float3(0.42f, 0.4f, 0.37f),
        };

        static PlanLight current;

        readonly Dictionary<LightSetting, Volume> volumes = new();
        readonly Vector4[] levelRows = new Vector4[MaxLevels];
        IReadOnlyList<LevelGeometry> levels;
        PlanBounds bounds;
        LightSky daylight;
        LightSetting setting;

        /// <summary>One lighting setting's bakes, one per level, and the textures they become.</summary>
        sealed class Volume
        {
            public LightBake[] Bakes;
            public ProbeGrid Grid;
            public Texture3D Colour;
            public Texture3D Direction;

            public bool IsReady => Colour != null;
        }

        /// <summary>Whether the current setting's light is baked and in use.</summary>
        public bool IsReady => volumes.TryGetValue(setting, out var volume) && volume.IsReady;

        /// <summary>Whether <see cref="Finish"/> would have nothing left to wait for.</summary>
        public bool IsBaked => volumes[setting].IsReady || volumes[setting].Bakes.All(b => b.IsDone);

        public Vector3 TowardsSun => daylight.SunDirection;

        public Color SunColour => new(daylight.Sun.x, daylight.Sun.y, daylight.Sun.z);

        public LightSetting Setting
        {
            get => setting;
            set
            {
                setting = value;
                Request(value);
                Apply();
            }
        }

        public void Initialize(BuildingGeometry geometry, IReadOnlyList<LevelGeometry> orderedLevels)
        {
            levels = orderedLevels.Take(MaxLevels).ToList();
            bounds = geometry.Bounds;
            daylight = new LightSky
            {
                Zenith = new float3(0.75f, 1.05f, 1.6f),
                Horizon = new float3(1.5f, 1.6f, 1.7f),
                Ground = new float3(0.42f, 0.46f, 0.33f),
                SunDirection = SunPlanner.Towards(geometry),
                Sun = new float3(4.4f, 3.9f, 3.2f),
            };
            Setting = LightSetting.Dollhouse;
        }

        /// <summary>Starts a bake ahead of time, so switching to it later doesn't wait.</summary>
        public void Request(LightSetting wanted)
        {
            if (levels == null || volumes.ContainsKey(wanted))
                return;
            var interior = wanted == LightSetting.Interior;
            var bakes = levels.Select(level => new LightBake(LevelLighting.Describe(level, bounds, interior ? daylight : NeutralSky, interior))).ToArray();
            volumes[wanted] = new Volume { Bakes = bakes, Grid = bakes[0].Grid };
        }

        /// <summary>Waits for the current setting's light, for when the model is about to be seen.</summary>
        public void Finish()
        {
            Upload(volumes[setting]);
            Apply();
        }

        /// <summary>Tells the shaders where each level's floor is now, after levels are spread apart or put back.</summary>
        public void SetLevelHeights(IReadOnlyList<float> heights)
        {
            for (var i = 0; i < levels.Count; i++)
                levelRows[i] = new Vector4(heights[i], levels[i].Height, 0f, 0f);
            Shader.SetGlobalVectorArray(LevelsId, levelRows);
        }

        void OnEnable()
        {
            if (levels == null)
                return;
            Shader.SetGlobalVectorArray(LevelsId, levelRows);
            Apply();
        }

        void Update()
        {
            foreach (var (key, volume) in volumes)
            {
                if (volume.IsReady || !volume.Bakes.All(b => b.IsDone))
                    continue;
                Upload(volume);
                if (key == setting && current == this)
                    Apply();
            }
        }

        void LateUpdate()
        {
            if (current == this)
                Shader.SetGlobalMatrix(FromWorldId, transform.worldToLocalMatrix);
        }

        void Apply()
        {
            current = this;
            Shader.SetGlobalMatrix(FromWorldId, transform.worldToLocalMatrix);
            if (!volumes.TryGetValue(setting, out var volume) || !volume.IsReady)
            {
                Shader.SetGlobalVector(GridId, Vector4.zero);
                return;
            }
            Shader.SetGlobalTexture(ColourId, volume.Colour);
            Shader.SetGlobalTexture(DirectionId, volume.Direction);
            Shader.SetGlobalVector(AreaId, new Vector4(volume.Grid.Min.x, volume.Grid.Min.y, volume.Grid.Extent.x, volume.Grid.Extent.y));
            Shader.SetGlobalVector(GridId, new Vector4(volume.Grid.Size.x, volume.Grid.Size.y, volume.Grid.Size.z, levels.Count));
        }

        void Upload(Volume volume)
        {
            if (volume.IsReady)
                return;
            var size = volume.Grid.Size;
            var stacked = size.y * levels.Count;
            var count = size.x * stacked * size.z;
            using var colours = new NativeArray<half4>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            using var directions = new NativeArray<half4>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (var level = 0; level < volume.Bakes.Length; level++)
            {
                Pack(volume.Bakes[level].Complete(), volume.Grid, level, stacked, colours, directions);
                volume.Bakes[level].Dispose();
            }
            volume.Bakes = null;
            volume.Colour = Texture("Plan light", size.x, stacked, size.z, colours);
            volume.Direction = Texture("Plan light direction", size.x, stacked, size.z, directions);
        }

        static void Pack(NativeArray<Probe> probes, ProbeGrid grid, int level, int stacked, NativeArray<half4> colours, NativeArray<half4> directions)
        {
            for (var i = 0; i < probes.Length; i++)
            {
                var cell = grid.Cell(i);
                var target = cell.x + grid.Size.x * (cell.y + level * grid.Size.y + stacked * cell.z);
                colours[target] = (half4)probes[i].Colour;
                directions[target] = (half4)probes[i].Direction;
            }
        }

        static Texture3D Texture(string name, int width, int height, int depth, NativeArray<half4> pixels)
        {
            var texture = new Texture3D(width, height, depth, TextureFormat.RGBAHalf, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixelData(pixels, 0);
            texture.Apply(false, true);
            return texture;
        }

        void OnDestroy()
        {
            if (current == this)
                Shader.SetGlobalVector(GridId, Vector4.zero);
            foreach (var volume in volumes.Values)
            {
                foreach (var bake in volume.Bakes ?? System.Array.Empty<LightBake>())
                    bake.Dispose();
                Destroy(volume.Colour);
                Destroy(volume.Direction);
            }
        }
    }
}
