using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public readonly struct MenuAction
    {
        public readonly string Label;
        public readonly string Icon;
        public readonly bool Destructive;

        /// <summary>A few quiet words at the end of its line, or null.</summary>
        public readonly string Detail;
        public readonly Action Run;

        public MenuAction(string label, string icon, Action run, bool destructive = false, string detail = null)
        {
            Label = label;
            Icon = icon;
            Run = run;
            Destructive = destructive;
            Detail = detail;
        }
    }

    /// <summary>An iOS-style menu that grows out of the control it belongs to: below it where there is room, otherwise above.</summary>
    public sealed class PopoverMenu : AppScreen
    {
        const float Gap = 8f;
        const float ScreenMargin = 12f;

        static readonly Vector3[] Corners = new Vector3[4];

        [SerializeField] RectTransform origin;
        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform list;
        [SerializeField] MenuRow rowTemplate;
        [SerializeField] Button dismissArea;

        void Awake()
        {
            dismissArea.onClick.AddListener(() => SetVisible(false));
            rowTemplate.gameObject.SetActive(false);
        }

        public void Show(RectTransform anchor, params MenuAction[] actions)
        {
            foreach (Transform child in list)
            {
                if (child != rowTemplate.transform)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
            for (var i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                var row = Instantiate(rowTemplate, list);
                row.gameObject.SetActive(true);
                row.Bind(action, action.Destructive && i > 0, () =>
                {
                    // Gone at once, so it isn't in the picture that a dialog takes of the screen.
                    Cut(false);
                    action.Run();
                });
            }
            Replay();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            PlaceBy(anchor);
        }

        /// <summary>Leans the menu towards the middle of the screen, so it fits wherever its control is.</summary>
        void PlaceBy(RectTransform anchor)
        {
            var area = (RectTransform)origin.parent;
            anchor.GetWorldCorners(Corners);
            Vector2 min = area.InverseTransformPoint(Corners[0]);
            Vector2 max = area.InverseTransformPoint(Corners[2]);
            var side = Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, (min.x + max.x) / 2f);
            var x = Mathf.Lerp(min.x, max.x, side);
            var isBelow = min.y - Gap - panel.rect.height > area.rect.yMin;
            panel.pivot = new Vector2(Lean(side, x, area.rect, panel.rect.width), isBelow ? 1f : 0f);
            origin.localPosition = new Vector2(x, isBelow ? min.y - Gap : max.y + Gap);
        }

        /// <summary>How far along its width a menu should hang from <paramref name="x"/>: as wanted, unless it would run off the screen.</summary>
        public static float Lean(float wanted, float x, Rect area, float width)
        {
            var least = 1f - (area.xMax - ScreenMargin - x) / width;
            var most = (x - area.xMin - ScreenMargin) / width;
            return Mathf.Min(Mathf.Max(wanted, least), most);
        }
    }
}
