using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Pictures kept on the device as JPEGs, in a folder of their own.</summary>
    public sealed class PictureFiles
    {
        const int JpegQuality = 90;

        const string DarkMark = "-dark";

        readonly string folder;

        public PictureFiles(string name)
        {
            folder = Path.Combine(Application.persistentDataPath, name);
            Directory.CreateDirectory(folder);
        }

        /// <summary>The end of a picture's name that says which look of the app it was taken for.</summary>
        public static string Tone => Appearance.IsDark ? DarkMark : "";

        /// <summary>The same for the look that the app doesn't have now.</summary>
        public static string OtherTone => Appearance.IsDark ? "" : DarkMark;

        string PathOf(string name) => Path.Combine(folder, $"{name}.jpg");

        public bool Has(string name) => File.Exists(PathOf(name));

        /// <summary>The name of any one picture that starts and ends like this, or null.</summary>
        public string Find(string start, string end) => Path.GetFileNameWithoutExtension(Directory.EnumerateFiles(folder, $"{start}*{end}.jpg").FirstOrDefault());

        /// <summary>Reads a picture. Null if there is none, or it can't be read, in which case it is thrown away.</summary>
        public async Awaitable<Texture2D> LoadAsync(string name, CancellationToken cancellation)
        {
            var path = PathOf(name);
            if (!File.Exists(path))
                return null;
            var bytes = await File.ReadAllBytesAsync(path, cancellation);
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (picture.LoadImage(bytes, markNonReadable: true))
                return picture;
            Object.Destroy(picture);
            File.Delete(path);
            return null;
        }

        /// <summary>Compresses and writes on another thread, then lets go of the main memory copy.</summary>
        public async void Save(Texture2D picture, string name)
        {
            var path = PathOf(name);
            var pixels = picture.GetRawTextureData();
            picture.Apply(false, makeNoLongerReadable: true);
            var (format, width, height) = (picture.graphicsFormat, (uint)picture.width, (uint)picture.height);
            await Awaitable.BackgroundThreadAsync();
            try
            {
                File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(pixels, format, width, height, 0, JpegQuality));
            }
            catch (IOException error)
            {
                Debug.LogWarning($"Couldn't keep a picture: {error.Message}");
            }
        }

        /// <summary>Deletes every picture that starts like this.</summary>
        /// <param name="kept">How the ones to keep start, if there are any.</param>
        public void Delete(string start, string kept = null)
        {
            foreach (var path in Directory.EnumerateFiles(folder, $"{start}*.jpg").Where(p => kept == null || !Path.GetFileName(p).StartsWith(kept)).ToList())
                File.Delete(path);
        }
    }
}
