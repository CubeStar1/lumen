using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public class PopoverMenuTests
    {
        const float MenuWidth = 268f;

        [Test]
        public void AMenuStaysOnTheScreenWhereverItsButtonIs([Values(390f, 820f, 1180f)] float screen, [NUnit.Framework.Range(0f, 1f, 0.1f)] float place)
        {
            var area = new Rect(-screen / 2f, 0f, screen, 800f);
            var x = Mathf.Lerp(area.xMin + 20f, area.xMax - 20f, place);

            var left = x - PopoverMenu.Lean(place, x, area, MenuWidth) * MenuWidth;

            Assert.That(left, Is.GreaterThanOrEqualTo(area.xMin + 11.9f));
            Assert.That(left + MenuWidth, Is.LessThanOrEqualTo(area.xMax - 11.9f));
        }
    }
}
