using FloorPlanViz.UI;
using NUnit.Framework;
using Mathf = UnityEngine.Mathf;

namespace FloorPlanViz.Tests
{
    public sealed class MotionTests
    {
        static float Run(int framesPerSecond, float seconds, float push)
        {
            var (value, speed) = (0f, push);
            for (var i = 0; i < Mathf.RoundToInt(framesPerSecond * seconds); i++)
                value = Motion.Spring(value, 100f, ref speed, 0.4f, 1f / framesPerSecond);
            return value;
        }

        [Test]
        public void SpringsMoveTheSameAtAnyFrameRate()
        {
            Assert.AreEqual(Run(30, 0.2f, 300f), Run(120, 0.2f, 300f), 0.05f);
            Assert.AreEqual(100f, Run(60, 1.5f, 0f), 0.01f);
        }

        [Test]
        public void SpringsAtRestNeverOvershoot()
        {
            var (value, speed) = (0f, 0f);
            for (var i = 0; i < 200; i++)
            {
                value = Motion.Spring(value, 100f, ref speed, 0.4f, 1f / 60f);
                Assert.LessOrEqual(value, 100.0001f);
            }
        }
    }
}
