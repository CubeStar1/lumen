using FloorPlanViz.Lighting;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>Light effects drawn by the model's own surfaces: building itself up from the floor, and a band of light that sweeps it while a change is worked out.</summary>
    [RequireComponent(typeof(FloorPlanModel))]
    public sealed class ModelEffects : MonoBehaviour
    {
        const float EdgeWidth = 0.4f;
        const float EdgeGlow = 1.6f;
        const float Overshoot = 0.4f;
        const float LabelsAt = 0.72f;

        /// <summary>How much later the outside is built than the middle, in metres of height per metre. Matches REVEAL_SLOPE in PlanLight.hlsl.</summary>
        const float RevealSlope = 0.35f;

        const float ScanSeconds = 2.4f;
        const float ScanWidth = 2.2f;
        const float ScanGlow = 0.55f;

        static readonly int RevealId = Shader.PropertyToID("_PlanReveal");
        static readonly int ColourId = Shader.PropertyToID("_PlanRevealColour");
        static readonly int ScanId = Shader.PropertyToID("_PlanScan");
        static readonly Color Light = new(0.35f, 0.95f, 2.4f);

        FloorPlanModel model;
        float revealSeconds;
        float revealed = 1f;
        float scanTime;
        float scanStrength;

        public bool IsRevealing => revealed < 1f;

        /// <summary>Whether enough of the model has risen for its rooms to be named.</summary>
        public bool HasWalls => revealed > LabelsAt;

        /// <summary>Whether the sweeping band is on. It fades in and out rather than snapping.</summary>
        public bool IsScanning { get; set; }

        void Awake() => model = GetComponent<FloorPlanModel>();

        /// <summary>Raises the model out of the floor behind a glowing edge.</summary>
        public void Reveal(float seconds)
        {
            revealSeconds = seconds;
            revealed = 0f;
            Apply();
        }

        void Update()
        {
            if (!IsRevealing && !IsScanning && scanStrength <= 0f)
                return;
            if (IsRevealing)
                revealed = Mathf.Min(1f, revealed + Time.deltaTime / revealSeconds);
            scanTime += Time.deltaTime / ScanSeconds;
            scanStrength = Mathf.MoveTowards(scanStrength, IsScanning ? 1f : 0f, Time.deltaTime * 2.5f);
            Apply();
        }

        void Apply()
        {
            var top = model.Levels[^1].Elevation + model.Levels[^1].Height + Overshoot + model.Geometry.Bounds.Size.magnitude / 2f * RevealSlope;
            var eased = Mathf.Lerp(revealed, Mathf.SmoothStep(0f, 1f, revealed), 0.6f);
            var glow = EdgeGlow * Mathf.Clamp01((1f - revealed) * 5f);
            Shader.SetGlobalColor(ColourId, Light);
            Shader.SetGlobalVector(RevealId, new Vector4(Mathf.Lerp(-model.BaseThickness - EdgeWidth, top, eased), EdgeWidth, glow, IsRevealing ? 1f : 0f));

            var bounds = model.Geometry.Bounds;
            var sweep = Mathf.PingPong(scanTime, 1f);
            var position = Mathf.Lerp(bounds.Min.X - ScanWidth * 0.3f, bounds.Max.X + ScanWidth, sweep);
            Shader.SetGlobalVector(ScanId, new Vector4(position, ScanWidth, scanStrength * ScanGlow, 0f));
        }

        void OnDisable()
        {
            revealed = 1f;
            scanStrength = 0f;
            Shader.SetGlobalVector(RevealId, Vector4.zero);
            Shader.SetGlobalVector(ScanId, Vector4.zero);
        }
    }
}
