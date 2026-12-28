using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The app's one switch between choices, a page's tabs included: a round track with a thumb that slides to the one that is selected.</summary>
    public sealed class SegmentedControl : MonoBehaviour
    {
        const float SlideResponse = 0.32f;

        [SerializeField] RectTransform track;
        [SerializeField] Button segmentTemplate;
        [SerializeField] RectTransform thumb;
        [SerializeField] Color ink = Color.black;

        readonly List<(RectTransform rect, TMP_Text label)> segments = new();
        Vector2 speed;
        bool isPlaced;
        float dusk;

        public event Action<int> Changed;

        public int Selected { get; private set; }

        /// <summary>How smoky the glass of the track has gone, which its words answer by turning white.</summary>
        public float Dusk
        {
            set
            {
                dusk = value;
                foreach (var (_, label) in segments)
                    label.color = GlassInk.Over(ink, dusk);
            }
        }

        public void SetSegments(IReadOnlyList<string> labels, int selected)
        {
            segmentTemplate.gameObject.SetActive(false);
            foreach (var (rect, _) in segments)
                Destroy(rect.gameObject);
            segments.Clear();

            for (var i = 0; i < labels.Count; i++)
            {
                var button = Instantiate(segmentTemplate, track);
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<TMP_Text>();
                label.text = labels[i];
                var index = i;
                button.onClick.AddListener(() => Select(index, notify: true));
                segments.Add(((RectTransform)button.transform, label));
            }
            isPlaced = false;
            Select(selected);
        }

        public void Select(int index, bool notify = false)
        {
            Selected = Mathf.Clamp(index, 0, Mathf.Max(0, segments.Count - 1));
            for (var i = 0; i < segments.Count; i++)
            {
                var chosen = i == Selected;
                segments[i].label.color = GlassInk.Over(ink, dusk);
                segments[i].label.fontWeight = chosen ? FontWeight.SemiBold : FontWeight.Medium;
            }
            if (notify)
                Changed?.Invoke(Selected);
        }

        void LateUpdate()
        {
            if (segments.Count == 0)
                return;
            var target = segments[Selected].rect;
            var goal = (Vector2)target.localPosition + target.rect.center;
            if (thumb.sizeDelta != target.rect.size)
            {
                thumb.sizeDelta = target.rect.size;
                isPlaced = false;
            }
            var current = (Vector2)thumb.localPosition;
            if (!isPlaced)
            {
                isPlaced = target.rect.width > 0f;
                (current, speed) = (goal, Vector2.zero);
            }
            if ((Vector2)thumb.localPosition == goal)
                return;
            var delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            current.x = Motion.Spring(current.x, goal.x, ref speed.x, SlideResponse, delta);
            current.y = Motion.Spring(current.y, goal.y, ref speed.y, SlideResponse, delta);
            thumb.localPosition = (current - goal).sqrMagnitude < 0.01f ? goal : current;
        }
    }
}
