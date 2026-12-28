using System.Collections;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A still of the whole screen for the glass of whatever comes up over it, such as a dialog, to show. It is taken just before that is
    /// first drawn.
    /// </summary>
    [RequireComponent(typeof(GlassBackdrop))]
    public sealed class ScreenSnapshot : MonoBehaviour
    {
        RenderTexture still;
        GlassBackdrop backdrop;

        /// <summary>Whether a picture is still to be taken, and nothing may come up yet.</summary>
        public bool IsTaking { get; private set; }

        public void Take()
        {
            if (IsTaking || !isActiveAndEnabled)
                return;
            IsTaking = true;
            StartCoroutine(TakeAtEndOfFrame());
        }

        IEnumerator TakeAtEndOfFrame()
        {
            yield return new WaitForEndOfFrame();
            var film = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(film);
            var last = still;
            still = new RenderTexture(film.width, film.height, 0, RenderTextureFormat.ARGB32) { name = "Screen behind glass" };
            if (SystemInfo.graphicsUVStartsAtTop)
                Graphics.Blit(film, still, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else
                Graphics.Blit(film, still);
            RenderTexture.ReleaseTemporary(film);
            backdrop = backdrop != null ? backdrop : GetComponent<GlassBackdrop>();
            backdrop.Source = still;
            Release(last);
            IsTaking = false;
        }

        void OnDisable() => IsTaking = false;

        void OnDestroy() => Release(still);

        static void Release(RenderTexture texture)
        {
            if (texture == null)
                return;
            texture.Release();
            Destroy(texture);
        }
    }
}
