#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace FloorPlanViz.Sharing
{
    /// <summary>The system's sheet for sending a file to someone or to another app.</summary>
    public static class ShareSheet
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void LumenShareFile(string path);

        public static bool IsAvailable => true;

        public static void Share(string path) => LumenShareFile(path);
#else
        public static bool IsAvailable => false;

        public static void Share(string path)
        {
        }
#endif
    }
}
