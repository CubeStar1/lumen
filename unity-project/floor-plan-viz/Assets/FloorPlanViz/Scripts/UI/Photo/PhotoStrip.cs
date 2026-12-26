using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A plan's photos under a heading, or nothing at all while it has none.</summary>
    public sealed class PhotoStrip : MonoBehaviour
    {
        [SerializeField] PhotoThumb template;
        [SerializeField] TMP_Text countText;

        RowPool<PhotoThumb> thumbs;

        public event Action<Photo> Picked;

        /// <summary>Fetches the picture of a photo, or null if it can't be had.</summary>
        public Func<Photo, Awaitable<Texture2D>> Load { private get; set; }

        public void Show(IReadOnlyList<Photo> photos)
        {
            gameObject.SetActive(photos.Count > 0);
            countText.text = photos.Count.ToString();
            thumbs ??= new RowPool<PhotoThumb>(template);
            thumbs.Show(photos, (thumb, photo, _) =>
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
