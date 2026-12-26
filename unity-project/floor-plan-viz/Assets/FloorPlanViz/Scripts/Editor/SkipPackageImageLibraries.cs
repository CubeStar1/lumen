using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.ARSubsystems;
using UnityEngine.XR.ARSubsystems;

namespace FloorPlanViz.Editor
{
    /// <summary>
    /// Keeps the ARKit package's test images out of the Xcode project, where their paths exceed
    /// the 260 characters Windows allows. ARKit skips any library that already holds data for it.
    /// </summary>
    class SkipPackageImageLibraries : IPostprocessBuildWithReport
    {
        const string ARKitKey = "com.unity.xr.arkit";

        public int callbackOrder => -1;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
                return;

            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(XRReferenceImageLibrary)}", new[] { "Packages" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(path).SetDataForKey(ARKitKey, new byte[1]);
            }
        }
    }
}
