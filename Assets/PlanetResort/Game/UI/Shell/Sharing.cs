using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace PlanetResort.Game
{
    /// <summary>
    /// Hands an image to the platform's share sheet.
    ///  - Android: the PNG is copied into the shared Pictures/PlanetResort collection through MediaStore and
    ///    the resulting content URI is sent with ACTION_SEND. No FileProvider and no manifest entries are
    ///    needed on Android 10+; older versions fall back to MediaStore's insertImage, which needs the legacy
    ///    storage permission (requested on the spot if the build declares it).
    ///  - iOS: a UIActivityViewController, through the small native plugin in Plugins/iOS/PRShare.mm.
    ///  - Anywhere else (editor, desktop): the file path is copied to the clipboard.
    /// The Android code is compiled whenever Android is the build target (so the editor type-checks it) but
    /// only ever called in a device build.
    /// </summary>
    public static class Sharing
    {
        public static void ShareImage(string path, string text)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                ShellToast.Show("That postcard seems to have wandered off.", "error_outline");
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            ShareOnAndroid(path, text ?? "", true);
#elif UNITY_IOS && !UNITY_EDITOR
            PRShare_Image(path, text ?? "");
#else
            GUIUtility.systemCopyBuffer = path;
            ShellToast.Show("There is no share sheet here, so the file's location is on your clipboard:\n" + path, "content_copy", 6f);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void PRShare_Image(string path, string text);
#endif

#if UNITY_ANDROID
        const string LegacyWritePermission = "android.permission.WRITE_EXTERNAL_STORAGE";
        const int FlagGrantReadUriPermission = 1;
        const int ScopedStorageApi = 29; // Android 10

        /// <summary>Postcards already copied to the shared collection this session, so sharing twice does not duplicate them.</summary>
        static readonly Dictionary<string, string> published = new Dictionary<string, string>();

        static void ShareOnAndroid(string path, string text, bool mayAskPermission)
        {
            try
            {
                int sdk;
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");

                if (sdk < ScopedStorageApi && !Permission.HasUserAuthorizedPermission(LegacyWritePermission))
                {
                    if (!mayAskPermission) { PermissionRefused(); return; }
                    var callbacks = new PermissionCallbacks();
                    // Results can arrive on the Android UI thread; Unity UI and Java calls belong on the main thread.
                    callbacks.PermissionGranted += _ => App.RunOnMainThread(() => ShareOnAndroid(path, text, false));
                    callbacks.PermissionDenied += _ => App.RunOnMainThread(PermissionRefused);
#pragma warning disable 618 // still the only signal for "denied for good" on the Unity versions that raise it
                    callbacks.PermissionDeniedAndDontAskAgain += _ => App.RunOnMainThread(PermissionRefused);
#pragma warning restore 618
                    Permission.RequestUserPermission(LegacyWritePermission, callbacks);
                    return;
                }

                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (AndroidJavaObject uri = Publish(resolver, path, sdk))
                {
                    if (uri == null) { ShareFailed(); return; }
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                    {
                        // insertImage (the pre-Android-10 path) re-encodes to JPEG.
                        Discard(intent.Call<AndroidJavaObject>("setType", sdk >= ScopedStorageApi ? "image/png" : "image/jpeg"));
                        Discard(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri));
                        if (text.Length > 0) Discard(intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text));
                        Discard(intent.Call<AndroidJavaObject>("addFlags", FlagGrantReadUriPermission));
                        using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share your postcard"))
                        {
                            Discard(chooser.Call<AndroidJavaObject>("addFlags", FlagGrantReadUriPermission));
                            activity.Call("startActivity", chooser);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Sharing failed: " + e.Message);
                ShareFailed();
            }
        }

        static void Discard(AndroidJavaObject o) { if (o != null) o.Dispose(); }

        static void ShareFailed()
        {
            ShellToast.Show("Sharing did not work this time. The postcard is still safe in your album.", "error_outline", 4f);
        }

        static void PermissionRefused()
        {
            ShellToast.Show("This version of Android needs storage access to share pictures. The postcard is still safe in your album.", "info", 5f);
        }

        /// <summary>Copies the file into the device's shared picture collection and returns its content URI.</summary>
        static AndroidJavaObject Publish(AndroidJavaObject resolver, string path, int sdk)
        {
            using (var uriClass = new AndroidJavaClass("android.net.Uri"))
            {
                if (published.TryGetValue(path, out string known)) return uriClass.CallStatic<AndroidJavaObject>("parse", known);
                AndroidJavaObject uri = sdk >= ScopedStorageApi ? InsertScoped(resolver, path) : InsertLegacy(resolver, path, uriClass);
                if (uri != null) published[path] = uri.Call<string>("toString");
                return uri;
            }
        }

        /// <summary>Android 10+: a MediaStore row under Pictures/PlanetResort that this app owns and may grant read access to.</summary>
        static AndroidJavaObject InsertScoped(AndroidJavaObject resolver, string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            var data = new sbyte[bytes.Length]; // JNI byte[] is signed
            Buffer.BlockCopy(bytes, 0, data, 0, bytes.Length);

            using (var values = new AndroidJavaObject("android.content.ContentValues"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                values.Call("put", "_display_name", Path.GetFileName(path));
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/PlanetResort");
                using (AndroidJavaObject collection = media.CallStatic<AndroidJavaObject>("getContentUri", "external_primary"))
                {
                    AndroidJavaObject uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                    if (uri == null) return null;
                    using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                    {
                        if (stream == null) { uri.Dispose(); return null; }
                        stream.Call("write", data);
                        stream.Call("flush");
                        stream.Call("close");
                    }
                    return uri;
                }
            }
        }

        /// <summary>Before Android 10: MediaStore.Images.Media.insertImage reads the file itself and returns the new row's URI as text.</summary>
        static AndroidJavaObject InsertLegacy(AndroidJavaObject resolver, string path, AndroidJavaClass uriClass)
        {
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                string url = media.CallStatic<string>("insertImage", resolver, path, Path.GetFileNameWithoutExtension(path), "Planet Resort postcard");
                return string.IsNullOrEmpty(url) ? null : uriClass.CallStatic<AndroidJavaObject>("parse", url);
            }
        }
#endif
    }
}
