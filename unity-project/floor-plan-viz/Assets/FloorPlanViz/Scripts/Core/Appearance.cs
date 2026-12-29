using System;

namespace FloorPlanViz
{
    /// <summary>What someone has asked for: a look of their own choice, or whichever the device has.</summary>
    public enum AppearanceChoice
    {
        Automatic,
        Light,
        Dark,
    }

    /// <summary>Whether the app is in its light or its dark look now, for anything that is drawn differently in the two.</summary>
    public static class Appearance
    {
        static bool isDark;

        public static event Action Changed;

        public static bool IsDark
        {
            get => isDark;
            set
            {
                if (isDark == value)
                    return;
                isDark = value;
                Changed?.Invoke();
            }
        }
    }
}
