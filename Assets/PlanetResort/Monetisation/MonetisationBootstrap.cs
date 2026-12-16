using System.Collections;
using UnityEngine;
using PlanetResort.Core;
using PlanetResort.Game;

namespace PlanetResort.Platform
{
    /// <summary>
    /// Connects the real store and advert SDKs when their packages are installed (see Packages/manifest.json and
    /// docs/MONETISATION.md): Unity IAP defines PLANETRESORT_UNITY_IAP, the Google Mobile Ads plugin defines
    /// PLANETRESORT_ADMOB (versionDefines in PlanetResort.Monetisation.asmdef). Without them this does nothing and
    /// the game falls back to the simulated flows (Editor and development builds) or hides every offer.
    /// </summary>
    public sealed class MonetisationBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if PLANETRESORT_UNITY_IAP || PLANETRESORT_ADMOB
            var go = new GameObject("Monetisation");
            DontDestroyOnLoad(go);
            go.AddComponent<MonetisationBootstrap>();
#endif
        }

        IEnumerator Start()
        {
            // The app object boots at the same moment; wait for its services rather than depend on call order.
            while (App.Store == null || App.Saves == null) yield return null;

#if PLANETRESORT_UNITY_IAP
            var store = new UnityIapStore();
            App.Store.Register(null, store);
            store.Connect();
#endif

#if PLANETRESORT_ADMOB && !PLANETRESORT_PREMIUM_EDITION
            // Players who paid to remove adverts never see a consent form or load the advert SDK.
            if (!FirstClass.AdsRemoved(App.Saves.Game))
            {
                if (!Application.isEditor && !Debug.isDebugBuild && AdConfig.UsesSampleIds)
                    Debug.LogError("[Ads] This release build still uses Google's sample AdMob ids (AdConfig.cs). Adverts will not earn anything.");
                var ads = new AdMobAds(this);
                App.Store.Register(ads, null);
                App.Store.ShowPrivacyOptions = ads.ShowPrivacyOptions;
                App.Store.PrivacyOptionsRequired = AdMobAds.PrivacyOptionsRequired;
                ads.Start();
            }
#endif
        }
    }
}
