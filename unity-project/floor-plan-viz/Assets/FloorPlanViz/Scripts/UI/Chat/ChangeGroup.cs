using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>What changed about one room: its name over a chip for each change.</summary>
    public sealed class ChangeGroup : MonoBehaviour
    {
        const int MaxChips = 8;

        [SerializeField] TMP_Text titleText;
        [SerializeField] ChangeChip chipTemplate;

        RowPool<ChangeChip> chips;

        public void Bind(RoomChanges changes)
        {
            titleText.text = changes.Title;
            var items = changes.Items;
            if (items.Count > MaxChips)
            {
                items = items.GetRange(0, MaxChips - 1);
                items.Add(new PlanChange { Kind = ChangeKind.Changed, Label = $"{changes.Items.Count - items.Count} more" });
            }
            chips ??= new RowPool<ChangeChip>(chipTemplate);
            chips.Show(items, (chip, item, _) => chip.Bind(item));
        }
    }
}
