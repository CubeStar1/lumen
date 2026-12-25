using System;
using System.Threading;
using FloorPlanViz.Api;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The drawing a plan was read from. It is downloaded when first looked at and let go with the page.</summary>
    public sealed class UploadedPicture : MonoBehaviour
    {
        const float FadeSeconds = 0.25f;

        [SerializeField] RawImage image;
        [SerializeField] AspectRatioFitter fitter;
        [SerializeField] CanvasGroup imageGroup;
        [SerializeField] GameObject expandHint;
        [SerializeField] GameObject spinner;
        [SerializeField] GameObject failure;
        [SerializeField] Button button;

        string source;
        Func<CancellationToken, Awaitable<Texture2D>> download;
        CancellationTokenSource loading;
        Texture2D picture;

        /// <summary>The picture has been tapped, to be seen larger.</summary>
        public event Action<Texture> Opened;

        void Awake() => button.onClick.AddListener(Tap);

        /// <summary>Sets which picture to show. The name tells pictures apart, so the one already here isn't downloaded again.</summary>
        public void SetSource(string name, Func<CancellationToken, Awaitable<Texture2D>> load)
        {
            if (name == source)
                return;
            Release();
            source = name;
            download = load;
            if (isActiveAndEnabled)
                Load();
        }

        /// <summary>Lets go of the picture and its memory, until a source is set again.</summary>
        public void Release()
        {
            loading?.Cancel();
            source = null;
            download = null;
            image.texture = null;
            if (picture != null)
                Destroy(picture);
            picture = null;
        }

        void OnEnable()
        {
            if (picture == null)
                Load();
        }

        void OnDisable() => loading?.Cancel();

        void OnDestroy() => Release();

        void Update() =>
            imageGroup.alpha = Mathf.MoveTowards(imageGroup.alpha, picture != null ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);

        void Tap()
        {
            if (picture != null)
                Opened?.Invoke(picture);
            else if (failure.activeSelf)
                Load();
        }

        async void Load()
        {
            if (download == null)
                return;
            loading?.Cancel();
            loading = new CancellationTokenSource();
            imageGroup.alpha = 0f;
            ShowState(isLoading: true, hasFailed: false);
            try
            {
                picture = await download(loading.Token);
                image.texture = picture;
                fitter.aspectRatio = (float)picture.width / picture.height;
                ShowState(isLoading: false, hasFailed: false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException)
            {
                ShowState(isLoading: false, hasFailed: true);
            }
        }

        void ShowState(bool isLoading, bool hasFailed)
        {
            spinner.SetActive(isLoading);
            failure.SetActive(hasFailed);
            image.enabled = !isLoading && !hasFailed;
            expandHint.SetActive(!isLoading && !hasFailed);
        }
    }
}
