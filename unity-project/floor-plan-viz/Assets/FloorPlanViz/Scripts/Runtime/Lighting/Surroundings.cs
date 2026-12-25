using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Lighting
{
    /// <summary>
    /// The scene around a model: an even studio light for a model on a table, or a sunny garden with the sun, sky and lawn lined up with
    /// the plan for standing inside it.
    /// </summary>
    public sealed class Surroundings : MonoBehaviour
    {
        const float LawnDrop = 0.03f;
        const float IndoorShadowDistance = 24f;
        const float TabletopShadowDistance = 6f;

        static readonly int TintId = Shader.PropertyToID("_PlanLightTint");
        static readonly int RotationId = Shader.PropertyToID("_Rotation");

        [SerializeField] Light sun;
        [SerializeField] Material sky;
        [SerializeField] Transform lawn;
        [SerializeField] Volume grading;

        [Tooltip("Heading of the sun in the sky image, in degrees clockwise from +z.")]
        [SerializeField] float skySunHeading;

        Quaternion studioRotation;
        float studioIntensity;
        Color studioColour;
        bool studioUsesTemperature;
        Color estimate = Color.white;

        /// <summary>Whether the garden is showing, so estimates of the real room's light no longer apply.</summary>
        public bool IsGarden { get; private set; }

        void Awake()
        {
            studioRotation = sun.transform.rotation;
            studioIntensity = sun.intensity;
            studioColour = sun.color;
            studioUsesTemperature = sun.useColorTemperature;
            ShowStudio();
        }

        /// <summary>Brightness and colour of the real room, to fit a model on a table into it.</summary>
        public Color Estimate
        {
            set
            {
                estimate = value;
                if (!IsGarden)
                    ApplyStudioLight();
            }
        }

        public void ShowStudio()
        {
            IsGarden = false;
            lawn.gameObject.SetActive(false);
            grading.enabled = false;
            sun.transform.rotation = studioRotation;
            sun.useColorTemperature = studioUsesTemperature;
            SetShadowDistance(TabletopShadowDistance);
            ApplyStudioLight();
        }

        public void ShowGarden(Transform model, PlanLight light)
        {
            IsGarden = true;
            var towardsSun = model.rotation * light.TowardsSun;
            sun.transform.rotation = Quaternion.LookRotation(-towardsSun);
            sun.useColorTemperature = false;
            sun.color = light.SunColour / light.SunColour.maxColorComponent;
            sun.intensity = light.SunColour.maxColorComponent;
            sky.SetFloat(RotationId, Mathf.Repeat(skySunHeading - Mathf.Atan2(towardsSun.x, towardsSun.z) * Mathf.Rad2Deg, 360f));

            lawn.gameObject.SetActive(true);
            lawn.SetPositionAndRotation(model.position + Vector3.down * LawnDrop, model.rotation);
            grading.enabled = true;
            SetShadowDistance(IndoorShadowDistance);
            Shader.SetGlobalVector(TintId, new Vector4(1f, 1f, 1f, 0f));
        }

        void ApplyStudioLight()
        {
            sun.color = studioColour * estimate;
            sun.intensity = studioIntensity;
            Shader.SetGlobalVector(TintId, new Vector4(estimate.r, estimate.g, estimate.b, 1f));
        }

        static void SetShadowDistance(float distance)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                pipeline.shadowDistance = distance;
        }
    }
}
