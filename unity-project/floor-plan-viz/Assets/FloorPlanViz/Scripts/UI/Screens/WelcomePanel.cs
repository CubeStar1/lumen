using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The home page before there is any plan: a model of the sample, what the app does, and two ways to begin.</summary>
    public sealed class WelcomePanel : MonoBehaviour
    {
        const float PortraitAspect = PortraitStore.Width / (float)PortraitStore.Height;
        const float CopyWidth = 350f;

        /// <summary>The portrait's height as a share of the screen's width, for the model in it to fit across.</summary>
        const float PhoneShare = 0.78f;
        const float TabletShare = 0.42f;

        [SerializeField] HomePicture picture;
        [SerializeField] RectTransform copy;
        [SerializeField] Button newPlanButton;
        [SerializeField] Button sampleButton;

        Vector2 size;

        public event Action<RectTransform> NewPlanRequested;
        public event Action SampleRequested;

        public bool IsShown => gameObject.activeSelf;

        public Texture Picture
        {
            set => picture.Picture = value;
        }

        void Awake()
        {
            newPlanButton.onClick.AddListener(() => NewPlanRequested?.Invoke((RectTransform)newPlanButton.transform));
            sampleButton.onClick.AddListener(() => SampleRequested?.Invoke());
        }

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            var room = ((RectTransform)transform).rect.size;
            if (room == size)
                return;
            size = room;
            var isPhone = Format.IsPhoneWidth(room.x);
            var side = isPhone ? LibraryLayout.PhoneSide : LibraryLayout.TabletSide;

            var portrait = isPhone ? room.x * PhoneShare : Mathf.Min(room.y * 0.62f, room.x * TabletShare);
            var frame = (RectTransform)picture.transform;
            frame.sizeDelta = new Vector2(portrait * PortraitAspect, portrait);
            frame.anchorMin = frame.anchorMax = isPhone ? new Vector2(0.5f, 0.68f) : new Vector2(0.67f, 0.5f);

            var corner = isPhone ? Vector2.zero : new Vector2(0f, 0.5f);
            copy.anchorMin = copy.anchorMax = copy.pivot = corner;
            copy.anchoredPosition = new Vector2(side, isPhone ? 24f : 0f);
            copy.sizeDelta = new Vector2(isPhone ? room.x - 2f * side : CopyWidth, 0f);
        }
    }
}
