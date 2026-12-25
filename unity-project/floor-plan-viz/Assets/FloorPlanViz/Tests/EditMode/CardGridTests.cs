using FloorPlanViz.UI;
using NUnit.Framework;
using UnityEngine;

namespace FloorPlanViz.Tests
{
    public class CardGridTests
    {
        const float MinCard = 230f;
        const float Gap = 20f;

        [TestCase(1116f, 4, TestName = "iPad Air landscape")]
        [TestCase(756f, 3, TestName = "iPad Air portrait")]
        [TestCase(680f, 2, TestName = "iPad mini portrait")]
        [TestCase(350f, 2, TestName = "iPhone portrait")]
        public void ColumnsSuitTheScreen(float width, int expected) =>
            Assert.That(CardGrid.Columns(width, MinCard, Gap), Is.EqualTo(expected));

        [Test]
        public void CardsFillTheWidthAndWrapOntoRows()
        {
            var grid = new GameObject("Grid", typeof(RectTransform), typeof(CardGrid));
            try
            {
                var rect = (RectTransform)grid.transform;
                rect.sizeDelta = new Vector2(1116f, 900f);
                var cards = new RectTransform[5];
                for (var i = 0; i < cards.Length; i++)
                {
                    cards[i] = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
                    cards[i].SetParent(rect, false);
                }
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rect);

                Assert.That(cards[3].anchoredPosition.x + cards[3].rect.width / 2f, Is.EqualTo(1116f).Within(0.1f));
                Assert.That(cards[4].anchoredPosition.x, Is.EqualTo(cards[0].anchoredPosition.x).Within(0.1f));
                Assert.That(cards[0].anchoredPosition.y - cards[4].anchoredPosition.y, Is.EqualTo(cards[0].rect.height + Gap).Within(0.1f));
            }
            finally
            {
                Object.DestroyImmediate(grid);
            }
        }
    }
}
