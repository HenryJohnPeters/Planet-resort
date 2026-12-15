using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PlanetResort.Game
{
    /// <summary>
    /// The postcard album on disk: full-size PNGs in persistentDataPath/Postcards plus small JPEG thumbnails
    /// in a hidden sub-folder so the gallery never has to decode full images just to draw its grid.
    /// Encoding and file writes happen off the main thread.
    /// </summary>
    public static class Postcards
    {
        public const int ThumbnailSize = 256;
        const string Prefix = "PlanetResort-";

        static string folder;

        /// <summary>Raised on the main thread when a postcard is added or deleted.</summary>
        public static event Action Changed;

        /// <summary>Album folder. First call must come from the main thread (Unity only hands out the data path there).</summary>
        public static string Folder
        {
            get
            {
                if (folder == null) folder = Path.Combine(Application.persistentDataPath, "Postcards");
                return folder;
            }
        }

        static string ThumbFolder => Path.Combine(Folder, ".thumbs");

        public static string ThumbPath(string postcardPath)
        {
            return Path.Combine(ThumbFolder, Path.GetFileNameWithoutExtension(postcardPath) + ".jpg");
        }

        /// <summary>Every saved postcard, newest first.</summary>
        public static List<string> List()
        {
            var result = new List<string>();
            try
            {
                if (Directory.Exists(Folder)) result.AddRange(Directory.GetFiles(Folder, "*.png"));
            }
            catch (Exception e) { Debug.LogWarning("Could not list postcards: " + e.Message); }
            // Names carry a sortable timestamp, so ordinal order is chronological.
            result.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(b), Path.GetFileName(a)));
            return result;
        }

        static string NewPath()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            string path = Path.Combine(Folder, Prefix + stamp + ".png");
            for (int n = 2; File.Exists(path) && n < 100; n++) path = Path.Combine(Folder, Prefix + stamp + "-" + n + ".png");
            return path;
        }

        /// <summary>
        /// Saves a finished postcard image. The pixels are copied out here; PNG encoding and both file writes
        /// then run on a worker thread. The task yields the file path, or null if saving failed.
        /// </summary>
        public static Task<string> Save(Texture2D image)
        {
            string path = NewPath(), thumbPath = ThumbPath(path), thumbDir = ThumbFolder, dir = Folder;
            byte[] raw = image.GetRawTextureData();
            GraphicsFormat format = image.graphicsFormat;
            uint width = (uint)image.width, height = (uint)image.height;
            byte[] thumb = null;
            try
            {
                Texture2D small = Downscale(image, ThumbnailSize);
                thumb = small.EncodeToJPG(82);
                UnityEngine.Object.Destroy(small);
            }
            catch (Exception e) { Debug.LogWarning("Postcard thumbnail failed: " + e.Message); }

            return Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    byte[] png = ImageConversion.EncodeArrayToPNG(raw, format, width, height);
                    if (png == null || png.Length == 0) return null;
                    string tmp = path + ".tmp";
                    File.WriteAllBytes(tmp, png);
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path);
                    if (thumb != null)
                    {
                        Directory.CreateDirectory(thumbDir);
                        File.WriteAllBytes(thumbPath, thumb);
                    }
                    return path;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Postcard save failed: " + e.Message);
                    return null;
                }
            });
        }

        /// <summary>
        /// Plain main-thread save, used only if the threaded path fails (for example on a device whose encoder
        /// refuses the raw pixel layout). Returns the file path, or null.
        /// </summary>
        public static string SaveBlocking(Texture2D image)
        {
            try
            {
                string path = NewPath();
                Directory.CreateDirectory(Folder);
                byte[] png = image.EncodeToPNG();
                if (png == null || png.Length == 0) return null;
                File.WriteAllBytes(path, png);
                return path;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Postcard save failed: " + e.Message);
                return null;
            }
        }

        /// <summary>Call on the main thread once a Save task has produced a file.</summary>
        public static void NotifySaved() { Changed?.Invoke(); }

        public static bool Delete(string path)
        {
            bool ok = false;
            try
            {
                if (File.Exists(path)) { File.Delete(path); ok = true; }
                string thumb = ThumbPath(path);
                if (File.Exists(thumb)) File.Delete(thumb);
            }
            catch (Exception e) { Debug.LogWarning("Could not delete postcard: " + e.Message); }
            if (ok) Changed?.Invoke();
            return ok;
        }

        /// <summary>Writes a thumbnail for an older postcard that does not have one yet (off the main thread).</summary>
        public static void StoreThumbnail(string postcardPath, byte[] jpg)
        {
            string target = ThumbPath(postcardPath), dir = ThumbFolder;
            Task.Run(() =>
            {
                try { Directory.CreateDirectory(dir); File.WriteAllBytes(target, jpg); }
                catch (Exception) { /* purely a cache: the gallery simply rebuilds it next time */ }
            });
        }

        /// <summary>Reads a file without blocking the frame. The task yields null if the file cannot be read.</summary>
        public static Task<byte[]> ReadAsync(string path)
        {
            return Task.Run(() =>
            {
                try { return File.ReadAllBytes(path); }
                catch (Exception) { return null; }
            });
        }

        /// <summary>Copy of a texture scaled so its longer side is at most maxSide. The source is left untouched.</summary>
        public static Texture2D Downscale(Texture source, int maxSide)
        {
            float k = Mathf.Min(1f, maxSide / (float)Mathf.Max(1, Mathf.Max(source.width, source.height)));
            int w = Mathf.Max(2, Mathf.RoundToInt(source.width * k)), h = Mathf.Max(2, Mathf.RoundToInt(source.height * k));
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var result = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            result.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            result.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return result;
        }

        /// <summary>Friendly date for a postcard file, taken from its name (falls back to the file time).</summary>
        public static string DateLabel(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith(Prefix, StringComparison.Ordinal) && name.Length >= Prefix.Length + 15 &&
                DateTime.TryParseExact(name.Substring(Prefix.Length, 15), "yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateTime stamp))
                return stamp.ToString("d MMM yyyy, HH:mm");
            try { return File.GetLastWriteTime(path).ToString("d MMM yyyy, HH:mm"); }
            catch (Exception) { return ""; }
        }
    }
}
