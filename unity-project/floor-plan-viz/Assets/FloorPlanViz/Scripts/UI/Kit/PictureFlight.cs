using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Carries a card's picture into the page it opens, and back, in step with the pages. Either end may move meanwhile.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PictureFlight : MonoBehaviour
    {
        const float FadeSeconds = 0.18f;

        [SerializeField] PageStack stack;
        [SerializeField] RoundedPicture picture;

        static readonly Vector3[] Corners = new Vector3[4];

        CanvasGroup group;
        RectTransform card;
        RectTransform page;

        public void Begin(Texture shown, RectTransform cardPicture, RectTransform pagePicture)
        {
            (card, page) = (cardPicture, pagePicture);
            picture.Picture = shown;
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            gameObject.SetActive(true);
            Place();
        }

        void LateUpdate()
        {
            if (card == null || page == null)
            {
                End();
                return;
            }
            Place();
            if (stack.IsMoving)
                return;
            group.alpha -= Time.unscaledDeltaTime / FadeSeconds;
            if (group.alpha <= 0f)
                End();
        }

        void End()
        {
            picture.Picture = null;
            gameObject.SetActive(false);
        }

        void Place()
        {
            var (from, to) = (Bounds(card), Bounds(page));
            var rect = picture.rectTransform;
            rect.localPosition = Vector2.LerpUnclamped(from.center, to.center, stack.Shown);
            rect.sizeDelta = Vector2.LerpUnclamped(from.size, to.size, stack.Shown);
        }

        Rect Bounds(RectTransform target)
        {
            target.GetWorldCorners(Corners);
            Vector2 min = transform.InverseTransformPoint(Corners[0]);
            Vector2 max = transform.InverseTransformPoint(Corners[2]);
            return new Rect(min, max - min);
        }
    }
}
