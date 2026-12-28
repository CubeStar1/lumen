using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FloorPlanViz.UI
{
    /// <summary>A photo laid out to fill a page: whole where nothing is in front of it, and running on softly behind the panel.</summary>
    public sealed class PhotoPrint : IDisposable
    {
        static readonly int ViewId = Shader.PropertyToID("_ViewTex");
        static readonly int ClearId = Shader.PropertyToID("_Clear");
        static readonly int FitId = Shader.PropertyToID("_Fit");
        static readonly int SplitId = Shader.PropertyToID("_Split");

        readonly Material material;
        RenderTexture sheet;
        (Texture photo, Texture view, float split, int width, int height, Rect clear) made;

        public PhotoPrint(Material source) => material = new Material(source);

        /// <summary>The page, laid out anew if anything about it has changed.</summary>
        /// <param name="view">The view of the model that the photo was made from, or null.</param>
        /// <param name="split">How much of the clear part shows that view instead, from the left.</param>
        /// <param name="clear">The part that nothing is in front of, as shares of the page's size from the bottom left.</param>
        /// <param name="isNew">Whether it had to be laid out anew.</param>
        public Texture Make(Texture photo, Texture view, float split, int width, int height, Rect clear, out bool isNew)
        {
            var wanted = (photo, view, view == null ? 0f : split, width, height, clear);
            isNew = sheet == null || !wanted.Equals(made);
            if (!isNew)
                return sheet;
            if (sheet == null || sheet.width != width || sheet.height != height)
            {
                Release();
                sheet = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "Photo print", wrapMode = TextureWrapMode.Clamp };
            }
            made = wanted;
            var frame = width * clear.width / (height * clear.height);
            var (own, other) = (Fit(photo, frame), Fit(view != null ? view : photo, frame));
            material.SetTexture(ViewId, view);
            material.SetVector(ClearId, new Vector4(clear.x, clear.y, clear.width, clear.height));
            material.SetVector(FitId, new Vector4(own.x, own.y, other.x, other.y));
            material.SetFloat(SplitId, made.split);
            Graphics.Blit(photo, sheet, material);
            return sheet;
        }

        /// <summary>The share of a picture that shows when it covers a frame.</summary>
        static Vector2 Fit(Texture picture, float frame) => CoverPicture.Crop(frame, picture.width / (float)picture.height, 0.5f).size;

        void Release()
        {
            if (sheet == null)
                return;
            sheet.Release();
            Object.Destroy(sheet);
            sheet = null;
        }

        public void Dispose()
        {
            Release();
            Object.Destroy(material);
        }
    }
}
