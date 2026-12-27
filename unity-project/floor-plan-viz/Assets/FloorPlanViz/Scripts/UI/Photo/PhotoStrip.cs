using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A plan's photos under a heading, with a link to go on to more.</summary>
    public sealed class PhotoStrip : MonoBehaviour
    {
        [SerializeField] PhotoThumb template;
        [SerializeField] GameObject grid;
        [SerializeField] Button linkButton;
        [SerializeField] TMP_Text linkText;

        [Tooltip("What the link always says. Left empty, it offers the photos there was no room for.")]
        [SerializeField] string link;

        [Tooltip("The most photos to show.")]
        [SerializeField] int limit = int.MaxValue;

        RowPool<PhotoThumb> thumbs;

        public event Action<Photo> Picked;
        public event Action LinkFollowed;

        /// <summary>Fetches the picture of a photo, or null if it can't be had.</summary>
        public Func<Photo, Awaitable<Texture2D>> Load { private get; set; }

        void Awake() => linkButton.onClick.AddListener(() => LinkFollowed?.Invoke());

        public void Show(IReadOnlyList<Photo> photos)
        {
            var hasLink = !string.IsNullOrEmpty(link);
            gameObject.SetActive(photos.Count > 0 || hasLink);
            grid.SetActive(photos.Count > 0);
            linkButton.gameObject.SetActive(hasLink || photos.Count > limit);
            linkText.text = hasLink ? link : $"See all {photos.Count}";
            thumbs ??= new RowPool<PhotoThumb>(template);
            thumbs.Show(photos.Take(limit).ToList(), (thumb, photo, _) =>
            {
                thumb.Bind(photo, () => Picked?.Invoke(photo));
                Fill(thumb, photo);
            });
        }

        async void Fill(PhotoThumb thumb, Photo photo)
        {
            try
            {
                var picture = await Load(photo);
                if (thumb != null && thumb.Id == photo.Id)
                    thumb.Picture = picture;
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
