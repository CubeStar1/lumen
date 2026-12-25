using FloorPlanViz.Lighting;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace FloorPlanViz.AR
{
    /// <summary>Matches the light on the model to the brightness and colour temperature of the real room.</summary>
    [RequireComponent(typeof(Surroundings))]
    public sealed class LightEstimator : MonoBehaviour
    {
        const float NeutralLumens = 1000f;
        const float MinFactor = 0.35f;
        const float MaxFactor = 1.4f;
        const float ColourStrength = 0.6f;
        const float Smoothing = 4f;

        [SerializeField] ARCameraManager cameraManager;

        Surroundings surroundings;
        Color current = Color.white;

        void Awake() => surroundings = GetComponent<Surroundings>();

        void OnEnable() => cameraManager.frameReceived += OnFrame;

        void OnDisable() => cameraManager.frameReceived -= OnFrame;

        void OnFrame(ARCameraFrameEventArgs frame)
        {
            var estimate = frame.lightEstimation;
            var factor = estimate.averageIntensityInLumens is { } lumens ? lumens / NeutralLumens
                : estimate.averageBrightness is { } brightness ? brightness * 2f
                : 1f;
            var tint = estimate.averageColorTemperature is { } kelvin
                ? Color.Lerp(Color.white, Mathf.CorrelatedColorTemperatureToRGB(kelvin), ColourStrength)
                : Color.white;
            var target = tint * Mathf.Clamp(factor, MinFactor, MaxFactor);
            current = Color.Lerp(current, target, 1f - Mathf.Exp(-Smoothing * Time.unscaledDeltaTime));
            surroundings.Estimate = current;
        }
    }
}
