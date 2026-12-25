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

        static readonly string[] EditStages = { "Sending your change", "Updating the plan", "Rebuilding the model" };
        static readonly string[] FurnishStages = { "Looking at the empty rooms", "Choosing furniture", "Arranging the rooms" };

        [SerializeField] ApiSettings apiSettings;
        [SerializeField] TextAsset samplePlan;
        [SerializeField] GameObject backdrop;
        [SerializeField] PageStack pages;
        [SerializeField] PictureFlight flight;
        [SerializeField] PlanStage stage;
        [SerializeField] GenerationScreen generation;
        [SerializeField] RequestRunner requests;
        [SerializeField] ArExperience ar;

        [SerializeField] LibraryScreen library;
        [SerializeField] PlanDetailScreen detail;
        [SerializeField] ArHud hud;
        [SerializeField] EditSheet editSheet;
        [SerializeField] SettingsSheet settingsSheet;
        [SerializeField] PopoverMenu menu;
        [SerializeField] PromptDialog promptDialog;
        [SerializeField] PictureViewer pictureViewer;
        [SerializeField] Toast toast;

        PlanApiClient api;
        DrawingCache drawings;
        CoverStore covers;
        LibraryArt art;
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
            art = new LibraryArt(library, pages, covers, drawings);

            library.NewPlanRequested += ChooseNewPlan;
            library.SampleRequested += OpenSample;
            library.SettingsRequested += () => settingsSheet.Show(apiSettings.BaseUrl, connection.state, connection.detail);
            library.RefreshRequested += RefreshLibrary;
            library.PlanSelected += OpenSaved;
            library.PlanMenuRequested += ShowCardMenu;

            detail.BackRequested += ShowLibrary;
            pages.Popped += LeavePlan;
            detail.MoreRequested += ShowPlanActions;
            detail.EditRequested += editSheet.Show;
            detail.ViewRequested += () => EnterAr(current, fromLibrary: false);
            detail.FurnishRequested += FurnishLevel;
            detail.FurnitureMenuRequested += button =>
                menu.Show(button, new MenuAction("Remove suggested furniture", Icons.Delete, RemoveSuggestedFurniture, destructive: true));
            detail.LoadPicture = api.ImageAsync;
            detail.PictureOpened += picture => pictureViewer.Show(picture, current.Name);

            ar.CloseRequested += ExitAr;
            ar.EditRequested += editSheet.Show;
            editSheet.Submitted += ApplyEdit;
            editSheet.Cancelled += () => editSheet.SetVisible(false);

            settingsSheet.TestRequested += TestServer;
            settingsSheet.Closed += CloseSettings;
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
            libraryLoad?.Cancel();
            drawings.Clear();
            covers.Clear();
        }

        void ShowPages(bool visible)
        {
            backdrop.SetActive(visible);
            if (!visible)
                pages.HideAll();
        }

        /// <summary>Back to the library. The model shrinks into its card where both can be seen; otherwise the page slides away.</summary>
        void ShowLibrary()
        {
            var card = detail.ShowsModel ? library.CardWithModelInView(current.Id) : null;
            pages.Pop(fade: card != null);
            if (card != null)
                flight.Begin(stage.Preview, card.PictureArea, detail.PictureArea);
            LeavePlan();
        }

        /// <summary>Back in the library: the plan and its model are let go, and the list is brought up to date where the user left it.</summary>
        void LeavePlan()
        {
            requests.Cancel();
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

        void OpenSample() => OpenDetail(PlanDocument.Sample(PlanJson.Deserialize<PlanResponse>(samplePlan.text)));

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

        async void OpenSaved(PlanSummary summary)
        {
            await requests.Run("Opening plan", token => api.GetAsync(summary.Id, token),
                saved => OpenDetail(PlanDocument.From(saved)));
        }

        /// <summary>Opens a plan's page. Its picture grows out of its card where there is one in view; otherwise the page slides in.</summary>
        void OpenDetail(PlanDocument document, bool animate = true)
        {
            PauseLibrary();
            current = document;
            var card = animate ? library.CardWithModelInView(document.Id) : null;
            pages.Push(animate, fade: card != null);
            detail.Show(document, card != null ? card.Cover : null);
            if (card != null)
                flight.Begin(card.Cover, card.PictureArea, detail.PictureArea);
        }

        void ShowCardMenu(PlanSummary plan, RectTransform button) =>
            menu.Show(button,
                new MenuAction("View in AR", Icons.ViewInAr, () => ViewSavedInAr(plan.Id)),
                RenameAction(plan.Id, plan.Name),
                DeleteAction(plan.Id, plan.Name));

        void ShowPlanActions(RectTransform button)
        {
            var actions = new List<MenuAction> { RenameAction(current.Id, current.Name), DeleteAction(current.Id, current.Name) };
            if (current.Previous != null)
                actions.Insert(0, new MenuAction("Undo last change", Icons.Undo, () => Undo(current)));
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
                pages.Pop();
                LeavePlan();
                drawings.Forget(id);
                covers.Forget(id);
                toast.Show("Plan deleted", ToastKind.Success);
            });
        }

        async void FurnishLevel(int? level)
        {
            var document = current;
            var before = document.Furniture.Suggested;
            ShowPages(false);
            stage.Rework(document.Plan.Geometry);
            await requests.Generate("Furnishing the rooms", FurnishStages, (token, _) => api.FurnishAsync(document.Id, level, token), async saved =>
            {
                document.Change(saved.Plan);
                await Unveil(document);
                ToastWithUndo($"{FurnitureSummary.Pieces(document.Furniture.Suggested - before)} added", document);
            }, () =>
            {
                ShowPages(true);
                OpenDetail(document, animate: false);
            });
        }

        async void RemoveSuggestedFurniture()
        {
            var document = current;
            await requests.Run("Removing furniture", token => api.RemoveSuggestionsAsync(document.Id, token), saved =>
            {
                document.Change(saved.Plan);
                detail.Refresh(document);
                ToastWithUndo("Suggested furniture removed", document);
            });
        }

        void EnterAr(PlanDocument document, bool fromLibrary)
        {
            PauseLibrary();
            current = document;
            isArFromLibrary = fromLibrary;
            ShowPages(false);
            stage.Clear();
            hud.SetVisible(true);
            ar.Enter(current);
        }

        void ExitAr()
        {
            editSheet.SetVisible(false);
            ar.Exit();
            hud.Cut(false);
            ShowPages(true);
            if (!isArFromLibrary)
            {
                OpenDetail(current, animate: false);
                return;
            }
            pages.Pop(animate: false);
            LeavePlan();
        }

        async void ApplyEdit(string instruction)
        {
            editSheet.SetVisible(false);
            var document = current;
            var isInAr = ar.IsActive;
            var level = isInAr ? ar.SelectedLevel : detail.EditedLevel;
            async Awaitable<PlanResponse> Edit(CancellationToken token) => document.IsSaved
                ? (await api.EditAsync(document.Id, instruction, level, token)).Plan
                : await api.EditUnsavedAsync(document.Plan, instruction, level, token);

            void Finish(PlanResponse plan)
            {
                SetWorking(false);
                document.Change(plan);
                ShowChanged(document);
                ToastWithUndo(plan.Warnings.Count > 0 ? $"Updated, with a note: {plan.Warnings[0]}" : "Plan updated", document);
            }

            SetWorking(true);
            if (isInAr)
                await requests.Generate("Applying your change", EditStages, (token, _) => Edit(token), plan =>
                {
                    generation.Close();
                    Finish(plan);
                }, () => SetWorking(false));
            else
                await requests.Rework("Updating the plan", EditStages, Edit, Finish, () => SetWorking(false));
        }

        /// <summary>Sweeps the model with light, in AR or on its page, while a change to it is worked out.</summary>
        void SetWorking(bool working)
        {
            ar.SetWorking(working);
            detail.SetWorking(working);
            if (stage.HasModel)
                stage.Model.Effects.IsScanning = working;
        }

        void ShowChanged(PlanDocument document)
        {
            if (ar.IsActive)
                ar.Rebuild(document.Plan);
            else if (current == document)
                detail.Refresh(document);
        }

        void ToastWithUndo(string message, PlanDocument document) => toast.Show(message, ToastKind.Success, "Undo", () => Undo(document));

        /// <summary>Takes back the last change to a plan. The server keeps the plan before it for a saved one; the sample's is at hand.</summary>
        async void Undo(PlanDocument document)
        {
            if (document.Previous == null || document != current)
                return;
            if (!document.IsSaved)
            {
                document.Restore(document.Previous);
                ShowChanged(document);
                return;
            }
            await requests.Run("Undoing the change", token => api.UndoAsync(document.Id, token), saved =>
            {
                document.Restore(saved.Plan);
                ShowChanged(document);
                toast.Show("Change undone", ToastKind.Success);
            });
        }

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
