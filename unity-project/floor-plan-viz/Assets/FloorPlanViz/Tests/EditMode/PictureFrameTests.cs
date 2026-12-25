using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public sealed class PictureFrameTests
    {
        static readonly Vector2 View = new(400f, 800f);

        [Test]
        public void TheWholePictureFitsTheView()
        {
            Assert.AreEqual(new Vector2(400f, 300f), PictureFrame.Fit(new Vector2(1600f, 1200f), View));
            Assert.AreEqual(new Vector2(200f, 800f), PictureFrame.Fit(new Vector2(500f, 2000f), View));
        }

        [Test]
        public void ZoomingHoldsThePointUnderTheFinger()
        {
            var (offset, point) = (new Vector2(20f, -10f), new Vector2(120f, 60f));

            var zoomed = PictureFrame.ZoomAbout(offset, point, 3f);

            Assert.AreEqual((point - offset) * 3f, point - zoomed);
        }

        [Test]
        public void ALargePictureLeavesNoGapAndASmallOneIsCentred()
        {
            var shown = new Vector2(1000f, 600f);

            Assert.AreEqual(new Vector2(300f, 0f), PictureFrame.Contain(new Vector2(900f, 50f), shown, View));
            Assert.AreEqual(new Vector2(-120f, 0f), PictureFrame.Contain(new Vector2(-120f, 0f), shown, View));
        }
    }
}
