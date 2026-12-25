#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FloorPlanViz.Sensors
{
    /// <summary>The device's compass: the bearing of the edge that is up on the screen. The Input System has none on iOS, so it comes from a small plugin.</summary>
    public static class CompassSensor
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        static extern bool LumenCompassAvailable();

        [DllImport("__Internal")]
        static extern void LumenCompassStart();

        [DllImport("__Internal")]
        static extern void LumenCompassStop();

        [DllImport("__Internal")]
        static extern void LumenCompassRead(out float heading, out float accuracy);

        public static bool IsAvailable => LumenCompassAvailable();

        public static void Start() => LumenCompassStart();

        public static void Stop() => LumenCompassStop();

        static (float heading, float accuracy) Read()
        {
            LumenCompassRead(out var heading, out var accuracy);
            return (heading, accuracy);
        }
#else
        /// <summary>A heading and its accuracy to stand in for a compass where there is none, such as in the Editor.</summary>
        public static (float heading, float accuracy)? Simulated { get; set; }

        public static bool IsAvailable => Simulated != null;

        public static void Start()
        {
        }

        public static void Stop()
        {
        }

        static (float heading, float accuracy) Read() => Simulated ?? (0f, -1f);
#endif

        /// <summary>The latest reading and how far off it may be, in degrees. False while there is none to go by.</summary>
        public static bool TryRead(out float heading, out float accuracy)
        {
            (heading, accuracy) = Read();
            return accuracy >= 0f;
        }
    }
}
