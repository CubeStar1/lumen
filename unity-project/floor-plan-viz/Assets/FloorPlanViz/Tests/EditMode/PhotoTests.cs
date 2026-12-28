using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.UI;
using NUnit.Framework;

namespace FloorPlanViz.Tests
{
    public class PhotoTests
    {
        const string Saved = @"{""id"":""0123456789ab"",""created_at"":""2026-12-26T09:00:00Z"",""title"":""Living Room"",""view"":""inside"",""style"":""as_designed"",
            ""light"":""evening"",""version"":2,""is_current"":false,""state"":""done"",""error"":null}";

        [Test]
        public void PhotosAreReadFromTheServersFormat()
        {
            var photo = PlanJson.Deserialize<Photo>(Saved);

            Assert.AreEqual((PhotoVantage.Inside, PhotoStyle.AsDesigned, PhotoState.Done), (photo.View, photo.Style, photo.State));
            Assert.IsFalse(photo.IsCurrent);
            Assert.AreEqual(new[] { "As designed", "Evening" }, PhotoLook.Facts(photo).Take(2).Select(f => f.Value));
        }

        [Test]
        public void RequestsAreWrittenInTheServersFormat()
        {
            var json = PlanJson.Serialize(new PhotoRequest { View = PhotoVantage.Inside, Style = PhotoStyle.AsDesigned, Level = 1, Room = "r2", Quality = PhotoQuality.Best, Wishes = "Marble" });

            StringAssert.Contains(@"""view"":""inside""", json);
            StringAssert.Contains(@"""style"":""as_designed""", json);
            StringAssert.Contains(@"""level"":1", json);
            StringAssert.Contains(@"""quality"":""best""", json);
            StringAssert.Contains(@"""wishes"":""Marble""", json);
        }

        [Test]
        public void TheOpenPhotoIsAlwaysAmongThoseThereIsRoomFor()
        {
            var photos = "abcdef".Select(id => new Photo { Id = id.ToString() }).ToList();
            string Chosen(Photo open) => string.Concat(PhotoReel.Choose(photos, open, 4).Select(p => p.Id));

            Assert.AreEqual("abcd", Chosen(null));
            Assert.AreEqual("abcd", Chosen(photos[1]));
            Assert.AreEqual("abcf", Chosen(photos[5]));
        }

        [Test]
        public void CoversKeepThePartAskedForOfATallPicture()
        {
            Assert.AreEqual(new UnityEngine.Rect(0f, 0.5f, 1f, 0.5f), CoverPicture.Crop(2f, 1f, 1f));
            Assert.AreEqual(new UnityEngine.Rect(0.25f, 0f, 0.5f, 1f), CoverPicture.Crop(1f, 2f, 1f));
        }

        [Test]
        public void ProgressNeverClaimsToBeDone()
        {
            Assert.AreEqual((0f, "About 16 s left"), PhotoLook.Progress(0f, PhotoQuality.Standard));
            Assert.AreEqual("About 6 s left", PhotoLook.Progress(10f, PhotoQuality.Standard).text);
            Assert.AreEqual("About 20 s left", PhotoLook.Progress(10f, PhotoQuality.Best).text);
            Assert.Less(PhotoLook.Progress(500f, PhotoQuality.Best).share, 1f);
            Assert.AreEqual("Almost done", PhotoLook.Progress(500f, PhotoQuality.Best).text);
        }

        [Test]
        public void EveryStyleHasANameAndThreeColours()
        {
            Assert.IsTrue(PhotoLook.Styles.All(s => PhotoLook.Swatches(s).Length == 3));
            Assert.AreEqual(PhotoLook.Styles.Count, PhotoLook.Styles.Select(PhotoLook.Name).Distinct().Count());
        }
    }
}
