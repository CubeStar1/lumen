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
    /// <summary>The app's navigation: Library → Plan detail → AR, with the sheets and dialogs on top.</summary>
    public sealed class AppFlow : MonoBehaviour
    {
        const int MaxImageSize = 2048;
        const int MaxSheetSize = 4096;
        const int JpegQuality = 90;
        const float PollSeconds = 1.5f;
        const float OfferDelay = 0.9f;

        static readonly string[] EditStages = { "Sending your change", "Updating the plan", "Rebuilding the model" };
        static readonly string[] FurnishStages = { "Looking at the empty rooms", "Choosing furniture", "Arranging the rooms" };

        [SerializeField] ApiSettings apiSettings;
        [SerializeField] TextAsset samplePlan;
        [SerializeField] GameObject backdrop;
        [SerializeField] PageStack pages;
        [SerializeField] PlanStage stage;
        [SerializeField] GenerationScreen generation;
        [SerializeField] RequestRunner requests;
        [SerializeField] ArExperience ar;

        [SerializeField] LibraryScreen library;
        [SerializeField] PlanDetailScreen detail;
        [SerializeField] ArHud hud;
        [SerializeField] EditSheet editSheet;
        [SerializeField] SettingsSheet settingsSheet;
        [SerializeField] ActionSheet actionSheet;
        [SerializeField] PromptDialog promptDialog;
        [SerializeField] ConfirmDialog confirmDialog;
        [SerializeField] Toast toast;

        PlanApiClient api;
        ThumbnailCache thumbnails;
        PlanDocument current;
        CancellationTokenSource libraryLoad;
        (ConnectionState state, string detail) connection = (ConnectionState.Checking, "Connecting…");

        void Awake()
        {
            Application.targetFrameRate = DisplayRefreshRate();
            api = new PlanApiClient(apiSettings);
            thumbnails = new ThumbnailCache(api);

            library.NewPlanRequested += ChooseNewPlan;
            library.SampleRequested += () => OpenDetail(PlanDocument.Sample(PlanJson.Deserialize<PlanResponse>(samplePlan.text)));
            library.SettingsRequested += () => settingsSheet.Show(apiSettings.BaseUrl, connection.state, connection.detail);
            library.RefreshRequested += RefreshLibrary;
            library.PlanSelected += OpenSaved;

            detail.BackRequested += ShowLibrary;
            pages.Popped += LeavePlan;
            detail.MoreRequested += ShowPlanActions;
            detail.ViewRequested += EnterAr;
            detail.FurnishRequested += level => Furnish(level);
            detail.ClearFurnitureRequested += RemoveSuggestedFurniture;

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
            thumbnails.Clear();
        }

        void ShowPages(bool visible)
        {
            backdrop.SetActive(visible);
            if (!visible)
                pages.HideAll();
        }

        void ShowLibrary()
        {
            pages.Pop();
            LeavePlan();
        }

        /// <summary>Back in the library: the plan and its model are let go, and the list is brought up to date where the user left it.</summary>
        void LeavePlan()
        {
            current = null;
            stage.Clear();
            RefreshLibrary();
        }

        async void RefreshLibrary()
        {
            libraryLoad?.Cancel();
            libraryLoad = new CancellationTokenSource();
            var token = libraryLoad.Token;
            library.ShowLoading();
            SetConnection(ConnectionState.Checking, "Connecting…");
            try
            {
                var health = await api.HealthAsync(token);
                SetConnection(ConnectionState.Online, $"Connected · {health.Model}");
                var plans = await api.ListAsync(token);
                library.ShowPlans(plans, id => thumbnails.GetAsync(id, token));
            }
            catch (System.OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                SetConnection(ConnectionState.Offline, "Server offline · Tap to change");
                library.ShowUnavailable(error.Message);
            }
        }

        void SetConnection(ConnectionState state, string text)
        {
            connection = (state, text);
            library.SetConnection(state, text);
            settingsSheet.SetStatus(state, text);
        }

        void ChooseNewPlan() =>
            actionSheet.Show("New plan",
                new SheetAction("Single floor plan", () => PickAndParse(ParseKind.Floor)),
                new SheetAction("Whole building · one sheet", () => PickAndParse(ParseKind.Sheet)),
                new SheetAction("Whole building · photo per floor", () => PickAndParse(ParseKind.Photos)));

        async void PickAndParse(ParseKind kind)
        {
            var images = await PickImages(kind);
            if (images.Count > 0)
                Parse(kind, images);
        }

        /// <summary>Sends the photos to be read while the 3D scene plays with the first of them, then shows the plan they become.</summary>
        async void Parse(ParseKind kind, List<Texture2D> images)
        {
            var jpegs = images.Select(image => image.EncodeToJPG(JpegQuality)).ToList();
            ShowPages(false);
            stage.Read(images[0]);
            void Release() => images.ForEach(Destroy);

            var title = kind == ParseKind.Floor ? "Reading your floor plan" : "Reading your building";
            await requests.Generate(title, null, (token, report) => ParseAsync(kind, jpegs, report, token), async saved =>
            {
                var document = PlanDocument.From(saved);
                await Unveil(document);
                Release();
                toast.Show("Saved to your plans", ToastKind.Success);
                await OfferFurniture(document);
            }, () =>
            {
                Release();
                ShowPages(true);
                pages.Pop(animate: false);
                LeavePlan();
            });
        }

        /// <summary>Asks whether to furnish a plan that was read without any furniture, once its page has settled.</summary>
        async Awaitable OfferFurniture(PlanDocument document)
        {
            var furniture = document.Furniture;
            if (!furniture.IsBare)
                return;
            await Awaitable.WaitForSecondsAsync(OfferDelay, destroyCancellationToken);
            if (current != document || requests.IsBusy || ar.IsActive)
                return;
            var rooms = furniture.EmptyRooms == 1 ? "the empty room" : $"the {furniture.EmptyRooms} empty rooms";
            confirmDialog.Show(furniture.ReadFailed ? "The furniture couldn't be read" : "No furniture on this plan",
                $"Do you want AI to furnish {rooms}? You can remove its suggestions at any time.", "Not now", "Furnish", () => Furnish(level: null));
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

        void OpenDetail(PlanDocument document, bool animate = true)
        {
            current = document;
            pages.Push(animate);
            detail.Show(document);
        }

        void ShowPlanActions()
        {
            actionSheet.Show(current.Name,
                new SheetAction("Rename", () => promptDialog.Show("Rename plan", current.Name, "Save", RenamePlan)),
                new SheetAction("Delete plan", DeletePlan, destructive: true));
        }

        async void RenamePlan(string name)
        {
            var document = current;
            await requests.Run("Renaming", token => api.RenameAsync(document.Id, name, token), saved =>
            {
                document.Name = saved.Name;
                detail.SetName(saved.Name);
            });
        }

        async void DeletePlan()
        {
            var id = current.Id;
            await requests.Run("Deleting", async token =>
            {
                await api.DeleteAsync(id, token);
                return true;
            }, _ =>
            {
                thumbnails.Forget(id);
                ShowLibrary();
                toast.Show("Plan deleted", ToastKind.Success);
            });
        }

        /// <summary>Fills the empty rooms of one level, or of the whole building.</summary>
        async void Furnish(int? level)
        {
            var document = current;
            var before = document.Furniture.Suggested;
            ShowPages(false);
            stage.Rework(document.Plan.Geometry);
            await requests.Generate("Furnishing the rooms", FurnishStages, (token, _) => api.FurnishAsync(document.Id, level, token), async saved =>
            {
                document.Plan = saved.Plan;
                await Unveil(document);
                toast.Show($"{FurnitureSummary.Pieces(document.Furniture.Suggested - before)} added", ToastKind.Success);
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
                document.Plan = saved.Plan;
                detail.Refresh(document);
                toast.Show("Suggested furniture removed", ToastKind.Success);
            });
        }

        void EnterAr()
        {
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
            OpenDetail(current, animate: false);
        }

        async void ApplyEdit(string instruction)
        {
            editSheet.SetVisible(false);
            var document = current;
            var level = ar.IsActive ? ar.SelectedLevel : document.Plan.Geometry.Ground.Index;
            async Awaitable<PlanResponse> Edit(CancellationToken token) => document.IsSaved
                ? (await api.EditAsync(document.Id, instruction, level, token)).Plan
                : await api.EditUnsavedAsync(document.Plan, instruction, level, token);

            ar.SetWorking(true);
            await requests.Generate("Applying your change", EditStages, (token, _) => Edit(token), plan =>
            {
                generation.Close();
                ShowEdited(document, plan);
            }, () => ar.SetWorking(false));
        }

        void ShowEdited(PlanDocument document, PlanResponse plan)
        {
            document.Plan = plan;
            if (ar.IsActive)
                ar.Rebuild(plan);
            var message = plan.Warnings.Count > 0 ? $"Updated, with a note: {plan.Warnings[0]}" : "Plan updated";
            toast.Show(message, ToastKind.Success);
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
            thumbnails.Clear();
            RefreshLibrary();
        }
    }
}
