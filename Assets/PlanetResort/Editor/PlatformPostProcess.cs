using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Callbacks;
using UnityEngine;

namespace PlanetResort.EditorTools
{
    /// <summary>
    /// Adds the few platform declarations the game needs to every build, so they never depend on someone
    /// remembering a checkbox:
    /// - Android 9 and older: write access to shared storage, only so postcards can be put in the gallery for
    ///   sharing (newer Android versions need no permission for that). Capped with maxSdkVersion 28.
    /// - iOS: the photo-library "add" description, without which the share sheet hides "Save Image"; and the
    ///   export-compliance flag (the game uses no encryption beyond what the OS provides).
    /// </summary>
    public sealed class PlatformPostProcess : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        public const string PhotoLibraryAddReason = "Save your Planet Resort postcards to your photo library.";
        /// <summary>Only shown if the AdMob privacy message is set up to ask for tracking (an IDFA explainer in AdMob).</summary>
        public const string TrackingReason = "Your choice lets adverts in the free game be more relevant to you. Planet Resort works the same either way.";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // 'path' is the unityLibrary module; its manifest is merged into the final app manifest.
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) { Debug.LogWarning("[Planet Resort] Android manifest not found at " + manifest); return; }
            var doc = new XmlDocument();
            doc.Load(manifest);
            XmlElement root = doc.DocumentElement;
            if (root == null) return;
            foreach (XmlNode n in root.SelectNodes("uses-permission"))
                if (n is XmlElement e && e.GetAttribute("name", AndroidNs) == "android.permission.WRITE_EXTERNAL_STORAGE") return;
            XmlElement perm = doc.CreateElement("uses-permission");
            perm.SetAttribute("name", AndroidNs, "android.permission.WRITE_EXTERNAL_STORAGE");
            perm.SetAttribute("maxSdkVersion", AndroidNs, "28");
            root.PrependChild(perm);
            doc.Save(manifest);
        }

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plist = Path.Combine(path, "Info.plist");
            if (!File.Exists(plist)) { Debug.LogWarning("[Planet Resort] Info.plist not found at " + plist); return; }
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(plist);
            XmlNode dict = doc.SelectSingleNode("/plist/dict");
            if (dict == null) return;
            SetString(doc, dict, "NSPhotoLibraryAddUsageDescription", PhotoLibraryAddReason);
            SetBool(doc, dict, "ITSAppUsesNonExemptEncryption", false);
            if (!MonetisationSetup.PremiumEditionBuild) SetString(doc, dict, "NSUserTrackingUsageDescription", TrackingReason);
            doc.Save(plist);
        }

        static XmlNode FindValue(XmlNode dict, string key)
        {
            foreach (XmlNode n in dict.ChildNodes)
                if (n.Name == "key" && n.InnerText == key) return n.NextSibling;
            return null;
        }

        static void SetString(XmlDocument doc, XmlNode dict, string key, string value)
        {
            XmlNode existing = FindValue(dict, key);
            if (existing != null) return; // respect a value someone set on purpose
            XmlElement k = doc.CreateElement("key"); k.InnerText = key;
            XmlElement v = doc.CreateElement("string"); v.InnerText = value;
            dict.AppendChild(k); dict.AppendChild(v);
        }

        static void SetBool(XmlDocument doc, XmlNode dict, string key, bool value)
        {
            if (FindValue(dict, key) != null) return;
            XmlElement k = doc.CreateElement("key"); k.InnerText = key;
            dict.AppendChild(k);
            dict.AppendChild(doc.CreateElement(value ? "true" : "false"));
        }
    }
}
