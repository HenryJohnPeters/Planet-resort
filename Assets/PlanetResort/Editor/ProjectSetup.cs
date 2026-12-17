using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanetResort.EditorTools
{
    /// <summary>
    /// Brings a freshly cloned project to a buildable state without any manual clicking: boot scene, build
    /// settings, mobile player settings, app icon and splash logo. Runs once per machine on load and can be
    /// re-applied from the "Planet Resort" menu. Everything it sets is idempotent.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string IconPath = "Assets/PlanetResort/Branding/AppIcon.png";
        const string LogoPath = "Assets/PlanetResort/Branding/SplashLogo.png";
        const string PrefKey = "PlanetResort.ProjectSetup.v3";
        public const string BundleId = "com.planetresort.game";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                // Headless runs (tests, -executeMethod builds) manage their own scenes; builds call Apply themselves.
                if (Application.isBatchMode) return;
                string key = PrefKey + "." + Application.dataPath.GetHashCode();
                if (EditorPrefs.GetBool(key, false) && File.Exists(ScenePath)) return;
                Apply();
                EditorPrefs.SetBool(key, true);
            };
        }

        [MenuItem("Planet Resort/Apply Project Setup")]
        public static void Apply()
        {
            EnsureScene();
            ApplyPlayerSettings();
            ApplyBranding();
            MonetisationSetup.ApplyAdMobAppIds();
            AssetDatabase.SaveAssets();
            Debug.Log("[Planet Resort] Project setup applied. Press Play in any scene: the game boots itself.");
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                // The game creates its own camera, lights and UI at runtime, so the scene is deliberately empty.
                // A fresh clone opens on Unity's throwaway untitled scene, and Unity will not add a scene beside an
                // unsaved untitled one: swap that empty scene for the boot scene instead. Nothing is lost.
                UnityEngine.SceneManagement.Scene open = EditorSceneManager.GetActiveScene();
                bool untitled = string.IsNullOrEmpty(open.path);
                if (untitled && (open.isDirty || EditorSceneManager.sceneCount > 1))
                {
                    Debug.LogWarning("[Planet Resort] Save the open untitled scene, then run Planet Resort > Apply Project Setup to create " + ScenePath + ".");
                    return;
                }
                if (untitled)
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    EditorSceneManager.SaveScene(scene, ScenePath);
                }
                else
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    EditorSceneManager.SaveScene(scene, ScenePath);
                    EditorSceneManager.CloseScene(scene, true);
                }
                AssetDatabase.Refresh();
            }
            bool listed = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes) if (s.path == ScenePath && s.enabled) listed = true;
            if (!listed) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Planet Resort Studio";
            PlayerSettings.productName = "Planet Resort";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "0.1.0") PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);

            // Portrait first; landscape is supported and laid out responsively.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.useAnimatedAutorotation = true;

            // Vertex colours are authored in sRGB and lit per vertex: gamma space keeps them exact and is the
            // cheapest option on older GPUs.
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.accelerometerFrequency = 0;
            PlayerSettings.runInBackground = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.MTRendering = true;
            PlayerSettings.SetMobileMTRendering(BuildTargetGroup.Android, true);
            PlayerSettings.SetMobileMTRendering(BuildTargetGroup.iOS, true);

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            if ((int)PlayerSettings.Android.minSdkVersion < 24) PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
            // The game itself never needs the network; the billing and advert libraries declare their own permissions.
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.androidIsGame = true;
            PlayerSettings.Android.startInFullscreen = true;
            // Draw the planet under the camera cut-out too; the interface already keeps to the safe area.
            PlayerSettings.Android.renderOutsideSafeArea = true;
            // Foldables, tablets and split screen: the layout responds to any size, so let the window change.
            SetSerializedSetting("androidResizableWindow", 1);
            // Swappy frame pacing ("Optimized Frame Pacing"): steadier 30/60 fps and less wasted power on Android.
            SetSerializedSetting("androidUseSwappy", 1);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.iOS.hideHomeButton = false;
            PlayerSettings.statusBarHidden = true;
            // A drag that starts near the bottom edge (paths, landscaping, the build bar) should not throw the
            // player to the home screen: iOS then wants a second swipe to leave. 4 = SystemGestureDeferMode.BottomEdge.
            SetSerializedSetting("deferSystemGesturesMode", 4);
            PlayerSettings.iOS.requiresPersistentWiFi = false;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;

            UseLegacyInputManager();
        }

        /// <summary>
        /// Sets a player setting by its name in ProjectSettings.asset, for the few that are not exposed as
        /// PlayerSettings properties in every supported Unity version. Unknown names are skipped.
        /// </summary>
        static void SetSerializedSetting(string name, int value)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            SerializedProperty p = so.FindProperty(name);
            if (p == null) { Debug.Log("[Planet Resort] Player setting '" + name + "' is not in this Unity version; skipped."); return; }
            if (p.propertyType == SerializedPropertyType.Boolean) { if (p.boolValue == (value != 0)) return; p.boolValue = value != 0; }
            else if (p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum) { if (p.intValue == value) return; p.intValue = value; }
            else return;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The game reads touches through UnityEngine.Input, so the classic Input Manager must be active.</summary>
        static void UseLegacyInputManager()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            SerializedProperty p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue == 0 || p.intValue == 2) return; // 0 = Input Manager, 2 = both
            p.intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.LogWarning("[Planet Resort] Switched Active Input Handling to the Input Manager. Restart the Editor for it to take effect.");
        }

        static void ApplyBranding()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                var imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
                if (imp != null && (imp.mipmapEnabled || imp.npotScale != TextureImporterNPOTScale.None || imp.textureCompression != TextureImporterCompression.Uncompressed))
                {
                    imp.mipmapEnabled = false; imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                    icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                }
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
            }

            var logoImp = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
            if (logoImp != null)
            {
                if (logoImp.textureType != TextureImporterType.Sprite)
                {
                    logoImp.textureType = TextureImporterType.Sprite; logoImp.spriteImportMode = SpriteImportMode.Single;
                    logoImp.mipmapEnabled = false; logoImp.alphaIsTransparency = true; logoImp.textureCompression = TextureImporterCompression.Uncompressed;
                    logoImp.SaveAndReimport();
                }
                var logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.backgroundColor = new Color(0.078f, 0.106f, 0.2f); // UITheme.Night
                PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
                PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
                PlayerSettings.SplashScreen.overlayOpacity = 0f;
                if (logo != null) PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };
            }
        }

        // ------------------------------------------------------------------ builds (also callable with -executeMethod)

        [MenuItem("Planet Resort/Build/Android App Bundle")]
        public static void BuildAndroid()
        {
            Apply();
            EditorUserBuildSettings.buildAppBundle = true;
            Build(BuildTarget.Android, "Builds/Android/PlanetResort.aab");
        }

        [MenuItem("Planet Resort/Build/Android APK (development)")]
        public static void BuildAndroidDev()
        {
            Apply();
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/PlanetResort-dev.apk", BuildOptions.Development | BuildOptions.ConnectWithProfiler);
        }

        [MenuItem("Planet Resort/Build/iOS Xcode Project")]
        public static void BuildIOS()
        {
            Apply();
            Build(BuildTarget.iOS, "Builds/iOS");
        }

        // The paid "Premium Edition": the same game with First Class from the first launch and no advert code,
        // published as its own store listing. Most games only need the free build with the First Class purchase.
        public const string PremiumBundleId = BundleId + ".firstclass";
        public const string PremiumDefine = "PLANETRESORT_PREMIUM_EDITION";

        [MenuItem("Planet Resort/Build/Premium Edition/Android App Bundle")]
        public static void BuildAndroidPremium()
        {
            Apply();
            EditorUserBuildSettings.buildAppBundle = true;
            BuildPremium(BuildTarget.Android, BuildTargetGroup.Android, "Builds/Android/PlanetResort-FirstClass.aab");
        }

        [MenuItem("Planet Resort/Build/Premium Edition/iOS Xcode Project")]
        public static void BuildIOSPremium()
        {
            Apply();
            BuildPremium(BuildTarget.iOS, BuildTargetGroup.iOS, "Builds/iOS-FirstClass");
        }

        static void BuildPremium(BuildTarget target, BuildTargetGroup group, string path)
        {
            string id = PlayerSettings.GetApplicationIdentifier(group), name = PlayerSettings.productName;
            try
            {
                MonetisationSetup.PremiumEditionBuild = true;
                PlayerSettings.SetApplicationIdentifier(group, PremiumBundleId);
                PlayerSettings.productName = "Planet Resort First Class";
                Build(target, path, BuildOptions.None, new[] { PremiumDefine });
            }
            finally
            {
                MonetisationSetup.PremiumEditionBuild = false;
                PlayerSettings.SetApplicationIdentifier(group, id);
                PlayerSettings.productName = name;
            }
        }

        static void Build(BuildTarget target, string path, BuildOptions options = BuildOptions.None, string[] defines = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target, options = options, extraScriptingDefines = defines });
            Debug.Log("[Planet Resort] Build " + report.summary.result + ": " + path + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Planet Resort/Open Save Folder")]
        public static void OpenSaveFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        [MenuItem("Planet Resort/Delete Save Data")]
        public static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Delete save data", "Remove the Planet Resort save file and its backups from this machine?", "Delete", "Cancel")) return;
            foreach (string f in Directory.GetFiles(Application.persistentDataPath, "planet-resort.save*")) File.Delete(f);
            PlayerPrefs.DeleteAll();
        }
    }
}
