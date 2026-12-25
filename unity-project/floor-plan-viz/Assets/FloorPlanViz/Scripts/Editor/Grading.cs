using UnityEditor;
using UnityEngine.Rendering;

namespace FloorPlanViz.Editor
{
    /// <summary>Creates colour grading profiles and their settings from code.</summary>
    static class Grading
    {
        public static VolumeProfile Profile(string name)
        {
            var profile = AssetBuilder.LoadOrCreate<VolumeProfile>($"{ProjectPaths.Settings}/{name}.asset");
            EditorUtility.SetDirty(profile);
            return profile;
        }

        public static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component))
                return component;
            component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}
