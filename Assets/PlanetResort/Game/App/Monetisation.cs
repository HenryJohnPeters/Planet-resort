using System;
using System.Collections.Generic;
using System.Globalization;
using PlanetResort.Core;

namespace PlanetResort.Game
{
    /// <summary>Implemented by an ads SDK adapter (see Game/Monetisation/AdMobAds.cs). The game never shows banners.</summary>
    public interface IAdProvider
    {
        bool RewardedReady { get; }
        /// <summary>Shows a rewarded ad; calls back with true only if the reward was earned.</summary>
        void ShowRewarded(Action<bool> done);
        bool InterstitialReady { get; }
        /// <summary>Shows a full-screen advert; calls back when it has closed (or failed to show).</summary>
        void ShowInterstitial(Action done);
    }

    /// <summary>Implemented by a store adapter (see Game/Monetisation/UnityIapStore.cs).</summary>
    public interface IStoreProvider
    {
        bool Available { get; }
        /// <summary>Localised price string, or null if the product is unknown.</summary>
        string PriceOf(string productId);
        /// <summary>The store's numeric price and ISO currency, when it knows them (for honest "save x%" maths).</summary>
        bool TryGetPrice(string productId, out decimal amount, out string isoCurrency);
        void Purchase(string productId, Action<bool> done);
        void Restore(Action<IList<string>> ownedProductIds);
    }

    public sealed class Product
    {
        public string id, title, desc, icon;
        /// <summary>Pack id granted in the save (cosmetic packs and expansions) or null for remove-ads and First Class.</summary>
        public string grants;
        /// <summary>Selling points shown on the shop card.</summary>
        public string[] perks;
    }

    /// <summary>One line of the First Class comparison: what the free game has, and what First Class adds.</summary>
    public sealed class Perk
    {
        public string icon, title, detail, free;
    }

    /// <summary>
    /// The free game is complete and fair: six planets, the whole build catalogue and career, with optional
    /// rewarded adverts and an occasional full-screen advert at a natural break (see Core AdPacing).
    /// First Class is the full game, bought once (see Core FirstClass). Smaller purchases remain for players who
    /// only want one thing. Nothing is a subscription, nothing is consumable, and there is no energy system.
    /// With no store adapter registered every offer is hidden and the game stays fully playable offline.
    /// </summary>
    public sealed class Monetisation
    {
        public const string RemoveAds = "remove_ads";

        public static readonly Product[] Catalogue =
        {
            new Product
            {
                id = FirstClass.ProductId, title = "First Class", icon = "workspace_premium",
                desc = "The full game. Every planet, sandbox mode, no adverts ever and every style pack. One payment, yours for good.",
                perks = new[] { "All {planets} planets", "Sandbox mode", "No adverts, ever", "5× speed", "Every style pack", "8-hour welcome-back bonus" }
            },
            new Product { id = RemoveAds, title = "Supporter Pass", desc = "Removes every advert and grants the bonus rewards without watching. Thank you!", icon = "favorite" },
            new Product { id = "pack_neon_nights", title = "Neon Nights Pack", desc = "A cosmetic theme and colour schemes for the brightest strip in the galaxy.", icon = "nightlife", grants = "neon_nights" },
            new Product { id = "pack_crystal_coast", title = "Crystal Coast Pack", desc = "Glittering cosmetic styles for the discerning resort magnate.", icon = "diamond", grants = "crystal_coast" },
            new Product { id = "expansion_frontier", title = "Frontier Worlds", desc = "Five extra planets to build on, from misty swamps to a silver moon. Same game, new horizons.", icon = "public", grants = "frontier" },
        };

        /// <summary>How many planets the game has, read from the content so a new planet counts itself.</summary>
        static int PlanetCount => App.Data != null ? App.Data.Planets.Length : 13;

        /// <summary>A shop perk line, with {planets} replaced by the number of planets.</summary>
        public static string PerkText(string perk) => perk.Replace("{planets}", PlanetCount.ToString());

        /// <summary>The First Class comparison table. Numbers come from Core so the pitch can never drift from the rules.</summary>
        public static Perk[] Perks()
        {
            int free = FirstClass.FreePlanets.Length;
            int all = PlanetCount;
            return new[]
            {
                new Perk { icon = "public", title = "Every planet", detail = "All " + all + " worlds, including the Frontier expansion", free = free + " planets" },
                new Perk { icon = "all_inclusive", title = "Sandbox mode", detail = "Unlimited money and everything unlocked, on any planet", free = "—" },
                new Perk { icon = "tv_off", title = "No adverts, ever", detail = "Bonuses arrive without watching anything", free = "Adverts" },
                new Perk { icon = "fast_forward", title = FirstClass.MaxSpeed + "× speed", detail = "Watch the resort boom in fast-forward", free = FirstClass.FreeMaxSpeed + "×" },
                new Perk { icon = "palette", title = "Every style pack", detail = "Neon Nights, Crystal Coast and the Grand Hotel collection", free = "Base styles" },
                new Perk { icon = "beach_access", title = FirstClass.OfflineHours + "-hour welcome back", detail = "The tills keep ringing while you are away", free = FirstClass.FreeOfflineHours + " hours" },
                new Perk { icon = "redeem", title = "Grand-opening gift", detail = Economy.Format(FirstClass.GrandOpeningGift) + " for your resort, once", free = "—" },
            };
        }

        /// <summary>Products First Class contains, for the honest "save x%" line.</summary>
        public static readonly string[] FirstClassIncludes = { RemoveAds, "pack_neon_nights", "pack_crystal_coast", "expansion_frontier" };

        /// <summary>True while an advert is on screen.</summary>
        public static bool AdShowing { get; private set; }

        public IAdProvider Ads { get; private set; }
        public IStoreProvider Store { get; private set; }
        public event Action Changed;
        /// <summary>Raised once when First Class is newly granted (bought, restored or the paid edition), on the main thread.</summary>
        public event Action FirstClassGranted;
        /// <summary>Raised after an interstitial closes when it is time to mention that First Class ends them.</summary>
        public event Action InterstitialNudge;
        /// <summary>
        /// Set by an ads adapter whose consent SDK requires a way to revisit privacy choices (UMP). Settings shows a
        /// button that calls it while PrivacyOptionsRequired is true.
        /// </summary>
        public Action ShowPrivacyOptions;
        public Func<bool> PrivacyOptionsRequired;

        readonly SaveService saves;

        public Monetisation(SaveService saves) { this.saves = saves; }

        /// <summary>For adapters: the store connected or dropped, or prices arrived.</summary>
        public void NotifyChanged() => Changed?.Invoke();

        /// <summary>
        /// Set by a store adapter just before it reports a purchase as not completed because the payment is waiting
        /// (Ask to Buy, a pending cash payment). The item arrives by itself through Grant once it clears.
        /// Cleared by the next Purchase call.
        /// </summary>
        public bool LastPurchaseDeferred { get; private set; }
        public void MarkPurchaseDeferred() => LastPurchaseDeferred = true;

        /// <summary>Called by SDK adapters at startup (see docs/MONETISATION.md). A real adapter replaces the simulated one.</summary>
        public void Register(IAdProvider ads, IStoreProvider store)
        {
            if (FirstClass.Edition) ads = null; // the paid edition never starts an advert SDK
            Ads = ads ?? Ads; Store = store ?? Store;
            Changed?.Invoke();
        }

        SaveGame Save => saves.Game;
        public bool HasFirstClass => FirstClass.Has(Save);
        public bool AdsRemoved => FirstClass.AdsRemoved(Save);
        public bool StoreAvailable => Store != null && Store.Available;
        /// <summary>True when a "watch to earn" button should be shown at all.</summary>
        public bool RewardedOffered => AdsRemoved || (Ads != null && Ads.RewardedReady);
        public bool Owns(string pack) => FirstClass.OwnsPack(Save, pack);

        public bool OwnsProduct(Product p)
        {
            if (p.id == FirstClass.ProductId) return HasFirstClass;
            if (p.id == RemoveAds) return AdsRemoved;
            return Owns(p.grants);
        }

        /// <summary>True when the product is owned only because First Class includes it.</summary>
        public bool IncludedInFirstClass(Product p)
        {
            if (!HasFirstClass || p.id == FirstClass.ProductId) return false;
            return p.id == RemoveAds ? !Save.adsRemoved : !Save.Owns(p.grants);
        }

        public string PriceOf(Product p) => StoreAvailable ? Store.PriceOf(p.id) : null;
        public string PriceOf(string productId) => StoreAvailable ? Store.PriceOf(productId) : null;
        public static Product Find(string productId) => Array.Find(Catalogue, p => p.id == productId);

        /// <summary>
        /// How much First Class saves against buying what it contains separately, from the store's real prices in a
        /// single currency. 0 when the store cannot say (the UI then shows no saving at all rather than guess).
        /// </summary>
        public int FirstClassSavingPercent()
        {
            if (!StoreAvailable || !Store.TryGetPrice(FirstClass.ProductId, out decimal full, out string currency) || full <= 0m) return 0;
            decimal sum = 0m;
            foreach (string id in FirstClassIncludes)
            {
                if (!Store.TryGetPrice(id, out decimal part, out string c) || c != currency) return 0;
                sum += part;
            }
            if (sum <= full) return 0;
            return (int)Math.Floor((sum - full) / sum * 100m);
        }

        /// <summary>Runs an optional rewarded ad (or grants immediately without adverts). The callback reports success.</summary>
        public void ShowRewarded(Action<bool> done)
        {
            if (AdsRemoved) { done?.Invoke(true); return; }
            if (Ads == null || !Ads.RewardedReady || AdShowing) { done?.Invoke(false); return; }
            AdShowing = true;
            Audio.Pause(true);
            // SDKs may report back on their own thread: finish on the main thread.
            Ads.ShowRewarded(ok => App.RunOnMainThread(() =>
            {
                AdShowing = false; Audio.Pause(false);
                AdPacing.RewardedShown(Save, saves.PlaySecondsNow);
                done?.Invoke(ok);
            }));
        }

        /// <summary>
        /// At a natural break (leaving a resort, switching planets) shows a full-screen advert if one is due under
        /// AdPacing, then continues. Never for First Class or Supporter Pass holders.
        /// </summary>
        public void MaybeInterstitial(Action then)
        {
            if (AdShowing || Ads == null || !Ads.InterstitialReady || !AdPacing.InterstitialDue(Save, saves.PlaySecondsNow)) { then?.Invoke(); return; }
            AdShowing = true;
            Audio.Pause(true);
            Ads.ShowInterstitial(() => App.RunOnMainThread(() =>
            {
                AdShowing = false; Audio.Pause(false);
                AdPacing.InterstitialShown(Save, saves.PlaySecondsNow);
                saves.SaveNow();
                then?.Invoke();
                if (AdPacing.ShouldNudge(Save) && StoreAvailable) InterstitialNudge?.Invoke();
            }));
        }

        public void Purchase(Product p, Action<bool> done)
        {
            LastPurchaseDeferred = false;
            if (!StoreAvailable) { done?.Invoke(false); return; }
            // Every product is non-consumable: never charge twice for something already owned.
            if (OwnsProduct(p) && !IncludedInFirstClass(p)) { Changed?.Invoke(); done?.Invoke(true); return; }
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
                Changed?.Invoke();
                done?.Invoke();
            }));
        }

        /// <summary>
        /// Records a purchase. Also the entry point for an adapter that learns of a purchase outside a Purchase
        /// call (a deferred or "ask to buy" payment that completes later, or one finished on another device).
        /// </summary>
        public void Grant(string productId)
        {
            bool newFirstClass = false;
            foreach (Product p in Catalogue)
            {
                if (p.id != productId) continue;
                if (p.id == FirstClass.ProductId) newFirstClass = FirstClass.Grant(Save);
                else if (p.id == RemoveAds) Save.adsRemoved = true;
                else Save.Grant(p.grants);
            }
            saves.SaveNow();
            Changed?.Invoke();
            if (newFirstClass) FirstClassGranted?.Invoke();
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// Stand-ins so every offer and advert flow can be exercised in the Editor and development builds. A real
    /// adapter registered later replaces them. Release builds never contain these.
    /// </summary>
    public sealed class SimulatedAds : IAdProvider
    {
        public bool RewardedReady => true;
        public bool InterstitialReady => true;

        public void ShowRewarded(Action<bool> done)
        {
            Dialogs.Confirm("Simulated advert", "A rewarded advert would play here. Did the player watch it to the end?", "Watched",
                () => done?.Invoke(true), false, "Skipped", "smart_display", () => done?.Invoke(false));
        }

        public void ShowInterstitial(Action done)
        {
            Dialogs.Info("Simulated advert", "A full-screen advert would play here.", "Close", done, "smart_display");
        }
    }

    public sealed class SimulatedStore : IStoreProvider
    {
        static readonly Dictionary<string, decimal> Prices = new Dictionary<string, decimal>
        {
            { FirstClass.ProductId, 5.99m }, { Monetisation.RemoveAds, 2.99m }, { "pack_neon_nights", 1.99m },
            { "pack_crystal_coast", 1.99m }, { "expansion_frontier", 2.99m },
        };
        readonly HashSet<string> owned = new HashSet<string>();

        public bool Available => true;
        public string PriceOf(string productId) => Prices.TryGetValue(productId, out decimal p) ? "£" + p.ToString("0.00", CultureInfo.InvariantCulture) : null;

        public bool TryGetPrice(string productId, out decimal amount, out string isoCurrency)
        {
            isoCurrency = "GBP";
            return Prices.TryGetValue(productId, out amount);
        }

        public void Purchase(string productId, Action<bool> done)
        {
            Dialogs.Confirm("Simulated purchase", "Buy " + productId + " for " + PriceOf(productId) + "? Nothing is charged in this build.", "Buy",
                () => { owned.Add(productId); done?.Invoke(true); }, false, "Cancel", "storefront", () => done?.Invoke(false));
        }

        public void Restore(Action<IList<string>> ownedProductIds) { ownedProductIds?.Invoke(new List<string>(owned)); }
    }
#endif
}
