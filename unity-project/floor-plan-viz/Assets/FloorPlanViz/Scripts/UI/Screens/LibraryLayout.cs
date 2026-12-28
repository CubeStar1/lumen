using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Fits the home page's controls to the screen. A tablet has settings and New plan in the top corner, and the picture switch by the list's
    /// title. On a phone the switch and New plan float at the bottom, within reach of a thumb.
    /// </summary>
    public sealed class LibraryLayout : MonoBehaviour
    {
        public const float TabletSide = 40f;
        public const float PhoneSide = 20f;

        const float SwitchWidth = 168f;
        const float SwitchHeight = 44f;
        const float PhoneSwitchWidth = 196f;
        const float PhoneHeight = 48f;

        [SerializeField] RectTransform corner;
        [SerializeField] GameObject newPlan;
        [SerializeField] RectTransform viewSwitch;
        [SerializeField] RectTransform heading;
        [SerializeField] RectTransform foot;

        float width;
        bool hasPlans;

        /// <summary>Without plans there are no pictures to switch, and the page has a New plan button of its own.</summary>
        public bool HasPlans
        {
            set
            {
                hasPlans = value;
                Apply();
            }
        }

        void OnEnable() => Apply();

        void Update()
        {
            if (width != ((RectTransform)transform).rect.width)
                Apply();
        }

        void Apply()
        {
            width = ((RectTransform)transform).rect.width;
            var isPhone = Format.IsPhoneWidth(width);
            var side = isPhone ? PhoneSide : TabletSide;
            corner.anchoredPosition = new Vector2(-side, isPhone ? -6f : -22f);
            newPlan.SetActive(!isPhone && hasPlans);
            heading.gameObject.SetActive(hasPlans);
            foot.gameObject.SetActive(isPhone && hasPlans);
            foot.offsetMin = new Vector2(side - 2f, foot.offsetMin.y);
            foot.offsetMax = new Vector2(2f - side, foot.offsetMax.y);

            viewSwitch.SetParent(isPhone ? foot : heading, false);
            viewSwitch.anchorMin = viewSwitch.anchorMax = viewSwitch.pivot = new Vector2(isPhone ? 0f : 1f, 0.5f);
            viewSwitch.anchoredPosition = Vector2.zero;
            viewSwitch.sizeDelta = isPhone ? new Vector2(PhoneSwitchWidth, PhoneHeight) : new Vector2(SwitchWidth, SwitchHeight);
        }
    }
}
