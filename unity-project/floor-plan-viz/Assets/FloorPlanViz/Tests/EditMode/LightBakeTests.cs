using FloorPlanViz.Lighting;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace FloorPlanViz.Tests
{
    public sealed class LightBakeTests
    {
        static readonly LightSky WhiteSky = new()
        {
            Zenith = 1f,
            Horizon = 1f,
            Ground = 0.2f,
            SunDirection = new float3(0f, 1f, 0f),
        };

        /// <summary>Two rooms of 4 by 4 metres side by side, with a solid wall between them at x = 0.</summary>
        static LightSceneDescription TwoRooms(bool ceiling)
        {
            var scene = new LightSceneDescription
            {
                Min = new float2(-5f, -3f),
                Max = new float2(5f, 3f),
                Height = 2.7f,
                Sky = WhiteSky,
                FloorAlbedo = _ => new float3(0.5f),
                HasCeiling = _ => ceiling,
            };
            void Wall(float x, float z, float halfX, float halfZ) => scene.Boxes.Add(new LightBox
            {
                Centre = new float3(x, 1.35f, z),
                Half = new float3(halfX, 1.35f, halfZ),
                Axis = new float2(1f, 0f),
                Albedo = 0.8f,
            });
            foreach (var x in new[] { -4f, 0f, 4f })
                Wall(x, 0f, 0.05f, 2.05f);
            foreach (var z in new[] { -2f, 2f })
                Wall(0f, z, 4.05f, 0.05f);
            return scene;
        }

        static float Light(LightSceneDescription scene, float3 position, float3 normal)
        {
            using var bake = new LightBake(scene);
            return math.csum(At(bake.Complete(), bake.Grid, position).Irradiance(normal)) / 3f;
        }

        static Probe At(NativeArray<Probe> probes, ProbeGrid grid, float3 position) => probes[grid.Index((int3)math.round(grid.Coordinate(position)))];

        static readonly float3 Up = new(0f, 1f, 0f);

        [Test]
        public void ASealedRoomWithNoLampIsDark() =>
            Assert.Less(Light(TwoRooms(ceiling: true), new float3(-2f, 0.3f, 0f), Up), 0.01f);

        [Test]
        public void AnOpenRoomIsBrighterInTheMiddleThanInItsCorner()
        {
            var middle = Light(TwoRooms(ceiling: false), new float3(-2f, 0.2f, 0f), Up);
            var corner = Light(TwoRooms(ceiling: false), new float3(-3.7f, 0.2f, -1.7f), Up);

            Assert.Greater(middle, 0.4f);
            Assert.Greater(middle, corner * 1.15f);
        }

        [Test]
        public void ALampLightsItsOwnRoomAndNotTheNext()
        {
            LightSceneDescription Lit()
            {
                var scene = TwoRooms(ceiling: true);
                scene.Lamps.Add(new LightLamp { Position = new float3(-2f, 2.5f, 0f), Power = 1f });
                return scene;
            }
            var lit = Light(Lit(), new float3(-2f, 0.3f, 0f), Up);

            Assert.Greater(lit, 0.15f);
            Assert.Less(Light(Lit(), new float3(0.3f, 0.3f, 0f), Up), lit * 0.02f);
        }

        [Test]
        public void RaysReportTheNearestSurface()
        {
            var scene = LightScene.Create(TwoRooms(ceiling: true), Allocator.Temp);
            try
            {
                Assert.IsTrue(scene.Trace(new float3(-2f, 1f, 0f), new float3(1f, 0f, 0f), 50f, out var wall));
                Assert.AreEqual(1.95f, wall.Distance, 1e-3f);
                Assert.AreEqual(-1f, wall.Normal.x, 1e-3f);
                Assert.IsTrue(scene.Trace(new float3(-2f, 1f, 0f), new float3(0f, -1f, 0f), 50f, out var floor));
                Assert.AreEqual(1f, floor.Distance, 1e-3f);
                Assert.IsFalse(scene.Trace(new float3(-4.5f, 1f, 2.7f), math.normalize(new float3(-1f, 0.1f, 0.2f)), 50f, out _));
            }
            finally
            {
                scene.Dispose();
            }
        }
    }
}
