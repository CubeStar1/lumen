using UnityEngine;

namespace FloorPlanViz.Lighting
{
    /// <summary>Colours that follow one another as the sun climbs. Altitudes are in degrees and go up.</summary>
    public sealed class AltitudeRamp
    {
        readonly (float altitude, Color colour)[] steps;

        public AltitudeRamp(params (float altitude, Color colour)[] steps) => this.steps = steps;

        public Color At(float altitude)
        {
            for (var i = 1; i < steps.Length; i++)
            {
                if (altitude < steps[i].altitude)
                    return Color.Lerp(steps[i - 1].colour, steps[i].colour, Mathf.InverseLerp(steps[i - 1].altitude, steps[i].altitude, altitude));
            }
            return steps[^1].colour;
        }
    }
}
