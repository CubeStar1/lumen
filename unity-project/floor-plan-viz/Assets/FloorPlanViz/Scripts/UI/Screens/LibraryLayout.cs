using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Fits the library's controls to the screen. A tablet has them all in one bar. On a phone the picture switch has a row of its own, and New
    /// plan floats at the bottom, within reach of a thumb.
    /// </summary>
    public sealed class LibraryLayout : MonoBehaviour
    {
        const float TabletBar = 76f;
        const float TabletSide = 32f;
        const float TabletTitle = 46f;
        const float SwitchWidth = 190f;
        const float ButtonWidth = 138f;
        const float ButtonHeight = 44f;
        const float Gap = 12f;

        const float PhoneRow = 54f;
        const float PhoneBar = 100f;
        const float PhoneSide = 20f;
        const float PhoneTitle = 38f;

        const float SwitchHeight = 34f;
        const float SettingsSize = 44f;

        [SerializeField] RectTransform bar;
        [SerializeField] RectTransform scroll;
        [SerializeField] TMP_Text title;
        [SerializeField] RectTransform viewSwitch;
        [SerializeField] RectTransform settings;
        [SerializeField] RectTransform newPlan;
        [SerializeField] GameObject floatingNewPlan;

        float width;
        bool hasPlans = true;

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
            var barHeight = !isPhone ? TabletBar : hasPlans ? PhoneBar : PhoneRow;
            bar.sizeDelta = new Vector2(0f, barHeight);
            scroll.offsetMax = new Vector2(0f, -barHeight);
            viewSwitch.gameObject.SetActive(hasPlans);
            newPlan.gameObject.SetActive(!isPhone && hasPlans);
            floatingNewPlan.SetActive(isPhone && hasPlans);

            var row = isPhone ? PhoneRow : TabletBar;
            var side = isPhone ? PhoneSide : TabletSide;
            title.fontSize = isPhone ? PhoneTitle : TabletTitle;
            title.rectTransform.offsetMin = new Vector2(side, -row);
            title.rectTransform.offsetMax = new Vector2(-side, 0f);

            // The settings icon is smaller than its touch area, which is what lines up with the margin.
            var right = isPhone ? side - 10f : side;
            if (!isPhone && hasPlans)
                right = PlaceRight(newPlan, right, row, new Vector2(ButtonWidth, ButtonHeight)) + Gap / 2f;
            right = PlaceRight(settings, right, row, Vector2.one * SettingsSize) + Gap / 2f;
            if (!isPhone)
                PlaceRight(viewSwitch, right, row, new Vector2(SwitchWidth, SwitchHeight));
            else
            {
                viewSwitch.anchorMin = Vector2.up;
                viewSwitch.anchorMax = Vector2.one;
                viewSwitch.offsetMin = new Vector2(side, -PhoneRow - SwitchHeight);
                viewSwitch.offsetMax = new Vector2(-side, -PhoneRow);
            }
        }

        /// <summary>Places a control in the bar's top row, this far from the right. Returns where the next one can start.</summary>
        static float PlaceRight(RectTransform rect, float right, float rowHeight, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(-right, -rowHeight / 2f);
            return right + size.x;
        }
    }
}
