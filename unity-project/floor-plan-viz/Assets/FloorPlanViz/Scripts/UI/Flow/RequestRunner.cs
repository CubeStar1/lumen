using System;
using System.Threading;
using FloorPlanViz.Api;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Runs a server call behind a progress display; errors become toasts.</summary>
    public sealed class RequestRunner : MonoBehaviour
    {
        [SerializeField] ProcessingOverlay overlay;
        [SerializeField] GenerationScreen generation;
        [SerializeField] WorkPill pill;
        [SerializeField] Toast toast;

        CancellationTokenSource pending;

        public bool IsBusy => pending != null;

        void Awake()
        {
            overlay.Cancelled += Cancel;
            generation.Cancelled += Cancel;
            pill.Cancelled += Cancel;
        }

        void OnDestroy() => Cancel();

        public void Cancel() => pending?.Cancel();

        /// <summary>A short call, behind a small card.</summary>
        public Awaitable Run<T>(string title, Func<CancellationToken, Awaitable<T>> call, Action<T> onSuccess) =>
            Run(overlay, title, null, call, result =>
            {
                overlay.Close();
                onSuccess(result);
            }, null);

        /// <summary>
        /// Long work, with words over the 3D scene. The words stay up on success, for the caller to close once it has shown the result;
        /// <paramref name="onFailure"/> puts the scene back when there is none.
        /// </summary>
        public Awaitable Generate<T>(string title, string[] stages, Func<CancellationToken, Action<WorkProgress>, Awaitable<T>> call,
            Action<T> onSuccess, Action onFailure) =>
            Run(generation, title, stages, token => call(token, generation.Report), onSuccess, onFailure);

        /// <summary>Work on the plan whose page is open, which stays in view behind a line of text.</summary>
        public Awaitable Rework<T>(string title, string[] stages, Func<CancellationToken, Awaitable<T>> call, Action<T> onSuccess, Action onFailure) =>
            Run(pill, title, stages, call, result =>
            {
                pill.Close();
                onSuccess(result);
            }, onFailure);

        async Awaitable Run<T>(IWorkDisplay display, string title, string[] stages, Func<CancellationToken, Awaitable<T>> call, Action<T> onSuccess,
            Action onFailure)
        {
            if (IsBusy)
                return;
            pending = new CancellationTokenSource();
            display.Begin(title, stages);
            try
            {
                onSuccess(await call(pending.Token));
            }
            catch (Exception error)
            {
                display.Close();
                onFailure?.Invoke();
                if (error is OperationCanceledException)
                    return;
                if (error is not PlanApiException)
                    Debug.LogException(error);
                toast.Show(error is PlanApiException ? error.Message : "Something went wrong while reading the response.", ToastKind.Error);
            }
            finally
            {
                pending?.Dispose();
                pending = null;
            }
        }
    }
}
