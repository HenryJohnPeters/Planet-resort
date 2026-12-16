namespace PlanetResort.Game
{
    /// <summary>
    /// AdMob identifiers. The values below are Google's public sample ids: they serve test adverts only and can
    /// never earn money or get an account flagged. Replace every one with the ids from your own AdMob account
    /// before release (docs/MONETISATION.md). The Editor warns when a release build still uses them, and
    /// Planet Resort → Monetisation → Apply AdMob App Ids copies the app ids into the plugin's settings.
    /// </summary>
    public static class AdConfig
    {
        public const string AndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string IosAppId = "ca-app-pub-3940256099942544~1458002511";

        public const string AndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string IosRewarded = "ca-app-pub-3940256099942544/1712485313";
        public const string AndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string IosInterstitial = "ca-app-pub-3940256099942544/4411468910";

        /// <summary>The publisher id of Google's sample ad units.</summary>
        public const string SamplePublisher = "ca-app-pub-3940256099942544";

#if UNITY_IOS
        public const string Rewarded = IosRewarded, Interstitial = IosInterstitial;
#else
        public const string Rewarded = AndroidRewarded, Interstitial = AndroidInterstitial;
#endif

        public static bool UsesSampleIds =>
            AndroidAppId.StartsWith(SamplePublisher) || IosAppId.StartsWith(SamplePublisher) ||
            AndroidRewarded.StartsWith(SamplePublisher) || IosRewarded.StartsWith(SamplePublisher) ||
            AndroidInterstitial.StartsWith(SamplePublisher) || IosInterstitial.StartsWith(SamplePublisher);
    }
}
