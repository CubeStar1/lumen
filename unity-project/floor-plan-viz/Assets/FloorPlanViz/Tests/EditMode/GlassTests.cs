using System;
using System.Linq;
using FloorPlanViz.Stage;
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

        [Test]
        public void TheClearPartOfAPictureLooksLikeAWholeOne()
        {
            var clear = new Rect(0f, 0.25f, 0.6f, 0.75f);
            var place = ClearView.Placement(clear);

            Vector2 Seen(float x, float y)
            {
                var at = place * new Vector4(x, y, 0f, 1f);
                return new Vector2(at.x, at.y) / at.w / 2f + Vector2.one / 2f;
            }

            Assert.That(Vector2.Distance(Seen(-1f, -1f), clear.min), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(Seen(1f, 1f), clear.max), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(Seen(0f, 0f), clear.center), Is.LessThan(0.0001f));
        }

        [Test]
        public void InkTurnsWhiteOnSmokyGlassAndKeepsItsStrength()
        {
            var ink = new Color(0.1f, 0.2f, 0.3f, 0.6f);

            Assert.That(GlassInk.Over(ink, 0f), Is.EqualTo(ink));
            Assert.That(GlassInk.Over(ink, 1f), Is.EqualTo(new Color(1f, 1f, 1f, 0.6f)));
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
