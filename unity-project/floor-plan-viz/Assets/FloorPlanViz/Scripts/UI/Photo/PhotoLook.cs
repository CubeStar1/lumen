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
        /// <summary>How long a photo usually takes to make.</summary>
        public const float UsualSeconds = 16f;

        const float LongestShare = 0.96f;

        public static readonly IReadOnlyList<PhotoStyle> Styles = (PhotoStyle[])Enum.GetValues(typeof(PhotoStyle));

        public static readonly string[] Lights = { "Day", "Evening" };

        public static string Name(PhotoStyle style) => style == PhotoStyle.AsDesigned ? "As designed" : style.ToString();

        /// <summary>Its walls, its wood and its accent.</summary>
        public static Color[] Swatches(PhotoStyle style) => (style switch
        {
            PhotoStyle.Scandinavian => new uint[] { 0xF7F5F1, 0xD9BC94, 0x8FA3A8 },
            PhotoStyle.Japandi => new uint[] { 0xE3DACB, 0xA98660, 0x3B3A36 },
            PhotoStyle.Kerala => new uint[] { 0xF6EBD6, 0x6E3B22, 0xB5533A },
            _ => new uint[] { 0xD9CFC2, 0x7A4B33, 0x24344A },
        }).Select(Theme.Hex).ToArray();

        public static string Caption(Photo photo) => $"{Name(photo.Style)} · {Lights[(int)photo.Light]}";

        /// <summary>How far along a photo is likely to be after some seconds, and what to say about it.</summary>
        public static (float share, string text) Progress(float seconds)
        {
            var left = Mathf.CeilToInt(UsualSeconds - seconds);
            return (Mathf.Min(seconds / UsualSeconds, LongestShare), left > 0 ? $"About {left} s left" : "Almost done");
        }
    }
}
