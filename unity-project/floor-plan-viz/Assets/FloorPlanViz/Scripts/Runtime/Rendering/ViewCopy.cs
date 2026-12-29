using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Rendering
{
    /// <summary>Keeps a small copy of what one camera puts on the screen, such as the view of the room in AR, for glass to lie over.</summary>
    public sealed class ViewCopy : ScriptableRendererFeature
    {
        const int Shrink = 2;

        static Camera watched;
        static RenderTexture picture;
        static RTHandle handle;

        CopyPass pass;

        /// <summary>The camera to copy from, or null for none.</summary>
        public static Camera Watched
        {
            set
            {
                watched = value;
                if (value == null)
                    Release();
            }
        }

        /// <summary>The copy, or null while there is none.</summary>
        public static Texture Picture => watched != null && watched.isActiveAndEnabled ? picture : null;

        public override void Create() => pass = new CopyPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing, requiresIntermediateTexture = true };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (watched == null || data.cameraData.camera != watched || watched.targetTexture != null)
                return;
            Fit(watched.pixelWidth / Shrink, watched.pixelHeight / Shrink);
            renderer.EnqueuePass(pass);
        }

        static void Fit(int width, int height)
        {
            if (picture != null && picture.width == width && picture.height == height)
                return;
            Release();
            picture = new RenderTexture(Mathf.Max(1, width), Mathf.Max(1, height), 0, RenderTextureFormat.ARGB32) { name = "Camera view" };
            handle = RTHandles.Alloc(picture);
        }

        static void Release()
        {
            handle?.Release();
            handle = null;
            if (picture == null)
                return;
            picture.Release();
            CoreUtils.Destroy(picture);
            picture = null;
        }

        sealed class CopyPass : ScriptableRenderPass
        {
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var seen = frame.Get<UniversalResourceData>();
                if (handle != null && !seen.isActiveTargetBackBuffer)
                    graph.AddBlitPass(seen.activeColorTexture, graph.ImportTexture(handle), Vector2.one, Vector2.zero, passName: "Copy view");
            }
        }
    }
}
