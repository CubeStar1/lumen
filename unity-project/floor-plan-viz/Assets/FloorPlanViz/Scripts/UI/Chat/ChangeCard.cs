using System;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// What an answer changed: a picture to wipe between before and after, and every change by room. Only the change that is on show is open;
    /// the others are folded to a line.
    /// </summary>
    public sealed class ChangeCard : MonoBehaviour
    {
        [Header("Folded")]
        [SerializeField] GameObject line;
        [SerializeField] Button lineButton;
        [SerializeField] RoundedPicture linePicture;
        [SerializeField] TMP_Text lineTitle;
        [SerializeField] TMP_Text lineDetail;
        [SerializeField] GameObject lineChevron;
        [SerializeField] Button redoButton;

        [Header("Open")]
        [SerializeField] GameObject card;
        [SerializeField] CompareSlider slider;
        [SerializeField] ChangeGroup groupTemplate;
        [SerializeField] Button compareButton;
        [SerializeField] Button versionButton;
        [SerializeField] TMP_Text versionIcon;
        [SerializeField] TMP_Text versionText;

        RowPool<ChangeGroup> groups;
        ChatMessage message;
        IChatActions actions;
        int planVersion;
        bool isOpened;

        /// <summary>Whether the plan on show is the one these changes made.</summary>
        bool IsOnShow => message.Version == planVersion;

        /// <summary>Whether the plan on show is from before these changes.</summary>
        bool IsUndone => message.Version > planVersion;

        void Awake()
        {
            lineButton.onClick.AddListener(() =>
            {
                isOpened = true;
                Show();
            });
            redoButton.onClick.AddListener(() => actions.GoTo(message.Version.Value));
            compareButton.onClick.AddListener(() => actions.Compare(message));
            versionButton.onClick.AddListener(() => actions.GoTo(IsOnShow ? message.Base.Value : message.Version.Value));
        }

        /// <param name="version">The version of the plan that is on show.</param>
        public void Bind(ChatMessage shown, int version, IChatActions handler)
        {
            var isNew = message == null || message.Id != shown.Id || message.Version != shown.Version;
            (message, planVersion, actions) = (shown, version, handler);
            gameObject.SetActive(shown.Changes.Count > 0);
            if (shown.Changes.Count == 0)
                return;
            if (isNew)
            {
                isOpened = false;
                Illustrate();
            }
            Show();
        }

        void Show()
        {
            var isOpen = IsOnShow || (isOpened && !IsUndone);
            card.SetActive(isOpen);
            line.SetActive(!isOpen);

            var items = message.Changes.SelectMany(c => c.Items).ToList();
            lineTitle.text = message.Changes.Count == 1 ? message.Changes[0].Title : $"{message.Changes.Count} rooms";
            lineTitle.alpha = IsUndone ? 0.5f : 1f;
            lineDetail.text = IsUndone ? "Undone" : ChangeStyle.Line(items);
            linePicture.color = Color.white.WithAlpha(IsUndone ? 0.45f : 1f);
            lineButton.interactable = !IsUndone;
            lineChevron.SetActive(!IsUndone);
            redoButton.gameObject.SetActive(IsUndone);

            groups ??= new RowPool<ChangeGroup>(groupTemplate);
            groups.Show(message.Changes, (group, changes, _) => group.Bind(changes, actions.Look(changes)));
            versionIcon.text = IsOnShow ? Icons.Undo : Icons.History;
            versionText.text = IsOnShow ? "Undo" : "Go to this version";
        }

        /// <summary>Fills in the pictures when they are ready. A change that belongs to no room has none.</summary>
        async void Illustrate()
        {
            var wanted = message;
            var hasPicture = actions.HasPictures && message.Changes.Any(c => c.Room != null);
            linePicture.transform.parent.gameObject.SetActive(hasPicture);
            slider.gameObject.SetActive(hasPicture);
            slider.Show(null);
            linePicture.Picture = null;
            if (!hasPicture)
                return;
            try
            {
                var pair = await actions.PictureAsync(wanted);
                if (this == null || message != wanted && message.Id != wanted.Id)
                    return;
                slider.gameObject.SetActive(pair != null);
                linePicture.transform.parent.gameObject.SetActive(pair != null);
                slider.Show(pair);
                linePicture.Picture = pair?.After;
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
