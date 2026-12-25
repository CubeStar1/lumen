using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Names and areas written on the rooms of the 2D floor plan, wherever they fit.</summary>
    public sealed class PlanLabels : MonoBehaviour
    {
        const float Inset = 6f;
        const float MinHeight = 20f;
        const float AreaHeight = 36f;
        const float UnpickedAlpha = 0.4f;

        [SerializeField] PlanOutlineGraphic outline;
        [SerializeField] TMP_Text template;

        RowPool<TextMeshProUGUI> labels;

        void OnEnable()
        {
            outline.Arranged += Write;
            Write();
        }

        void OnDisable() => outline.Arranged -= Write;

        void Write()
        {
            if (outline.Level == null)
                return;
            labels ??= new RowPool<TextMeshProUGUI>((TextMeshProUGUI)template);
            labels.Show(outline.Level.Rooms, (label, room, _) =>
            {
                var corners = room.Polygon.Select(p => outline.Locate(p.ToVector2())).ToList();
                var size = corners.Aggregate(Vector2.Max) - corners.Aggregate(Vector2.Min) - Vector2.one * Inset * 2f;
                label.rectTransform.anchoredPosition = outline.Locate(room.Centroid.ToVector2());
                label.rectTransform.sizeDelta = size;
                var detail = outline.Verdicts != null && outline.Verdicts.TryGetValue(room, out var verdict) ? verdict.words : Format.Area(room.Area);
                label.text = size.y >= AreaHeight ? $"{RoomLabel.TitleCase(room.Name)}\n<size=85%><color=#6E6E73>{detail}" : RoomLabel.TitleCase(room.Name);
                label.enabled = size.y >= MinHeight && label.GetPreferredValues(label.text, float.MaxValue, float.MaxValue).x <= size.x;
                label.alpha = outline.Highlighted == null || ReferenceEquals(room, outline.Highlighted) ? 1f : UnpickedAlpha;
            });
        }
    }
}
