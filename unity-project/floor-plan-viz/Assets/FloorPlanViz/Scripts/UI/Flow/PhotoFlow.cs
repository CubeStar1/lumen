using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Sharing;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Photos of the open plan: has one made of what the model shows when the user asks for it, and only then, as each costs money. It
    /// carries on in the background and is announced when it is done.
    /// </summary>
    public sealed class PhotoFlow
    {
        const int Pixels = 1300000;
        const int JpegQuality = 95;
        const float PollSeconds = 1f;
        const int ToleratedMisses = 5;
        const string Album = "Lumen";

        readonly PlanApiClient api;
        readonly PlanDetailScreen detail;
        readonly AssistantFlow assistant;
        readonly PictureViewer viewer;
        readonly PromptDialog promptDialog;
        readonly Toast toast;
        readonly PhotoCache cache;

        PlanDocument document;
        CancellationTokenSource open;
        bool isBusy;

        PhotoView View => detail.Photos;

        public PhotoFlow(PlanApiClient api, PlanDetailScreen detail, AssistantFlow assistant, PictureViewer viewer, PromptDialog promptDialog, Toast toast)
        {
            (this.api, this.detail, this.assistant, this.viewer) = (api, detail, assistant, viewer);
            (this.promptDialog, this.toast) = (promptDialog, toast);
            cache = new PhotoCache(api);
            View.Load = photo => cache.GetAsync(document.Id, photo.Id, false, open.Token);
            View.RenderRequested += Take;
            View.Opened += ShowPictures;
            View.SaveRequested += Save;
            View.ShareRequested += Share;
            View.EnlargeRequested += Enlarge;
            View.DeleteRequested += AskToDelete;
            assistant.PlanChanged += () => Refresh();
        }

        public void Open(PlanDocument opened)
        {
            Close();
            document = opened;
            open = new CancellationTokenSource();
            Refresh(picksUp: true);
        }

        public void Close()
        {
            View.SetPhotos(Array.Empty<Photo>());
            View.Hide(cut: true);
            View.ShowWork(null);
            open?.Cancel();
            open = null;
            document = null;
            isBusy = false;
            cache.Clear();
        }

        /// <summary>Brings the list of photos up to date without getting in the way.</summary>
        /// <param name="picksUp">Whether to carry on waiting for a photo that was begun earlier.</param>
        async void Refresh(bool picksUp = false)
        {
            if (document is not { IsSaved: true } asked)
                return;
            var token = open.Token;
            await Quietly(async () =>
            {
                var photos = await api.PhotosAsync(asked.Id, token);
                View.SetPhotos(photos);
                if (picksUp && !isBusy && photos.FirstOrDefault(p => p.State == PhotoState.Running) is { } running)
                    await Follow(asked, running, token);
            }, isSilent: true);
        }

        async void Take()
        {
            if (isBusy)
                return;
            isBusy = true;
            var (asked, token, origin) = (document, open.Token, View.Current);
            var wanted = detail.DescribePhoto();
            View.ShowWork(Time.realtimeSinceStartup, wanted.Quality);
            await Quietly(async () =>
            {
                var jpeg = origin == null ? await detail.CapturePhoto(Pixels, token) : await ViewOf(asked, origin, token);
                if (!asked.IsSaved)
                    await assistant.SaveSample();
                token.ThrowIfCancellationRequested();
                if (asked.IsSaved)
                    await Follow(asked, await api.TakePhotoAsync(asked.Id, wanted, jpeg, token), token, origin);
            });
            if (token.IsCancellationRequested)
                return;
            isBusy = false;
            View.ShowWork(null);
        }

        /// <summary>The view that a photo was made from, to make another of it.</summary>
        async Awaitable<byte[]> ViewOf(PlanDocument asked, Photo photo, CancellationToken token) =>
            await cache.GetAsync(asked.Id, photo.Id, true, token) is { } view ? view.EncodeToJPG(JpegQuality) : throw new PlanApiException("Couldn't load the photo.");

        /// <summary>Waits for a photo to be finished, then shows it, or tells of it if the user has moved on to something else.</summary>
        async Awaitable Follow(PlanDocument asked, Photo photo, CancellationToken token, Photo origin = null)
        {
            isBusy = true;
            View.ShowWork(Time.realtimeSinceStartup, photo.Quality);
            var misses = 0;
            while (photo.State == PhotoState.Running)
            {
                await Awaitable.WaitForSecondsAsync(PollSeconds, token);
                try
                {
                    photo = await api.PhotoAsync(asked.Id, photo.Id, token);
                    misses = 0;
                }
                catch (PlanApiException) when (++misses < ToleratedMisses)
                {
                }
            }
            isBusy = false;
            View.ShowWork(null);
            if (photo.State == PhotoState.Failed)
                throw new PlanApiException(photo.Error ?? "The photo could not be made.");
            View.SetPhotos(await api.PhotosAsync(asked.Id, token));
            if (View.IsChoosing || (origin != null && View.Current?.Id == origin.Id))
                View.Open(photo);
            else
                toast.Show("Your photo is ready", ToastKind.Success, "View", () => OpenIfHere(asked, photo));
        }

        void OpenIfHere(PlanDocument asked, Photo photo)
        {
            if (document == asked)
                View.Open(photo);
        }

        async void ShowPictures(Photo photo)
        {
            var (id, token) = (document.Id, open.Token);
            await Quietly(async () =>
            {
                var picture = await cache.GetAsync(id, photo.Id, false, token);
                if (picture == null)
                    throw new PlanApiException("Couldn't load the photo.");
                View.SetPictures(photo, picture, null);
                View.SetPictures(photo, picture, await cache.GetAsync(id, photo.Id, true, token));
            });
        }

        async void Save(Photo photo) => await WithPicture(photo, picture =>
            NativeGallery.SaveImageToGallery(picture.EncodeToJPG(JpegQuality), Album, $"{FileName(photo)}.jpg", (isSaved, _) =>
                toast.Show(isSaved ? "Saved to Photos" : "Couldn't save to Photos. Check the app's access in Settings.", isSaved ? ToastKind.Success : ToastKind.Error)));

        async void Share(Photo photo) => await WithPicture(photo, picture =>
        {
            var path = Path.Combine(Application.temporaryCachePath, $"{FileName(photo)}.jpg");
            File.WriteAllBytes(path, picture.EncodeToJPG(JpegQuality));
            ShareSheet.Share(path);
        });

        async void Enlarge(Photo photo) => await WithPicture(photo, picture => viewer.Show(picture, photo.Title));

        async Awaitable WithPicture(Photo photo, Action<Texture2D> use)
        {
            var (id, token) = (document.Id, open.Token);
            await Quietly(async () =>
            {
                if (await cache.GetAsync(id, photo.Id, false, token) is { } picture)
                    use(picture);
            });
        }

        void AskToDelete(Photo photo) =>
            promptDialog.Warn("Delete this photo?", "Making it again would cost another render.", "Delete", () => Delete(photo));

        async void Delete(Photo photo)
        {
            var (id, token) = (document.Id, open.Token);
            await Quietly(async () =>
            {
                await api.DeletePhotoAsync(id, photo.Id, token);
                View.SetPhotos(await api.PhotosAsync(id, token));
            });
        }

        string FileName(Photo photo) =>
            string.Concat($"{document.Name} - {photo.Title}".Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));

        /// <summary>Does something that ends without a word when the plan is closed, and with an error message when it fails.</summary>
        async Awaitable Quietly(Func<Awaitable> work, bool isSilent = false)
        {
            try
            {
                await work();
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                if (!isSilent)
                    toast.Show(error.Message, ToastKind.Error);
            }
        }
    }
}
