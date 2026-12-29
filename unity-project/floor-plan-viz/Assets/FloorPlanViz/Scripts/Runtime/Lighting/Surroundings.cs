using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Lighting
{
    /// <summary>
    /// The scene around a model: an even studio light for a model on a table, the sun at a time of day to see where it falls, or a sunny
    /// garden with the sun, sky and lawn lined up with the plan for standing inside it.
    /// </summary>
    public sealed class Surroundings : MonoBehaviour
    {
        const float LawnDrop = 0.03f;
        const float IndoorShadowDistance = 24f;
        const float TabletopShadowDistance = 6f;
        const float RoomShadowDistance = 12f;

        /// <summary>The sun is held at least this many degrees up, as shadows would stretch without end below.</summary>
        const float LowestSun = 4f;

        /// <summary>Close to the walls, so no light leaks in where they meet the ceiling of a small model.</summary>
        const float SunBias = 0f;
        const float SunNormalBias = 0.02f;

        const float SunShadowDistance = 5f;

        static readonly int TintId = Shader.PropertyToID("_PlanLightTint");
        static readonly int ShadeId = Shader.PropertyToID("_GroundShadeFade");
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
        float studioBias;
        float studioNormalBias;
        bool isSunlit;
        bool isInRoom;
        Color estimate = Color.white;

        /// <summary>Whether the garden is showing, so estimates of the real room's light no longer apply.</summary>
        public bool IsGarden { get; private set; }

        void Awake()
        {
            studioRotation = sun.transform.rotation;
            studioIntensity = sun.intensity;
            studioColour = sun.color;
            studioUsesTemperature = sun.useColorTemperature;
            studioBias = sun.shadowBias;
            studioNormalBias = sun.shadowNormalBias;
            ShowStudio();
        }

        /// <summary>Brightness and colour of the real room, to fit a model on a table into it.</summary>
        public Color Estimate
        {
            set
            {
                estimate = value;
                if (isInRoom && !IsGarden && !isSunlit)
                    ApplyStudioLight();
            }
        }

        public void ShowStudio()
        {
            IsGarden = isSunlit = isInRoom = false;
            lawn.gameObject.SetActive(false);
            grading.enabled = false;
            sun.transform.rotation = studioRotation;
            sun.useColorTemperature = studioUsesTemperature;
            SetBias(studioBias, studioNormalBias);
            SetShadowDistance(TabletopShadowDistance);
            Shader.SetGlobalFloat(ShadeId, 0f);
            ApplyStudioLight();
        }

        /// <summary>Lights a model on a table by the light of the room around it, real or virtual.</summary>
        public void ShowRoom()
        {
            ShowStudio();
            isInRoom = true;
            ApplyStudioLight();
            if (VirtualRoom.Current is not { } room)
                return;
            isSunlit = true;
            ShineFrom(room.Sun * Vector3.back);
            sun.useColorTemperature = false;
            sun.color = room.SunColour;
            sun.intensity = room.SunPower;
            SetShadowDistance(RoomShadowDistance);
            Shader.SetGlobalVector(TintId, Vector4.one);
        }

        public void ShowGarden(Transform model, PlanLight light)
        {
            (IsGarden, isSunlit) = (true, false);
            SetBias(studioBias, studioNormalBias);
            var towardsSun = model.rotation * light.TowardsSun;
            ShineFrom(towardsSun);
            sun.useColorTemperature = false;
            sun.color = light.SunColour / light.SunColour.maxColorComponent;
            sun.intensity = light.SunColour.maxColorComponent;

            lawn.gameObject.SetActive(true);
            lawn.SetPositionAndRotation(model.position + Vector3.down * LawnDrop, model.rotation);
            grading.enabled = true;
            SetShadowDistance(IndoorShadowDistance);
            Shader.SetGlobalVector(TintId, new Vector4(1f, 1f, 1f, 0f));
        }

        /// <summary>Lights the model by the sun where it stands over it.</summary>
        /// <param name="way">The direction the sun is in, on the plan.</param>
        public void ShowDaylight(Transform model, Vector2 way, float altitude)
        {
            isSunlit = true;
            var mood = SunMood.At(altitude);
            var up = Mathf.Max(altitude, LowestSun) * Mathf.Deg2Rad;
            var towardsSun = new Vector3(way.x * Mathf.Cos(up), Mathf.Sin(up), way.y * Mathf.Cos(up));
            sun.transform.rotation = Quaternion.LookRotation(-(model.rotation * towardsSun));
            sun.useColorTemperature = false;
            sun.color = mood.Sun;
            sun.intensity = mood.Power;
            SetBias(SunBias, SunNormalBias);
            SetShadowDistance(SunShadowDistance);
            Shader.SetGlobalVector(TintId, new Vector4(mood.Sky.r, mood.Sky.g, mood.Sky.b, 1f));
            Shader.SetGlobalFloat(ShadeId, 1f - Mathf.Clamp01(altitude / LowestSun));
        }

        /// <summary>Points the sun, and turns the sky so that its own sun is in the same place.</summary>
        void ShineFrom(Vector3 towardsSun)
        {
            sun.transform.rotation = Quaternion.LookRotation(-towardsSun);
            sky.SetFloat(RotationId, Mathf.Repeat(skySunHeading - Mathf.Atan2(towardsSun.x, towardsSun.z) * Mathf.Rad2Deg, 360f));
        }

        void SetBias(float bias, float normalBias) => (sun.shadowBias, sun.shadowNormalBias) = (bias, normalBias);

        void ApplyStudioLight()
        {
            var light = isInRoom ? estimate : Color.white;
            sun.color = studioColour * light;
            sun.intensity = studioIntensity;
            Shader.SetGlobalVector(TintId, new Vector4(light.r, light.g, light.b, 1f));
        }

        static void SetShadowDistance(float distance)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                pipeline.shadowDistance = distance;
        }
    }
}
