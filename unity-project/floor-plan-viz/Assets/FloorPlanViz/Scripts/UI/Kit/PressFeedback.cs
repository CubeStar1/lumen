using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Shrinks a control slightly while it is pressed.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float PressedScale = 0.96f;
        const float Response = 0.24f;

        Selectable selectable;
        float scale = 1f;
        float target = 1f;
        float speed;

        void Awake() => selectable = GetComponent<Selectable>();

        void OnEnable()
        {
            scale = target = 1f;
            speed = 0f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData _)
        {
            if (selectable == null || selectable.IsInteractable())
                target = PressedScale;
        }

        public void OnPointerUp(PointerEventData _) => target = 1f;

        public void OnPointerExit(PointerEventData _) => target = 1f;

        void Update()
        {
            if (scale == target)
                return;
            scale = Motion.Spring(scale, target, ref speed, Response, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(scale, target, speed, 0.0005f))
                (scale, speed) = (target, 0f);
            transform.localScale = Vector3.one * scale;
        }
    }
}
