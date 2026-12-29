#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FloorPlanViz.Sensors
{
    /// <summary>The device's own light or dark look, and the one that what iOS draws over the app has: the clock, the keyboard and its sheets.</summary>
    public static class SystemAppearance
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern bool LumenSystemIsDark();

        [DllImport("__Internal")]
        static extern void LumenUseAppearance(int choice);

        public static bool IsDark => LumenSystemIsDark();

        public static void Use(AppearanceChoice choice) => LumenUseAppearance((int)choice);
#else
        public static bool IsDark => false;

        public static void Use(AppearanceChoice choice)
        {
        }
#endif
    }
}
