#if PLANETRESORT_ADMOB && !PLANETRESORT_PREMIUM_EDITION
using System;
using System.Collections;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using PlanetResort.Game;

namespace PlanetResort.Platform
{
    /// <summary>
    /// Rewarded and interstitial adverts through Google AdMob (com.google.ads.mobile), with Google's User Messaging
    /// Platform for consent (GDPR/UK and US state privacy messages, and the iOS tracking prompt if configured in
    /// AdMob). Nothing is requested until consent allows it. Ad unit ids come from AdConfig.
    /// Never started for players who own First Class or the Supporter Pass, nor in the paid edition.
    /// </summary>
    public sealed class AdMobAds : IAdProvider
    {
        RewardedAd rewarded;
        InterstitialAd interstitial;
        bool started, loadingRewarded, loadingInterstitial;
        float rewardedBackoff = 4f, interstitialBackoff = 4f;
        readonly MonoBehaviour host;

        public AdMobAds(MonoBehaviour coroutineHost) { host = coroutineHost; }

        public bool RewardedReady => rewarded != null && rewarded.CanShowAd();
        public bool InterstitialReady => interstitial != null && interstitial.CanShowAd();

        /// <summary>Gathers consent (showing Google's form where the law needs one), then starts the SDK.</summary>
        public void Start()
        {
            ConsentInformation.Update(new ConsentRequestParameters(), updateError => Main(() =>
            {
                if (updateError != null) Debug.LogWarning("[Ads] Consent info update failed: " + updateError);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => Main(() =>
                {
                    if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError);
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    App.Store?.NotifyChanged(); // the privacy-options button may now apply
                }));
            }));
            // Consent given in an earlier session: no need to wait for the update round trip.
            if (ConsentInformation.CanRequestAds()) StartSdk();
        }

        public static bool PrivacyOptionsRequired() => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error => Main(() =>
            {
                if (error != null) Debug.LogWarning("[Ads] Privacy options: " + error);
                if (ConsentInformation.CanRequestAds()) StartSdk();
            }));
        }

        void StartSdk()
        {
            if (started) return;
            started = true;
            MobileAds.Initialize(status => Main(() => { LoadRewarded(); LoadInterstitial(); }));
        }

        // ------------------------------------------------------------------ loading, with backoff on failure

        void LoadRewarded()
        {
            if (loadingRewarded || rewarded != null || App.Store == null || App.Store.AdsRemoved) return;
            loadingRewarded = true;
            RewardedAd.Load(AdConfig.Rewarded, new AdRequest(), (ad, error) => Main(() =>
            {
                loadingRewarded = false;
                if (error != null || ad == null)
                {
                    Debug.Log("[Ads] Rewarded advert not loaded: " + (error != null ? error.GetMessage() : "no advert"));
                    host.StartCoroutine(After(rewardedBackoff, LoadRewarded));
                    rewardedBackoff = Mathf.Min(rewardedBackoff * 2f, 300f);
                    return;
                }
                rewardedBackoff = 4f;
                rewarded = ad;
            }));
        }

        void LoadInterstitial()
        {
            if (loadingInterstitial || interstitial != null || App.Store == null || App.Store.AdsRemoved) return;
            loadingInterstitial = true;
            InterstitialAd.Load(AdConfig.Interstitial, new AdRequest(), (ad, error) => Main(() =>
            {
                loadingInterstitial = false;
                if (error != null || ad == null)
                {
                    Debug.Log("[Ads] Interstitial not loaded: " + (error != null ? error.GetMessage() : "no advert"));
                    host.StartCoroutine(After(interstitialBackoff, LoadInterstitial));
                    interstitialBackoff = Mathf.Min(interstitialBackoff * 2f, 300f);
                    return;
                }
                interstitialBackoff = 4f;
                interstitial = ad;
            }));
        }

        // ------------------------------------------------------------------ showing

        public void ShowRewarded(Action<bool> done)
        {
            RewardedAd ad = rewarded;
            if (ad == null || !ad.CanShowAd()) { done?.Invoke(false); return; }
            rewarded = null;
            bool earned = false, finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                done?.Invoke(earned);
                LoadRewarded();
            }
            ad.OnAdFullScreenContentClosed += () => Main(Finish);
            ad.OnAdFullScreenContentFailed += error => Main(Finish);
            ad.Show(reward => earned = true);
        }

        public void ShowInterstitial(Action done)
        {
            InterstitialAd ad = interstitial;
            if (ad == null || !ad.CanShowAd()) { done?.Invoke(); return; }
            interstitial = null;
            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                done?.Invoke();
                LoadInterstitial();
            }
            ad.OnAdFullScreenContentClosed += () => Main(Finish);
            ad.OnAdFullScreenContentFailed += error => Main(Finish);
            ad.Show();
        }

        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        /// <summary>SDK callbacks may arrive on a background thread; the game is only touched on the main thread.</summary>
        static void Main(Action a) => App.RunOnMainThread(a);
    }
}
#endif
