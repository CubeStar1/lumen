using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The curves and springs shared by the app's animations.</summary>
    public static class Motion
    {
        public static float EaseOut(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 4f);

        public static float EaseIn(float t) => Mathf.Pow(Mathf.Clamp01(t), 2.4f);

        /// <summary>Moves a value towards its goal like a spring that never overshoots, the same at any frame rate. <paramref name="response"/> is roughly the seconds it takes.</summary>
        public static float Spring(float value, float goal, ref float velocity, float response, float deltaTime)
        {
            var stiffness = 2f * Mathf.PI / response;
            var decay = Mathf.Exp(-stiffness * deltaTime);
            var offset = value - goal;
            var push = (velocity + stiffness * offset) * deltaTime;
            velocity = (velocity - stiffness * push) * decay;
            return goal + (offset + push) * decay;
        }

        /// <summary>Whether a spring has come to rest, near enough that snapping to the goal can't be seen.</summary>
        public static bool IsSettled(float value, float goal, float velocity, float tolerance = 0.1f) =>
            Mathf.Abs(value - goal) < tolerance && Mathf.Abs(velocity) < tolerance * 10f;
    }
}
