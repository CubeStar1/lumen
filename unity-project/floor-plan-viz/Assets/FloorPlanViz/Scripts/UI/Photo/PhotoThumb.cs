using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A photo in a list of them. One from before the plan was last changed says so.</summary>
    public sealed class PhotoThumb : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] RoundedPicture picture;
        [SerializeField] TMP_Text nameText;
        [SerializeField] GameObject outdated;

        Action onPicked;

        public string Id { get; private set; }

        public Texture Picture
        {
            set => picture.Picture = value;
        }

        void Awake() => button.onClick.AddListener(() => onPicked?.Invoke());

        public void Bind(Photo photo, Action picked)
        {
            if (Id != photo.Id)
                Picture = null;
            Id = photo.Id;
            onPicked = picked;
            nameText.text = photo.Title;
            outdated.SetActive(!photo.IsCurrent);
        }
    }
}
