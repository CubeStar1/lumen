using FloorPlanViz.Sensors;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Remembers which look was asked for, and has the app follow the device's if none was.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class AppearanceKeeper : MonoBehaviour
    {
        const string ChoiceKey = "FloorPlanViz.Appearance";
        const float LookSeconds = 1f;

        float lookAt;

        public AppearanceChoice Choice
        {
            get => (AppearanceChoice)PlayerPrefs.GetInt(ChoiceKey, (int)AppearanceChoice.Automatic);
            set
            {
                PlayerPrefs.SetInt(ChoiceKey, (int)value);
                PlayerPrefs.Save();
                SystemAppearance.Use(value);
                Apply();
            }
        }

        void Awake()
        {
            SystemAppearance.Use(Choice);
            Apply();
        }

        void OnEnable() => Appearance.Changed += Redraw;

        void OnDisable() => Appearance.Changed -= Redraw;

        void Update()
        {
            if (Time.unscaledTime < lookAt)
                return;
            lookAt = Time.unscaledTime + LookSeconds;
            Apply();
        }

        void Apply() => Appearance.IsDark = Choice == AppearanceChoice.Automatic ? SystemAppearance.IsDark : Choice == AppearanceChoice.Dark;

        /// <summary>Has shapes that choose their colours as they are drawn do so again.</summary>
        static void Redraw()
        {
            foreach (var graphic in FindObjectsByType<Graphic>())
                graphic.SetVerticesDirty();
        }
    }
}
