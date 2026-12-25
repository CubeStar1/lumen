using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One saved plan in the library list.</summary>
    public sealed class PlanRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] TMP_Text dateText;
        [SerializeField] RoundedPicture thumbnail;
        [SerializeField] GameObject separator;

        public async void Bind(PlanSummary plan, bool last, Action onClick, Func<Awaitable<Texture2D>> loadThumbnail)
        {
            titleText.text = plan.Name;
            var floors = plan.LevelCount > 1 ? $"{Format.Floors(plan.LevelCount)} · " : "";
            detailText.text = $"{floors}{Format.Summary(plan.RoomCount, plan.Area)} · {Format.Size(plan.Width, plan.Depth)}";
            dateText.text = Format.Relative(plan.UpdatedAt);
            separator.SetActive(!last);
            thumbnail.Picture = null;
            button.onClick.AddListener(() => onClick());

            if (!plan.HasImage)
                return;
            var texture = await loadThumbnail();
            if (this == null || texture == null)
                return;
            thumbnail.Picture = texture;
            Appear.Play(thumbnail.gameObject);
        }
    }
}
