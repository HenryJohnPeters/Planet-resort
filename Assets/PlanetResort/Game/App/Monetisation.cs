using System;
using System.Collections.Generic;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Implemented by an ads SDK adapter (rewarded video only; the game never shows interstitials or banners).</summary>
    public interface IAdProvider
    {
        bool RewardedReady { get; }
        /// <summary>Shows a rewarded ad; calls back with true only if the reward was earned.</summary>
        void ShowRewarded(Action<bool> done);
    }

    /// <summary>Implemented by a store adapter (Unity IAP, platform billing).</summary>
    public interface IStoreProvider
    {
        bool Available { get; }
        /// <summary>Localised price string, or null if the product is unknown.</summary>
        string PriceOf(string productId);
        void Purchase(string productId, Action<bool> done);
        void Restore(Action<IList<string>> ownedProductIds);
    }

    public sealed class Product
    {
        public string id, title, desc, icon;
        /// <summary>Pack id granted in the save (cosmetic packs and expansions) or null for remove-ads.</summary>
        public string grants;
    }

    /// <summary>
    /// Optional, never pushy: rewarded ads the player chooses to watch, one ad-free purchase, cosmetic packs
    /// and planet expansions. Nothing sold affects simulation balance and there is no energy system.
    /// With no SDK adapter registered (the default in this repository) every offer is simply hidden and the
    /// whole game remains playable offline.
    /// </summary>
    public sealed class Monetisation
    {
        public const string RemoveAds = "remove_ads";

        public static readonly Product[] Catalogue =
        {
            new Product { id = RemoveAds, title = "Supporter Pass", desc = "Removes every ad offer and grants the rewards automatically. Thank you!", icon = "favorite" },
            new Product { id = "pack_neon_nights", title = "Neon Nights Pack", desc = "A cosmetic theme and colour schemes for the brightest strip in the galaxy.", icon = "nightlife", grants = "neon_nights" },
            new Product { id = "pack_crystal_coast", title = "Crystal Coast Pack", desc = "Glittering cosmetic styles for the discerning resort magnate.", icon = "diamond", grants = "crystal_coast" },
            new Product { id = "expansion_frontier", title = "Frontier Worlds", desc = "Five extra planets to build on, from misty swamps to a silver moon. Same game, new horizons.", icon = "public", grants = "frontier" },
        };

        /// <summary>True while a rewarded ad is on screen.</summary>
        public static bool AdShowing { get; private set; }

        public IAdProvider Ads { get; private set; }
        public IStoreProvider Store { get; private set; }
        public event Action Changed;

        readonly SaveService saves;

        public Monetisation(SaveService saves) { this.saves = saves; }

        /// <summary>Called by an SDK adapter at startup (see docs/MONETISATION.md).</summary>
        public void Register(IAdProvider ads, IStoreProvider store)
        {
            Ads = ads ?? Ads; Store = store ?? Store;
            Changed?.Invoke();
        }

        public bool AdsRemoved => saves.Game.adsRemoved;
        public bool StoreAvailable => Store != null && Store.Available;
        /// <summary>True when a "watch to earn" button should be shown at all.</summary>
        public bool RewardedOffered => AdsRemoved || (Ads != null && Ads.RewardedReady);
        public bool Owns(string pack) => string.IsNullOrEmpty(pack) || saves.Game.Owns(pack);
        public bool OwnsProduct(Product p) => p.id == RemoveAds ? AdsRemoved : saves.Game.Owns(p.grants);
        public string PriceOf(Product p) => StoreAvailable ? Store.PriceOf(p.id) : null;

        /// <summary>Runs an optional rewarded ad (or grants immediately for supporters). The callback reports success.</summary>
        public void ShowRewarded(Action<bool> done)
        {
            if (AdsRemoved) { done?.Invoke(true); return; }
            if (Ads == null || !Ads.RewardedReady) { done?.Invoke(false); return; }
            AdShowing = true;
            Audio.Pause(true);
            // SDKs may report back on their own thread: finish on the main thread.
            Ads.ShowRewarded(ok => App.RunOnMainThread(() => { AdShowing = false; Audio.Pause(false); done?.Invoke(ok); }));
        }

        public void Purchase(Product p, Action<bool> done)
        {
            if (!StoreAvailable) { done?.Invoke(false); return; }
            Store.Purchase(p.id, ok => App.RunOnMainThread(() =>
            {
                if (ok) Grant(p.id);
                done?.Invoke(ok);
            }));
        }

        public void RestorePurchases(Action done)
        {
            if (!StoreAvailable) { done?.Invoke(); return; }
            Store.Restore(owned => App.RunOnMainThread(() =>
            {
                if (owned != null) foreach (string id in owned) Grant(id);
                done?.Invoke();
            }));
        }

        void Grant(string productId)
        {
            foreach (Product p in Catalogue)
            {
                if (p.id != productId) continue;
                if (p.id == RemoveAds) saves.Game.adsRemoved = true; else saves.Game.Grant(p.grants);
            }
            saves.SaveNow();
            Changed?.Invoke();
        }
    }
}
