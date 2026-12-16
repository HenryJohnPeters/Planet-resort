using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using PlanetResort.Game;

namespace PlanetResort.EditorTools
{
    /// <summary>
    /// Keeps the Google Mobile Ads plugin's settings in step with AdConfig (the plugin refuses to build with an
    /// empty app id), and warns loudly when a release build still carries Google's sample ids. Works by name
    /// through reflection, so this compiles whether or not the plugin is installed.
    /// </summary>
    public sealed class MonetisationSetup : IPreprocessBuildWithReport
    {
        const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string SettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings";

        public int callbackOrder => -100; // before the plugin's own checks

        public void OnPreprocessBuild(BuildReport report)
        {
            if (!PremiumEditionBuild) ApplyAdMobAppIds();
            bool release = (report.summary.options & BuildOptions.Development) == 0;
            if (release && !PremiumEditionBuild && AdConfig.UsesSampleIds && FindType(SettingsType) != null)
                Debug.LogWarning("[Planet Resort] Release build with Google's SAMPLE AdMob ids. Put your own ids in Assets/PlanetResort/Game/App/AdConfig.cs before publishing.");
        }

        /// <summary>Set while a Premium Edition build is running (see ProjectSetup).</summary>
        public static bool PremiumEditionBuild;

        [MenuItem("Planet Resort/Monetisation/Apply AdMob App Ids")]
        public static void ApplyAdMobAppIds()
        {
            Type type = FindType(SettingsType);
            if (type == null) return; // plugin not installed
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SettingsPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                settings = ScriptableObject.CreateInstance(type);
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            var so = new SerializedObject(settings);
            bool changed = Set(so, "adMobAndroidAppId", AdConfig.AndroidAppId) | Set(so, "adMobIOSAppId", AdConfig.IosAppId);
            if (!changed) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Planet Resort] AdMob app ids written to " + SettingsPath + (AdConfig.UsesSampleIds ? " (Google sample ids: replace before release)" : ""));
        }

        static bool Set(SerializedObject so, string field, string value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("[Planet Resort] GoogleMobileAdsSettings has no field '" + field + "'; set the app id in Assets → Google Mobile Ads → Settings."); return false; }
            if (p.stringValue == value) return false;
            p.stringValue = value;
            return true;
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }
    }
}
