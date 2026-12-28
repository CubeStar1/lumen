using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>What the styles and lights of photos are called, and the colours that stand for each style.</summary>
    public static class PhotoLook
    {
        public const int LongestWishes = 500;

        const float LongestShare = 0.96f;

        public static readonly IReadOnlyList<PhotoStyle> Styles = (PhotoStyle[])Enum.GetValues(typeof(PhotoStyle));

        public static readonly string[] Lights = { "Day", "Evening" };

        public static readonly string[] Qualities = { "Standard", "Best" };

        /// <summary>How long a photo usually takes to make.</summary>
        static float UsualSeconds(PhotoQuality quality) => quality == PhotoQuality.Best ? 30f : 16f;

        public static string Name(PhotoStyle style) => style == PhotoStyle.AsDesigned ? "As designed" : style.ToString();

        /// <summary>Its walls, its wood and its accent.</summary>
        public static Color[] Swatches(PhotoStyle style) => (style switch
        {
            PhotoStyle.Modern => new uint[] { 0xCFCAC3, 0x6B4A35, 0x2B2C30 },
            PhotoStyle.Scandinavian => new uint[] { 0xF7F5F1, 0xD9BC94, 0x8FA3A8 },
            PhotoStyle.Japandi => new uint[] { 0xE3DACB, 0xA98660, 0x3B3A36 },
            PhotoStyle.Kerala => new uint[] { 0xF6EBD6, 0x6E3B22, 0xB5533A },
            _ => new uint[] { 0xD9CFC2, 0x7A4B33, 0x24344A },
        }).Select(Theme.Hex).ToArray();

        /// <summary>Things to ask for that go with any style.</summary>
        public static readonly string[] Ideas = { "More plants", "Warm lamps", "A big rug" };

        /// <summary>How and when a photo was made, for the top of the panel.</summary>
        public static IReadOnlyList<Fact> Facts(Photo photo) => new[]
        {
            new Fact("Style", Name(photo.Style)), new Fact("Light", Lights[(int)photo.Light]), new Fact("Made", Format.Day(photo.CreatedAt)),
        };

        /// <summary>How far along a photo is likely to be after some seconds, and what to say about it.</summary>
        public static (float share, string text) Progress(float seconds, PhotoQuality quality)
        {
            var usual = UsualSeconds(quality);
            var left = Mathf.CeilToInt(usual - seconds);
            return (Mathf.Min(seconds / usual, LongestShare), left > 0 ? $"About {left} s left" : "Almost done");
        }
    }
}
