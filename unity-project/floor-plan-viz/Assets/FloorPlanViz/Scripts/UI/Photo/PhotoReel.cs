using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The live view and the latest photos as a row of small round pictures, with a ring around the one on show.</summary>
    public sealed class PhotoReel : MonoBehaviour
    {
        public const int Most = 4;
        const int MostOnPhone = 3;

        [SerializeField] GlassPanel sheet;
        [SerializeField] Button liveButton;
        [SerializeField] Hoop liveRing;
        [SerializeField] PhotoDisc template;

        IReadOnlyList<Photo> photos = Array.Empty<Photo>();
        RowPool<PhotoDisc> discs;
        readonly List<PhotoDisc> shown = new();
        Photo current;
        bool isNarrow;

        public event Action LivePicked;
        public event Action<Photo> Picked;

        /// <summary>Fetches the picture of a photo, or null if it can't be had.</summary>
        public Func<Photo, Awaitable<Texture2D>> Load { private get; set; }

        /// <summary>Whether there is only a phone's width for them.</summary>
        public bool IsNarrow
        {
            set
            {
                if (isNarrow == value)
                    return;
                isNarrow = value;
                List();
            }
        }

        void Awake() => liveButton.onClick.AddListener(() => LivePicked?.Invoke());

        /// <param name="all">The photos, those to show first in front.</param>
        /// <param name="open">The one that is being looked at, or null for the live view.</param>
        public void Show(IReadOnlyList<Photo> all, Photo open)
        {
            (photos, current) = (all, open);
            List();
        }

        /// <summary>The first photos there is room for, with the one that is open always among them.</summary>
        public static List<Photo> Choose(IReadOnlyList<Photo> all, Photo open, int most)
        {
            var chosen = all.Take(most).ToList();
            if (open != null && all.Any(p => p.Id == open.Id) && chosen.All(p => p.Id != open.Id))
                chosen[^1] = open;
            return chosen;
        }

        void List()
        {
            discs ??= new RowPool<PhotoDisc>(template);
            shown.Clear();
            discs.Show(Choose(photos, current, isNarrow ? MostOnPhone : Most), (disc, photo, _) =>
            {
                disc.Bind(photo, photo.Id == current?.Id, () => Picked?.Invoke(photo));
                shown.Add(disc);
                Fill(disc, photo);
            });
            liveRing.enabled = current == null;
        }

        async void Fill(PhotoDisc disc, Photo photo)
        {
            try
            {
                var picture = await Load(photo);
                if (disc != null && disc.Id == photo.Id)
                    disc.Picture = picture;
            }
            catch (OperationCanceledException)
            {
            }
        }

        void LateUpdate()
        {
            var ink = GlassInk.Over(Theme.Brand, sheet.Dusk);
            liveRing.color = ink;
            foreach (var disc in shown)
                disc.Ink = ink;
        }
    }
}
