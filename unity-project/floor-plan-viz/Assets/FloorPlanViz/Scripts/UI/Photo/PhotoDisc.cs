using System;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A photo in a <see cref="PhotoReel"/>.</summary>
    public sealed class PhotoDisc : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] RoundedPicture picture;
        [SerializeField] Hoop ring;

        Action onPicked;

        public string Id { get; private set; }

        public Texture Picture
        {
            set => picture.Picture = value;
        }

        public Color Ink
        {
            set => ring.color = value;
        }

        void Awake() => button.onClick.AddListener(() => onPicked?.Invoke());

        public void Bind(Photo photo, bool isOpen, Action picked)
        {
            if (Id != photo.Id)
                Picture = null;
            (Id, onPicked) = (photo.Id, picked);
            ring.enabled = isOpen;
        }
    }
}
