using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A plan's page in AR. It is the same page with the camera's view of the room for a picture, in which the model stands, and with its controls
    /// where they can be reached while the device is held up.
    /// </summary>
    public sealed partial class PlanDetailScreen
    {
        /// <summary>Whether the page lies over the camera's view.</summary>
        public bool IsInAr { get; private set; }

        /// <summary>What moves the model about in the room.</summary>
        public IModelHandling Handling
        {
            set => preview.Handling = value;
        }

        /// <summary>Whether the page keeps out of sight until the model has been set down.</summary>
        public bool IsWaiting
        {
            set
            {
                var group = GetComponent<CanvasGroup>();
                (group.alpha, group.blocksRaycasts) = (value ? 0f : 1f, !value);
            }
        }

        /// <summary>Puts the page over the camera's view, or back over its own picture, with the same tab open.</summary>
        public void SetInAr(bool value)
        {
            photos.StepOutside();
            IsInAr = value;
            transform.localScale = Vector3.one;
            edge.SetActive(!value);
            stageBar.IsInAr = photos.IsInAr = roomPanel.IsInAr = modelMenu.IsInAr = value;
            layout.IsInAr = value;
            preview.Renew();
            if (shown == null)
                return;
            ViewPicker.Select((int)View.Model);
            ShowView();
            Redress();
        }
    }
}
