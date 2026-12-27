using System;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A version of a plan on the line of them all: how it looks, what was asked for, when, and what changed.</summary>
    public sealed class VersionRow : MonoBehaviour
    {
        const int MostChips = 2;
        const string Original = "Read from your drawing";

        [SerializeField] Button button;
        [SerializeField] Image edge;
        [SerializeField] Image dotRing;
        [SerializeField] Image dotCore;
        [SerializeField] GameObject thread;
        [SerializeField] RoundedPicture picture;
        [SerializeField] TMP_Text whenText;
        [SerializeField] GameObject currentTag;
        [SerializeField] TMP_Text titleText;
        [SerializeField] GameObject chipLine;
        [SerializeField] ChangeChip chipTemplate;
        [SerializeField] TMP_Text noteText;

        RowPool<ChangeChip> chips;
        int? shown;

        /// <param name="isCurrent">Whether the plan is at this version.</param>
        /// <param name="isSeen">Whether this version is being looked at.</param>
        /// <param name="load">Has the version pictured, or gives null if it can't be.</param>
        public void Bind(PlanVersion version, bool isCurrent, bool isSeen, bool isLast, Func<PlanVersion, Awaitable<Texture2D>> load, Action onPicked)
        {
            edge.color = isSeen ? Theme.Accent : Theme.Separator;
            dotRing.color = isCurrent || isSeen ? Theme.Accent : Theme.TertiaryLabel;
            dotCore.color = isCurrent ? Theme.Accent : Theme.Surface;
            thread.SetActive(!isLast);
            whenText.text = $"Version {version.Id} · {Format.Relative(version.CreatedAt)}";
            currentTag.SetActive(isCurrent);
            titleText.text = version.Label;

            var items = version.Changes.SelectMany(c => c.Items).ToList();
            chipLine.SetActive(items.Count > 0 && version.Changes.Count == 1);
            chips ??= new RowPool<ChangeChip>(chipTemplate);
            chips.Show(ChangeGroup.Shorten(items, MostChips), (chip, item, _) => chip.Bind(item));
            noteText.gameObject.SetActive(!chipLine.activeSelf);
            noteText.text = items.Count > 0 ? $"{ChangeStyle.Tally(items)} in {version.Changes.Count} rooms" : version.Parent == null ? Original : "";

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPicked());
            if (shown == version.Id)
                return;
            shown = version.Id;
            Fill(version, load);
        }

        async void Fill(PlanVersion version, Func<PlanVersion, Awaitable<Texture2D>> load)
        {
            picture.Picture = null;
            try
            {
                var taken = await load(version);
                if (this != null && shown == version.Id)
                    picture.Picture = taken;
            }
            catch (OperationCanceledException)
            {
                shown = null;
            }
        }

        /// <summary>Lets go of the picture, as versions of another plan can have the same numbers.</summary>
        public void Forget() => shown = null;
    }
}
