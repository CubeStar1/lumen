using System;
using System.Linq;
using FloorPlanViz.Lighting;
using FloorPlanViz.Stage;
using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FloorPlanViz.Tests
{
    public sealed class GlassTests
    {
        bool wasDark;

        /// <summary>The Editor keeps the look the app had when it was last played.</summary>
        [SetUp]
        public void StartLight() => (wasDark, Appearance.IsDark) = (Appearance.IsDark, false);

        [TearDown]
        public void PutBack() => Appearance.IsDark = wasDark;

        [Test]
        public void EveryLookHasARecipeOfItsOwn()
        {
            var looks = Enum.GetValues(typeof(GlassLook)).Cast<GlassLook>().ToList();
            var recipes = looks.Select(GlassRecipe.For).ToList();

            Assert.That(recipes.Distinct().Count(), Is.EqualTo(looks.Count));
            Assert.That(recipes, Has.All.Matches<GlassRecipe>(r => r.Bevel > 0f && r.Solid is > 0f and <= 1f && r.Wash is >= 0f and <= 1f));
        }

        [Test]
        public void EdgesAreFarLessBrightInTheDark()
        {
            foreach (var recipe in new[] { GlassRecipe.For(GlassLook.Panel), GlassRecipe.For(GlassLook.Accent) })
                Assert.That(recipe.ShineAt(1f), Is.EqualTo(recipe.ShineAt(0f) * 0.375f).Within(0.0001f));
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

        [Test]
        public void ThemeColoursHaveAPlaceOnDarkGlassAndOthersStay()
        {
            var amber = new Color(0.9f, 0.6f, 0.1f);

            Assert.That(DuskInk.ForDark(Theme.Label, isInk: true), Is.EqualTo(Color.white));
            Assert.That(DuskInk.ForDark(Theme.Shade, isInk: false).a, Is.EqualTo(Theme.Shade.a));
            Assert.That(DuskInk.ForDark(Theme.Card, isInk: false).a, Is.LessThan(Theme.Card.a));
            Assert.That(DuskInk.ForDark(Theme.Accent, isInk: false), Is.EqualTo(Theme.Accent));
            Assert.That(DuskInk.ForDark(Theme.Accent, isInk: true), Is.Not.EqualTo(Theme.Accent));
            Assert.That(DuskInk.ForDark(amber, isInk: true), Is.EqualTo(amber));
        }

        [Test]
        public void AMenuIsDarkOnlyWithTheWholeApp()
        {
            foreach (var look in new[] { GlassLook.Menu, GlassLook.Popup, GlassLook.Tag })
                Assert.That((GlassRecipe.For(look).DuskWash, GlassRecipe.For(look).NightWash > 0.5f), Is.EqualTo((0f, true)));
        }

        [Test]
        public void EveryRoomsTileIsDeepWithABrightIconInTheDark()
        {
            foreach (var colour in RoomStyle.Types.Select(RoomStyle.Colour))
            {
                Assert.That(DuskInk.ForDark(colour, isInk: false), Is.EqualTo(TilePaint.Deep(colour)));
                Assert.That(TilePaint.Bright(colour).grayscale - TilePaint.Deep(colour).grayscale, Is.GreaterThan(0.3f));
            }
        }

        [Test]
        public void TheAppSaysOnceThatItsLookHasChanged()
        {
            var (before, times) = (Appearance.IsDark, 0);
            void Count() => times++;
            Appearance.Changed += Count;
            try
            {
                Appearance.IsDark = !before;
                Appearance.IsDark = !before;
                Assert.That(times, Is.EqualTo(1));
                Assert.That(SkyTone.Studio.Top, Is.EqualTo((before ? SkyTone.Day : SkyTone.Slate).Top));
            }
            finally
            {
                Appearance.Changed -= Count;
                Appearance.IsDark = before;
            }
        }

        [Test]
        public void ADarkColouredInkIsLightenedOnDarkGlass()
        {
            var green = new Color(0.13f, 0.5f, 0.23f);
            var black = new Color(0f, 0f, 0f, 0.55f);

            Assert.That(DuskInk.ForDark(green, isInk: true).grayscale, Is.GreaterThan(green.grayscale + 0.2f));
            Assert.That(DuskInk.ForDark(green, isInk: false), Is.EqualTo(green));
            Assert.That(DuskInk.ForDark(black, isInk: true), Is.EqualTo(black));
        }

        [Test]
        public void TheSkyGoesFromTheGroundUpToItsTop()
        {
            Assert.That(SkyTone.Day.At(0f), Is.EqualTo(SkyTone.Day.Foot));
            Assert.That(SkyTone.Day.At(1f), Is.EqualTo(SkyTone.Day.Top));
            Assert.That(SkyTone.Plain(Color.red).At(0.3f), Is.EqualTo(Color.red));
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
