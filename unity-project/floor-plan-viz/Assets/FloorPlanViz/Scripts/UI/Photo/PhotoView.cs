using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.AR;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Photos on a plan's page. The live model is the viewfinder: turned freely from outside, or walked through as in AR. Whatever it shows
    /// is what a photo is made of, and only when one is asked for.
    /// </summary>
    public sealed class PhotoView : MonoBehaviour
    {
        [SerializeField] StageWalk walk;
        [SerializeField] Shutter shutter;
        [SerializeField] GameObject walkControls;
        [SerializeField] PhotoPanel panel;
        [SerializeField] PhotoDetailPanel detailPanel;
        [SerializeField] PhotoFrame frame;
        [SerializeField] PhotoStrip homeStrip;
        [SerializeField] PhotoStrip roomStrip;

        IReadOnlyList<Photo> photos = Array.Empty<Photo>();
        string room;
        bool isTaking;

        /// <summary>Photos have been brought up, put away, or begun to be taken from somewhere else.</summary>
        public event Action Changed;

        /// <summary>The model is to be stood in; it is with <see cref="StandOn"/>.</summary>
        public event Action InsideRequested;

        public event Action RenderRequested;

        /// <summary>All of the photos are wanted, or a new one.</summary>
        public event Action TabRequested;

        /// <summary>A photo's pictures are wanted; they are given back with <see cref="SetPictures"/>.</summary>
        public event Action<Photo> Opened;

        public event Action<Photo> SaveRequested;
        public event Action<Photo> ShareRequested;
        public event Action<Photo> EnlargeRequested;
        public event Action<Photo> DeleteRequested;

        /// <summary>Whether a photo is being set up or looked at.</summary>
        public bool IsShown => isTaking || Current != null;

        /// <summary>Whether a view is being chosen, with nothing over the model.</summary>
        public bool IsChoosing => isTaking && Current == null;

        public bool IsInside => isTaking && shutter.IsInside;

        /// <summary>The photo on show, or null.</summary>
        public Photo Current { get; private set; }

        IEnumerable<PhotoStrip> Strips => new[] { homeStrip, roomStrip, panel.Strip };

        /// <summary>Fetches the picture of a photo for the lists of them.</summary>
        public Func<Photo, Awaitable<Texture2D>> Load
        {
            set
            {
                foreach (var strip in Strips)
                    strip.Load = value;
            }
        }

        /// <summary>The name of the room whose photos come first, or null for the whole home's.</summary>
        public string Room
        {
            set
            {
                room = value;
                List();
            }
        }

        /// <summary>Shows how a photo is coming along that was begun at this time, or that there is none.</summary>
        public void ShowWork(float? since, PhotoQuality quality = PhotoQuality.Standard) => shutter.ShowWork(since, quality);

        void Awake()
        {
            shutter.ModeChanged += ShowMode;
            shutter.RenderRequested += () => RenderRequested?.Invoke();
            detailPanel.CloseRequested += Return;
            detailPanel.AgainRequested += () => TabRequested?.Invoke();
            foreach (var strip in Strips)
            {
                strip.Picked += Open;
                strip.LinkFollowed += () => TabRequested?.Invoke();
            }
            frame.SaveRequested += () => SaveRequested?.Invoke(Current);
            frame.ShareRequested += () => ShareRequested?.Invoke(Current);
            frame.EnlargeRequested += () => EnlargeRequested?.Invoke(Current);
            frame.DeleteRequested += () => DeleteRequested?.Invoke(Current);
            ShowControls();
        }

        /// <summary>Lets the user choose a view. One that was being chosen already is kept.</summary>
        /// <param name="isInside">Whether to start from inside the model.</param>
        public void Begin(bool isInside)
        {
            PutAwayPhoto(cut: false);
            if (!isTaking)
            {
                isTaking = true;
                panel.Open();
                shutter.SetInside(isInside);
                if (isInside)
                    InsideRequested?.Invoke();
            }
            Tell();
        }

        /// <summary>Puts it all away, back to the plan; at once if <paramref name="cut"/>.</summary>
        public void Hide(bool cut)
        {
            var wasShown = IsShown;
            isTaking = false;
            StepOutside();
            PutAwayPhoto(cut);
            SetVisible(panel, false, cut);
            if (wasShown && !cut)
                Tell();
            else
                ShowControls();
        }

        /// <summary>Looks at the model from outside again, for when it is about to be replaced.</summary>
        public void StepOutside()
        {
            walk.End();
            shutter.SetInside(false);
            ShowControls();
        }

        /// <summary>Stands in a room of a level, or in its largest.</summary>
        public void StandOn(int level, RoomData room) => walk.Begin(level, room);

        public void SetPhotos(IReadOnlyList<Photo> all)
        {
            photos = all.Where(p => p.State == PhotoState.Done).ToList();
            List();
            if (Current != null && photos.All(p => p.Id != Current.Id))
                Return();
        }

        /// <summary>A room without photos of its own still has the home's to choose from.</summary>
        void List()
        {
            var own = room == null ? photos : photos.Where(p => p.Title == room).ToList();
            homeStrip.Show(photos);
            roomStrip.Show(own);
            panel.Strip.Show(own.Count > 0 ? own : photos);
        }

        public void Open(Photo photo)
        {
            Current = photo;
            frame.Open();
            detailPanel.Show(photo);
            Tell();
            Opened?.Invoke(photo);
        }

        public void SetPictures(Photo photo, Texture picture, Texture view)
        {
            if (Current == photo)
                frame.SetPictures(picture, view);
        }

        /// <summary>What the model shows now, as the thing to make a photo of.</summary>
        /// <param name="level">The only level on show from outside, as the server numbers it, or null.</param>
        public PhotoRequest Describe(FloorPlanModel model, int? level)
        {
            var wanted = new PhotoRequest
            {
                Style = panel.Style, Light = panel.Light, Quality = panel.Quality, Wishes = panel.Wishes, Level = level, Roofed = model.RoofVisible,
            };
            if (!walk.IsActive)
                return wanted;
            var (index, room) = walk.Whereabouts;
            (wanted.View, wanted.Level, wanted.Room) = (PhotoVantage.Inside, model.Levels[index].Index, room?.Id);
            return wanted;
        }

        void ShowMode()
        {
            if (IsInside)
                InsideRequested?.Invoke();
            else
                walk.End();
            Tell();
        }

        /// <summary>Puts away a photo that is being looked at.</summary>
        public void Close()
        {
            if (Current != null)
                Return();
        }

        /// <summary>From a photo back to where it was opened: choosing a view, or the plan.</summary>
        void Return()
        {
            if (!isTaking)
            {
                Hide(cut: false);
                return;
            }
            PutAwayPhoto(cut: false);
            Tell();
        }

        void PutAwayPhoto(bool cut)
        {
            Current = null;
            SetVisible(frame, false, cut);
            SetVisible(detailPanel, false, cut);
        }

        void Tell()
        {
            ShowControls();
            Changed?.Invoke();
        }

        void ShowControls()
        {
            shutter.gameObject.SetActive(IsChoosing);
            walkControls.SetActive(IsChoosing && IsInside);
        }

        static void SetVisible(AppScreen screen, bool visible, bool cut)
        {
            if (cut)
                screen.Cut(visible);
            else
                screen.SetVisible(visible);
        }
    }
}
