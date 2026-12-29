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
        [SerializeField] PhotoFrame frame;
        [SerializeField] PhotoStrip roomStrip;

        IReadOnlyList<Photo> photos = Array.Empty<Photo>();
        List<Photo> ordered = new();
        string room;
        bool isTaking;
        bool wantsInside;

        /// <summary>Photos have been brought up, put away, or begun to be taken from somewhere else.</summary>
        public event Action Changed;

        /// <summary>There are other photos than before.</summary>
        public event Action Listed;

        /// <summary>The model is to be stood in; it is with <see cref="StandOn"/>.</summary>
        public event Action InsideRequested;

        public event Action RenderRequested;

        /// <summary>The tab for photos is wanted.</summary>
        public event Action TabRequested;

        /// <summary>A photo's pictures are wanted; they are given back with <see cref="SetPictures"/>.</summary>
        public event Action<Photo> Opened;

        public event Action<Photo> SaveRequested;
        public event Action<Photo> ShareRequested;
        public event Action<Photo> EnlargeRequested;
        public event Action<Photo> DeleteRequested;

        /// <summary>Whether a photo is being set up or looked at.</summary>
        public bool IsShown => isTaking || Current != null;

        /// <summary>Whether the tab for photos has been set up.</summary>
        public bool IsOpen => isTaking;

        /// <summary>Whether a view is being chosen, with nothing over the model.</summary>
        public bool IsChoosing => isTaking && Current == null;

        public bool IsInside => isTaking && shutter.IsInside;

        /// <summary>The photo on show, or null.</summary>
        public Photo Current { get; private set; }

        /// <summary>What fills the picture while a photo is on show: the photo, the view it was made from, and how much that shows of it.</summary>
        public (Texture photo, Texture view, float split) Picture => Current == null ? default : (frame.Picture, frame.View, frame.Split);

        /// <summary>The finished photos of the plan, the latest first.</summary>
        public IReadOnlyList<Photo> All => photos;

        /// <summary>Whether there is only a phone's width for the bar under the picture.</summary>
        public bool IsNarrow
        {
            set => shutter.Reel.IsNarrow = value;
        }

        /// <summary>Whether the page is over the camera's view of the room.</summary>
        public bool IsInAr
        {
            set
            {
                walk.IsOnFoot = false;
                shutter.IsInAr = value;
                ShowControls();
            }
        }

        /// <summary>Whether the inside is walked on the viewer's own feet rather than with the thumbs.</summary>
        public bool IsOnFoot
        {
            set
            {
                walk.IsOnFoot = value;
                if (IsInside)
                    InsideRequested?.Invoke();
                ShowControls();
            }
        }

        IEnumerable<PhotoStrip> Strips => new[] { roomStrip, panel.Strip };

        public Func<Photo, Awaitable<Texture2D>> LoadPicture { get; private set; }

        /// <summary>Fetches the picture of a photo for the lists of them.</summary>
        public Func<Photo, Awaitable<Texture2D>> Load
        {
            set
            {
                LoadPicture = shutter.Reel.Load = value;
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
            shutter.Prepare();
            shutter.ModeChanged += ShowMode;
            shutter.RenderRequested += () =>
            {
                if (Current is { IsCurrent: false })
                    Close();
                else
                    RenderRequested?.Invoke();
            };
            shutter.Reel.LivePicked += Close;
            shutter.Reel.Picked += Open;
            foreach (var strip in Strips)
            {
                strip.Picked += Open;
                strip.LinkFollowed += () => TabRequested?.Invoke();
            }
            panel.CompareRequested += () =>
            {
                frame.ToggleComparison();
                ShowReady();
            };
            panel.SaveRequested += () => SaveRequested?.Invoke(Current);
            panel.ShareRequested += () => ShareRequested?.Invoke(Current);
            panel.EnlargeRequested += () => EnlargeRequested?.Invoke(Current);
            panel.DeleteRequested += () => DeleteRequested?.Invoke(Current);
            ShowControls();
        }

        /// <summary>Lets the user choose a view. One that was being chosen already is kept, and so is a photo that is on show.</summary>
        /// <param name="isInside">Whether to start from inside the model.</param>
        public void Begin(bool isInside)
        {
            isInside |= wantsInside;
            wantsInside = false;
            if (!isTaking)
            {
                isTaking = true;
                panel.Open();
                panel.Show(Current);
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
            if (Current != null)
            {
                if (photos.FirstOrDefault(p => p.Id == Current.Id) is { } same)
                    Current = same;
                else
                    Close();
            }
            Listed?.Invoke();
        }

        /// <summary>The room's own photos come first, then the others.</summary>
        void List()
        {
            var own = room == null ? photos : photos.Where(p => p.Title == room).ToList();
            roomStrip.Show(own);
            ordered = own.Concat(photos.Except(own)).ToList();
            panel.Strip.Show(ordered.Count > PhotoReel.Most ? ordered : Array.Empty<Photo>());
            shutter.Reel.Show(ordered, Current);
        }

        /// <summary>Shows a photo on the tab for them, which is opened for it.</summary>
        public void Open(Photo photo)
        {
            Current = photo;
            if (!isTaking)
                TabRequested?.Invoke();
            Current = photo;
            frame.Open();
            panel.Show(photo);
            ShowReady();
            List();
            Tell();
            Opened?.Invoke(photo);
        }

        /// <summary>Goes along the photos, round from the last to the first.</summary>
        public void Step(int by)
        {
            var index = ordered.FindIndex(p => p.Id == Current.Id);
            Open(ordered[(index + by + ordered.Count) % ordered.Count]);
        }

        public void SetPictures(Photo photo, Texture picture, Texture view)
        {
            if (Current?.Id != photo.Id)
                return;
            frame.SetPictures(picture, view);
            ShowReady();
        }

        void ShowReady() => panel.SetReady(frame.Picture != null, frame.View != null, frame.IsComparing);

        /// <summary>How the next photo is to look, before it is said of what.</summary>
        PhotoRequest Wanted => new() { Style = panel.Style, Light = panel.Light, Quality = panel.Quality, Wishes = panel.Wishes };

        /// <summary>Another photo of the same view as the one on show.</summary>
        /// <param name="level">The level it was taken on, as the server numbers it, or null for the whole building.</param>
        /// <param name="roomId">The room it was taken in, or null.</param>
        public PhotoRequest DescribeAgain(int? level, string roomId)
        {
            var wanted = Wanted;
            (wanted.View, wanted.Level, wanted.Room) = (Current.View, level, roomId);
            return wanted;
        }

        /// <summary>What the model shows now, as the thing to make a photo of.</summary>
        /// <param name="level">The only level on show from outside, as the server numbers it, or null.</param>
        public PhotoRequest Describe(FloorPlanModel model, int? level)
        {
            var wanted = Wanted;
            (wanted.Level, wanted.Roofed) = (level, model.RoofVisible);
            if (!walk.IsActive)
                return wanted;
            var (index, room) = walk.Whereabouts;
            (wanted.View, wanted.Level, wanted.Room) = (PhotoVantage.Inside, model.Levels[index].Index, room?.Id);
            return wanted;
        }

        void ShowMode()
        {
            if (!isTaking)
            {
                wantsInside = shutter.IsInside;
                TabRequested?.Invoke();
                return;
            }
            if (IsInside)
                InsideRequested?.Invoke();
            else
                walk.End();
            Tell();
        }

        /// <summary>From a photo back to the live view.</summary>
        public void Close()
        {
            if (Current == null)
                return;
            PutAwayPhoto(cut: false);
            panel.Show(null);
            Tell();
        }

        void PutAwayPhoto(bool cut)
        {
            Current = null;
            frame.Clear();
            SetVisible(frame, false, cut);
            shutter.Reel.Show(ordered, null);
        }

        void Tell()
        {
            ShowControls();
            Changed?.Invoke();
        }

        void ShowControls()
        {
            shutter.Show(isTaking, Current);
            walkControls.SetActive(IsChoosing && IsInside && !walk.IsOnFoot);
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
