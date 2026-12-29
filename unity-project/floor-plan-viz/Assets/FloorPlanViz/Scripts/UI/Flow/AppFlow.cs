using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The app's navigation: Library → Plan detail → AR, with the menus, sheets and dialogs on top.</summary>
    public sealed class AppFlow : MonoBehaviour
    {
        const int MaxImageSize = 2048;
        const int MaxSheetSize = 4096;
        const int JpegQuality = 90;
        const float PollSeconds = 1.5f;

        static readonly string[] FurnishStages = { "Looking at the empty rooms", "Choosing furniture", "Arranging the rooms" };

        [SerializeField] ApiSettings apiSettings;
        [SerializeField] AppearanceKeeper appearance;
        [SerializeField] TextAsset samplePlan;
        [SerializeField] GameObject backdrop;
        [SerializeField] PageStack pages;
        [SerializeField] PageZoom zoom;
        [SerializeField] PlanStage stage;
        [SerializeField] GenerationScreen generation;
        [SerializeField] RequestRunner requests;
        [SerializeField] ArExperience ar;

        [SerializeField] LibraryScreen library;
        [SerializeField] PlanDetailScreen detail;
        [SerializeField] SettingsSheet settingsSheet;
        [SerializeField] PopoverMenu menu;
        [SerializeField] PromptDialog promptDialog;
        [SerializeField] PictureViewer pictureViewer;
        [SerializeField] CompassScreen compass;
        [SerializeField] Toast toast;

        PlanApiClient api;
        DrawingCache drawings;
        CoverStore covers;
        PortraitStore portraits;
        ChangePictures changePictures;
        LibraryArt art;
        AssistantFlow assistant;
        DirectionFlow direction;
        VastuFlow vastu;
        SunFlow sunlight;
        PhotoFlow photos;
        PlanDocument current;
        CancellationTokenSource libraryLoad;
        string libraryServer;
        bool isArFromLibrary;
        (ConnectionState state, string detail) connection = (ConnectionState.Checking, "Connecting…");

        void Awake()
        {
            Application.targetFrameRate = DisplayRefreshRate();
            api = new PlanApiClient(apiSettings);
            drawings = new DrawingCache(api);
            covers = new CoverStore(api, stage);
            portraits = new PortraitStore(stage);
            art = new LibraryArt(library, pages, covers, drawings, api, portraits, () => Sample().Geometry);
            changePictures = new ChangePictures(api, stage);
            assistant = new AssistantFlow(api, requests, detail, stage, changePictures, promptDialog, toast);
            direction = new DirectionFlow(api, requests, detail, compass, menu);
            vastu = new VastuFlow(api, requests, detail, direction, assistant);
            sunlight = new SunFlow(api, requests, detail, direction, assistant, menu, toast);
            photos = new PhotoFlow(api, detail, assistant, pictureViewer, promptDialog, toast);

            library.NewPlanRequested += ChooseNewPlan;
            library.SampleRequested += OpenSample;
            library.SettingsRequested += () => settingsSheet.Show(appearance.Choice, apiSettings.BaseUrl, connection.state, connection.detail);
            library.RefreshRequested += RefreshLibrary;
            library.PlanSelected += OpenSaved;
            library.PlanMenuRequested += ShowCardMenu;
            library.ArRequested += plan => ViewSavedInAr(plan.Id);

            detail.BackRequested += GoBack;
            pages.Held += ShrinkPlan;
            pages.Popped += LeavePlan;
            detail.MenuRequested += ShowPlanActions;
            detail.ArRequested += () =>
            {
                if (ar.IsActive)
                    ExitAr(toPlan: true);
                else
                    EnterAr(current, fromLibrary: false);
            };
            detail.Handling = ar;
            detail.FurnishRequested += FurnishLevel;
            detail.FurnitureMenuRequested += button =>
                menu.Show(button, new MenuAction("Remove suggested furniture", Icons.Delete, RemoveSuggestedFurniture, destructive: true));
            detail.LoadPicture = api.ImageAsync;
            detail.PictureOpened += picture => pictureViewer.Show(picture, current.Name);

            ar.CloseRequested += GoBack;
            ar.Placed += () => detail.IsWaiting = false;

            settingsSheet.LookChosen += choice => appearance.Choice = choice;
            settingsSheet.TestRequested += TestServer;
            settingsSheet.Closed += CloseSettings;
            Appearance.Changed += ChangeLook;
        }

        void Start()
        {
            ar.Exit();
            pages.Pop(animate: false);
            LeavePlan();
        }

        /// <summary>iOS caps apps at 30 fps unless asked otherwise; match the display instead (60 Hz, or 120 Hz on ProMotion).</summary>
        static int DisplayRefreshRate()
        {
            var rate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            return rate > 0 ? rate : 60;
        }

        void OnDestroy()
        {
            Appearance.Changed -= ChangeLook;
            libraryLoad?.Cancel();
            assistant.Close();
            drawings.Clear();
            covers.Clear();
            portraits.Clear();
        }

        /// <summary>Has what is a picture, rather than drawn by the page, made anew in the look the app has now.</summary>
        void ChangeLook()
        {
            stage.Repaint();
            if (backdrop.activeSelf && current == null)
                RefreshLibrary();
        }

        void ShowPages(bool visible)
        {
            backdrop.SetActive(visible);
            if (!visible)
                pages.HideAll();
        }

        /// <summary>Back to where the user came from: out of AR, or from a plan to the library.</summary>
        void GoBack()
        {
            if (ar.IsActive)
                ExitAr(toPlan: !isArFromLibrary);
            else
                ShowLibrary();
        }

        void ShowLibrary()
        {
            pages.Pop();
            ShrinkPlan();
            LeavePlan();
        }

        /// <summary>Has the plan's page go back into its card, or into the picture at the top of the library, with the model as it was last seen.</summary>
        void ShrinkPlan() =>
            zoom.Close(library.SourceOf(current?.Id, zoom.Source), detail.ShowsModel ? stage.Preview : null, detail.PicturePart);

        /// <summary>Back in the library: the plan and its model are let go, and the list is brought up to date where the user left it.</summary>
        void LeavePlan()
        {
            requests.Cancel();
            assistant.Close();
            direction.Close();
            vastu.Close();
            sunlight.Close();
            photos.Close();
            current = null;
            stage.Clear();
            RefreshLibrary();
        }

        /// <summary>Stops work on the library's pictures, as the stage they are taken on is needed.</summary>
        void PauseLibrary() => libraryLoad?.Cancel();

        async void RefreshLibrary()
        {
            PauseLibrary();
            libraryLoad = new CancellationTokenSource();
            var token = libraryLoad.Token;
            if (libraryServer != apiSettings.BaseUrl)
                library.Clear();
            libraryServer = apiSettings.BaseUrl;
            library.ShowLoading();
            SetConnection(ConnectionState.Checking, "Connecting…");
            try
            {
                var health = await api.HealthAsync(token);
                SetConnection(ConnectionState.Online, $"Connected · {health.Model}");
                var plans = await api.ListAsync(token);
                library.ShowPlans(plans);
                await art.FillAsync(plans, token);
            }
            catch (System.OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                SetConnection(ConnectionState.Offline, "Server offline");
                library.ShowUnavailable(error.Message);
            }
        }

        void SetConnection(ConnectionState state, string text)
        {
            connection = (state, text);
            settingsSheet.SetStatus(state, text);
        }

        void ChooseNewPlan(RectTransform button) =>
            menu.Show(button,
                new MenuAction("Single floor plan", Icons.Image, () => PickAndParse(ParseKind.Floor)),
                new MenuAction("Building, all on one sheet", Icons.Apartment, () => PickAndParse(ParseKind.Sheet)),
                new MenuAction("Building, a photo per floor", Icons.ImageSet, () => PickAndParse(ParseKind.Photos)),
                new MenuAction("Try the sample plan", Icons.Science, OpenSample));

        void OpenSample() => OpenDetail(PlanDocument.Sample(Sample()));

        PlanResponse Sample() => PlanJson.Deserialize<PlanResponse>(samplePlan.text);

        async void PickAndParse(ParseKind kind)
        {
            var images = await PickImages(kind);
            if (images.Count > 0)
                Parse(kind, images);
        }

        /// <summary>Sends the photos to be read while the 3D scene plays with the first of them, then shows the plan they become.</summary>
        async void Parse(ParseKind kind, List<Texture2D> images)
        {
            PauseLibrary();
            var jpegs = images.Select(image => image.EncodeToJPG(JpegQuality)).ToList();
            ShowPages(false);
            stage.Read(images[0]);
            void Release() => images.ForEach(Destroy);

            var title = kind == ParseKind.Floor ? "Reading your floor plan" : "Reading your building";
            await requests.Generate(title, null, (token, report) => ParseAsync(kind, jpegs, report, token), async saved =>
            {
                await Unveil(PlanDocument.From(saved));
                Release();
                toast.Show($"Saved as “{saved.Name}”", ToastKind.Success, "Rename", () => AskForName(saved.Id, current?.Name ?? saved.Name));
            }, () =>
            {
                Release();
                ShowPages(true);
                pages.Pop(animate: false);
                LeavePlan();
            });
        }

        /// <summary>Builds the finished plan in the 3D scene, then opens its page.</summary>
        async Awaitable Unveil(PlanDocument document)
        {
            var rooms = document.Plan.Geometry.Rooms.Where(r => !r.Outdoor).ToList();
            generation.ShowReady(document.Name, Format.Summary(rooms.Count, rooms.Sum(r => r.Area)));
            await stage.Finish(document.Plan.Geometry);
            ShowPages(true);
            OpenDetail(document, animate: false);
            generation.Close();
        }

        static async Awaitable<List<Texture2D>> PickImages(ParseKind kind)
        {
            if (kind == ParseKind.Photos)
                return await ImagePicker.PickManyAsync(MaxImageSize, "Choose a photo of each floor");
            var image = await ImagePicker.PickAsync(kind == ParseKind.Sheet ? MaxSheetSize : MaxImageSize);
            return image == null ? new List<Texture2D>() : new List<Texture2D> { image };
        }

        async Awaitable<SavedPlan> ParseAsync(ParseKind kind, List<byte[]> jpegs, Action<WorkProgress> report, CancellationToken token)
        {
            report(new WorkProgress(jpegs.Count > 1 ? $"Uploading {jpegs.Count} photos" : "Uploading your image", 0f));
            var job = await api.StartJobAsync(kind, jpegs, token);
            while (job.State == JobState.Running)
            {
                report(Progress(job));
                await Awaitable.WaitForSecondsAsync(PollSeconds, token);
                job = await api.JobAsync(job.Id, token);
            }
            if (job.State == JobState.Failed)
                throw new PlanApiException(job.Error ?? "The plan could not be read.");
            report(new WorkProgress("Building the model", 1f));
            return await api.GetAsync(job.PlanId, token);
        }

        static WorkProgress Progress(ParseJob job) =>
            new(job.Stage, job.Stages.Count == 0 ? null : job.StagesDone / (float)job.Stages.Count);

        /// <summary>Opens a plan's page at once, out of what was tapped, and fills it when the plan has come.</summary>
        async void OpenSaved(PlanSummary summary, IPageSource from)
        {
            if (requests.IsBusy)
                return;
            PauseLibrary();
            pages.Push();
            zoom.Open(from, library.StillOf(summary.Id));
            await requests.Run("Opening plan", token => api.GetAsync(summary.Id, token), saved => FillDetail(PlanDocument.From(saved)), () =>
            {
                pages.Pop();
                LeavePlan();
            });
        }

        void OpenDetail(PlanDocument document, bool animate = true)
        {
            PauseLibrary();
            pages.Push(animate);
            zoom.Open(null, null);
            FillDetail(document);
        }

        void FillDetail(PlanDocument document)
        {
            current = document;
            detail.Show(document);
            assistant.Open(document);
            vastu.Open(document);
            sunlight.Open(document);
            photos.Open(document);
        }

        void ShowCardMenu(PlanSummary plan, RectTransform button) =>
            menu.Show(button,
                new MenuAction("View in AR", Icons.ViewInAr, () => ViewSavedInAr(plan.Id)),
                RenameAction(plan.Id, plan.Name),
                DeleteAction(plan.Id, plan.Name));

        void ShowPlanActions(RectTransform button)
        {
            var actions = new List<MenuAction>
            {
                new("Versions", Icons.History, detail.OpenVersions, detail: current.Version.ToString()),
                RenameAction(current.Id, current.Name),
            };
            if (current.CanUndo)
                actions.Add(new MenuAction("Undo last change", Icons.Undo, () => assistant.Undo(current)));
            actions.Add(DeleteAction(current.Id, current.Name));
            menu.Show(button, actions.ToArray());
        }

        MenuAction RenameAction(string id, string name) => new("Rename", Icons.Edit, () => AskForName(id, name));

        MenuAction DeleteAction(string id, string name) =>
            new("Delete", Icons.Delete, () => promptDialog.Warn($"Delete “{name}”?", "The plan and its drawing will be gone for good.", "Delete",
                () => DeletePlan(id)), destructive: true);

        void AskForName(string id, string name) => promptDialog.Ask("Rename plan", name, "Save", chosen => RenamePlan(id, chosen));

        async void ViewSavedInAr(string id)
        {
            await requests.Run("Opening plan", token => api.GetAsync(id, token), saved => EnterAr(PlanDocument.From(saved), fromLibrary: true));
        }

        async void RenamePlan(string id, string name)
        {
            await requests.Run("Renaming", token => api.RenameAsync(id, name, token), saved =>
            {
                if (current?.Id == id)
                {
                    current.Name = saved.Name;
                    detail.SetName(saved.Name);
                }
                else
                    RefreshLibrary();
            });
        }

        async void DeletePlan(string id)
        {
            await requests.Run("Deleting", async token =>
            {
                await api.DeleteAsync(id, token);
                return true;
            }, _ =>
            {
                if (ar.IsActive)
                    ExitAr(toPlan: false);
                else
                {
                    pages.Pop();
                    zoom.Close(null, null, default);
                    LeavePlan();
                }
                drawings.Forget(id);
                covers.Forget(id);
                changePictures.Forget(id);
                toast.Show("Plan deleted", ToastKind.Success);
            });
        }

        async void FurnishLevel(int? level)
        {
            if (assistant.IsInTheWay())
                return;
            var document = current;
            var before = document.Furniture.Suggested;
            void Tell() => ToastWithUndo($"{FurnitureSummary.Pieces(document.Furniture.Suggested - before)} added", document);
            if (ar.IsActive)
            {
                await requests.Run("Furnishing the rooms", token => api.FurnishAsync(document.Id, level, token), saved =>
                {
                    document.Take(saved);
                    detail.Refresh(document);
                    assistant.Open(document);
                    Tell();
                });
                return;
            }
            ShowPages(false);
            stage.Rework(document.Plan.Geometry);
            await requests.Generate("Furnishing the rooms", FurnishStages, (token, _) => api.FurnishAsync(document.Id, level, token), async saved =>
            {
                document.Take(saved);
                await Unveil(document);
                Tell();
            }, () =>
            {
                ShowPages(true);
                OpenDetail(document, animate: false);
            });
        }

        async void RemoveSuggestedFurniture()
        {
            if (assistant.IsInTheWay())
                return;
            var document = current;
            await requests.Run("Removing furniture", token => api.RemoveSuggestionsAsync(document.Id, token), saved =>
            {
                document.Take(saved);
                detail.Refresh(document);
                assistant.Open(document);
                ToastWithUndo("Suggested furniture removed", document);
            });
        }

        /// <summary>Has the plan's page over the camera's view, once there is a surface for the model to stand on.</summary>
        void EnterAr(PlanDocument document, bool fromLibrary)
        {
            PauseLibrary();
            isArFromLibrary = fromLibrary;
            ShowPages(false);
            detail.Cut(true);
            detail.SetInAr(true);
            ar.Enter(document.Name);
            detail.IsWaiting = true;
            if (!fromLibrary)
                return;
            zoom.DropStill();
            FillDetail(document);
        }

        /// <param name="toPlan">Whether to go on to the plan's page, rather than to the library.</param>
        void ExitAr(bool toPlan)
        {
            detail.SetInAr(false);
            ar.Exit();
            detail.IsWaiting = false;
            ShowPages(true);
            if (toPlan)
            {
                pages.Push(animate: false);
                zoom.Open(null, null);
                zoom.IsFilled = true;
                return;
            }
            pages.Pop(animate: false);
            LeavePlan();
        }

        void ToastWithUndo(string message, PlanDocument document) =>
            toast.Show(message, ToastKind.Success, "Undo", () => assistant.Undo(document));

        async void TestServer(string url)
        {
            apiSettings.BaseUrl = url;
            settingsSheet.SetStatus(ConnectionState.Checking, "Checking…");
            try
            {
                var health = await api.HealthAsync(destroyCancellationToken);
                settingsSheet.SetStatus(ConnectionState.Online, $"Connected · {health.Model}");
            }
            catch (PlanApiException error)
            {
                settingsSheet.SetStatus(ConnectionState.Offline, error.Message);
            }
        }

        void CloseSettings(string url)
        {
            settingsSheet.SetVisible(false);
            apiSettings.BaseUrl = url;
            RefreshLibrary();
        }
    }
}
