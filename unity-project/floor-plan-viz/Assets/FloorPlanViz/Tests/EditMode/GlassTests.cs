using System;
using System.Linq;
using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FloorPlanViz.Tests
{
    public sealed class GlassTests
    {
        [Test]
        public void EveryLookHasARecipeOfItsOwn()
        {
            var looks = Enum.GetValues(typeof(GlassLook)).Cast<GlassLook>().ToList();
            var recipes = looks.Select(GlassRecipe.For).ToList();

            Assert.That(recipes.Distinct().Count(), Is.EqualTo(looks.Count));
            Assert.That(recipes, Has.All.Matches<GlassRecipe>(r => r.Bevel > 0f && r.Solid is > 0f and <= 1f && r.Wash is >= 0f and <= 1f));
        }

        [TestCase(300f, 100f)]
        [TestCase(100f, 300f)]
        public void APictureKnowsTheSpotBehindAPoint(float width, float height)
        {
            var frame = new GameObject("Picture", typeof(RectTransform), typeof(RoundedPicture));
            var texture = new Texture2D(400, 300);
            try
            {
                ((RectTransform)frame.transform).sizeDelta = new Vector2(width, height);
                var picture = frame.GetComponent<RoundedPicture>();
                picture.Picture = texture;
                var spot = new Vector2(0.4f, 0.55f);

                var found = picture.SpotAt(picture.Locate(spot));

                Assert.That(found.x, Is.EqualTo(spot.x).Within(0.001f));
                Assert.That(found.y, Is.EqualTo(spot.y).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
