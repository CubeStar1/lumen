using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>Pixel functions for the generated textures. All surface patterns tile seamlessly.</summary>
    static class Procedural
    {
        public static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / (float)uint.MaxValue;
            }
        }

        /// <summary>Tileable Perlin noise for u, v in [0, 1), stretched by separate frequencies.</summary>
        public static float Noise(float u, float v, float frequencyU, float frequencyV, int seed)
        {
            var offset = 50f + seed * 13.37f;
            float Sample(float x, float y) => Mathf.PerlinNoise(x * frequencyU + offset, y * frequencyV + offset * 0.71f);
            var top = Mathf.Lerp(Sample(u, v), Sample(u - 1f, v), u);
            var bottom = Mathf.Lerp(Sample(u, v - 1f), Sample(u - 1f, v - 1f), u);
            return Mathf.Lerp(top, bottom, v);
        }

        /// <summary>An abstract landscape print on warm paper: a low sun over soft overlapping hills.</summary>
        public static Color Print(int x, int y, int size, int seed)
        {
            var u = (x + 0.5f) / size;
            var v = (y + 0.5f) / size;
            var paper = Theme(0xF1E9DC);
            var inks = seed == 0
                ? new[] { Theme(0xD9B48C), Theme(0xB9785A), Theme(0x5E7268), Theme(0x34443F) }
                : new[] { Theme(0xC9CDBE), Theme(0x93A596), Theme(0xC98F5F), Theme(0x3E4B52) };
            var colour = Color.Lerp(paper, inks[0], Mathf.Clamp01((0.12f - Vector2.Distance(new Vector2(u, v), new Vector2(0.62f - seed * 0.25f, 0.68f))) * size * 0.5f));
            for (var hill = 1; hill < inks.Length; hill++)
            {
                var crest = 0.56f - hill * 0.13f + 0.09f * Mathf.Sin(u * (3.2f + hill) + hill * 1.9f + seed * 2.3f);
                colour = Color.Lerp(colour, inks[hill], Mathf.Clamp01((crest - v) * size * 0.5f));
            }
            var margin = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            var grain = (Noise(u, v, 180f, 180f, seed) - 0.5f) * 0.05f;
            return ((margin < 0.07f ? paper : colour) * (1f + grain)).WithOpaque();
        }

        /// <summary>Clay roof tiles in overlapping courses, each a shallow barrel, from the eaves up.</summary>
        public static Color RoofTiles(int x, int y, int size)
        {
            const int columns = 6;
            const int courses = 4;
            var (u, v) = ((x + 0.5f) / size, (y + 0.5f) / size);
            var (column, course) = (Mathf.FloorToInt(u * columns), Mathf.FloorToInt(v * courses));
            var (across, up) = (u * columns - column, v * courses - course);
            var clay = Color.Lerp(Theme(0x9C4F36), Theme(0xBF6E4C), Hash(column + 11, course + 5));
            var barrel = 0.62f + 0.38f * Mathf.Sin(across * Mathf.PI);
            var overlap = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((1f - up) / 0.14f));
            var grain = 1f + (Noise(u, v, 90f, 90f, 7) - 0.5f) * 0.18f;
            return (clay * (barrel * overlap * grain)).WithOpaque();
        }

        static Color Theme(uint rgb) => UI.Theme.Hex(rgb);

        /// <summary>A white rounded square with anti-aliased corners, for 9-slicing.</summary>
        public static Color Rounded(int x, int y, int size, float radius)
        {
            var px = Mathf.Min(x + 0.5f, size - x - 0.5f);
            var py = Mathf.Min(y + 0.5f, size - y - 0.5f);
            var dx = Mathf.Max(radius - px, 0f);
            var dy = Mathf.Max(radius - py, 0f);
            var outside = Mathf.Sqrt(dx * dx + dy * dy) - radius;
            return White(Mathf.Clamp01(0.5f - outside));
        }

        /// <summary>A soft blurred rounded rectangle, for drop shadows.</summary>
        public static Color Shadow(int x, int y, int size, float inset, float radius, float blur)
        {
            var px = Mathf.Min(x + 0.5f, size - x - 0.5f) - inset;
            var py = Mathf.Min(y + 0.5f, size - y - 0.5f) - inset;
            var dx = Mathf.Max(radius - px, 0f);
            var dy = Mathf.Max(radius - py, 0f);
            var outside = Mathf.Max(Mathf.Sqrt(dx * dx + dy * dy) - radius, 0f);
            var falloff = 1f - Mathf.SmoothStep(0f, 1f, outside / blur);
            return new Color(0f, 0f, 0f, falloff * falloff);
        }

        /// <summary>A ring whose opacity fades around the circle, for the activity spinner.</summary>
        public static Color SpinnerRing(int x, int y, int size, float stroke)
        {
            var (distance, angle) = Polar(x, y, size);
            var radius = size / 2f - stroke / 2f - 1f;
            var ring = Mathf.Clamp01(stroke / 2f + 0.5f - Mathf.Abs(distance - radius));
            var sweep = Mathf.Repeat(angle / (2f * Mathf.PI), 1f);
            return White(ring * Mathf.Lerp(0.1f, 1f, sweep * sweep));
        }

        /// <summary>The AR placement target: a ring with a faint fill and a centre dot.</summary>
        public static Color Reticle(int x, int y, int size)
        {
            var (distance, _) = Polar(x, y, size);
            var r = distance / (size / 2f);
            var pixel = 2f / size;
            var ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.9f) / 0.045f - pixel);
            var dot = Mathf.Clamp01((0.06f - r) / pixel);
            var fill = r < 0.9f ? 0.14f : 0f;
            return White(Mathf.Max(Mathf.Max(ring, dot), fill));
        }

        public static Color Dot(int x, int y, int size, float radius)
        {
            var (distance, _) = Polar(x, y, size);
            return White(Mathf.Clamp01(radius + 0.5f - distance) * 0.85f);
        }

        static (float distance, float angle) Polar(int x, int y, int size)
        {
            var dx = x + 0.5f - size / 2f;
            var dy = y + 0.5f - size / 2f;
            return (Mathf.Sqrt(dx * dx + dy * dy), Mathf.Atan2(dy, dx));
        }

        static Color White(float alpha) => new(1f, 1f, 1f, alpha);

        static Color WithOpaque(this Color colour) => new(colour.r, colour.g, colour.b, 1f);
    }
}
