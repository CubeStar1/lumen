using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What changed about one room: its name and how much, over a chip for each change.</summary>
    public sealed class ChangeGroup : MonoBehaviour
    {
        const int MaxChips = 8;

        [SerializeField] Image badge;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text tallyText;
        [SerializeField] ChangeChip chipTemplate;

        RowPool<ChangeChip> chips;

        public void Bind(RoomChanges changes, PlaceLook look)
        {
            badge.color = look.Colour;
            iconText.text = look.Icon;
            titleText.text = changes.Title;
            tallyText.text = ChangeStyle.Tally(changes.Items);
            chips ??= new RowPool<ChangeChip>(chipTemplate);
            chips.Show(Shorten(changes.Items, MaxChips), (chip, item, _) => chip.Bind(item));
        }

        /// <summary>The first few changes, with the number of the others in place of the last.</summary>
        public static List<PlanChange> Shorten(List<PlanChange> items, int most)
        {
            if (items.Count <= most)
                return items;
            var shown = items.GetRange(0, most - 1);
            shown.Add(new PlanChange { Kind = items[most - 1].Kind, Label = $"{items.Count - shown.Count} more" });
            return shown;
        }
    }
}
