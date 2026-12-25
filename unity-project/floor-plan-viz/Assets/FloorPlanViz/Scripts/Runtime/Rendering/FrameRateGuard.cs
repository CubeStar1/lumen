using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Rendering
{
    /// <summary>Holds the display's frame rate by drawing the 3D scene at a lower resolution when frames run late, and restoring it when there is time to spare. The interface always stays sharp.</summary>
    public sealed class FrameRateGuard : MonoBehaviour
    {
        const float Lowest = 0.65f;
        const float Step = 0.07f;
        const float WindowSeconds = 0.6f;
        const float LateFactor = 1.22f;
        const float SpareFactor = 1.06f;
        const int CalmWindows = 5;

        float scale = 1f;
        float elapsed;
        int frames;
        int calm;

        void OnEnable() => Apply(1f);

        void OnDisable() => Apply(1f);

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed < WindowSeconds)
                return;
            var target = 1f / Mathf.Max(30, Application.targetFrameRate);
            var average = elapsed / frames;
            (elapsed, frames) = (0f, 0);

            if (average > target * LateFactor)
            {
                calm = 0;
                Apply(Mathf.Max(Lowest, scale - Step));
            }
            else if (average < target * SpareFactor && scale < 1f && ++calm >= CalmWindows)
            {
                calm = 0;
                Apply(Mathf.Min(1f, scale + Step));
            }
        }

        void Apply(float value)
        {
            scale = value;
            if (Application.isMobilePlatform && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                pipeline.renderScale = value;
        }
    }
}
