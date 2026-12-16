#if PLANETRESORT_UNITY_IAP
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using PlanetResort.Game;
using GameProduct = PlanetResort.Game.Product;
using StoreProduct = UnityEngine.Purchasing.Product;

namespace PlanetResort.Platform
{
    /// <summary>
    /// Google Play and App Store purchases through Unity IAP 5 (com.unity.purchasing, which ships Play Billing
    /// Library 9). Every product in Monetisation.Catalogue is a non-consumable with the same id in both consoles.
    ///
    /// Flow: connect, fetch products (prices), fetch existing purchases (re-delivered into the save, so a
    /// reinstall on Android restores by itself). A purchase is granted when the store reports it pending, then
    /// confirmed; granting is idempotent, so a confirmation lost to a crash is simply delivered again next launch.
    /// </summary>
    public sealed class UnityIapStore : IStoreProvider
    {
        StoreController store;
        bool connected, productsReady;
        readonly Dictionary<string, Action<bool>> waiting = new Dictionary<string, Action<bool>>();
        Action<IList<string>> restoring;
        readonly List<string> restored = new List<string>();

        public bool Available => connected && productsReady;

        public async void Connect()
        {
            store = UnityIAPServices.StoreController();
            store.OnStoreDisconnected += OnDisconnected;
            store.OnProductsFetched += OnProductsFetched;
            store.OnProductsFetchFailed += failure => Debug.LogWarning("[IAP] Products could not be fetched: " + failure);
            store.OnPurchasesFetched += OnPurchasesFetched;
            store.OnPurchasesFetchFailed += failure => { Debug.LogWarning("[IAP] Purchases could not be fetched: " + failure); FinishRestore(); };
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += OnPurchaseFailed;
            store.OnPurchaseDeferred += OnPurchaseDeferred;

            try { await store.Connect(); }
            catch (Exception e) { Debug.LogWarning("[IAP] Store connection failed: " + e.Message); return; }
            connected = true;

            var definitions = new List<ProductDefinition>();
            foreach (GameProduct p in Monetisation.Catalogue) definitions.Add(new ProductDefinition(p.id, ProductType.NonConsumable));
            store.FetchProducts(definitions);
        }

        void OnDisconnected(StoreConnectionFailureDescription failure)
        {
            connected = false;
            Debug.LogWarning("[IAP] Store disconnected: " + failure);
            Main(() => App.Store?.NotifyChanged());
        }

        void OnProductsFetched(List<StoreProduct> products)
        {
            productsReady = true;
            store.FetchPurchases(); // owned items: delivered into the save by OnPurchasesFetched
            Main(() => App.Store?.NotifyChanged());
        }

        void OnPurchasesFetched(Orders orders)
        {
            var ids = new List<string>();
            foreach (var order in orders.ConfirmedOrders) ids.AddRange(ProductIds(order));
            foreach (var order in orders.PendingOrders) { ids.AddRange(ProductIds(order)); store.ConfirmPurchase(order); }
            Main(() =>
            {
                foreach (string id in ids) Deliver(id);
                restored.AddRange(ids);
                FinishRestore();
            });
        }

        void OnPurchasePending(PendingOrder order)
        {
            List<string> ids = ProductIds(order);
            // Grant first, then confirm: if the app dies in between, the store hands the order back next launch.
            Main(() =>
            {
                foreach (string id in ids)
                {
                    if (waiting.TryGetValue(id, out Action<bool> done)) { waiting.Remove(id); done?.Invoke(true); }
                    else Deliver(id); // Ask to Buy approved, a pending payment cleared, or bought on another device
                }
            });
            store.ConfirmPurchase(order);
        }

        void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed) { OnPurchaseFailed(failed); return; }
            List<string> ids = ProductIds(order);
            Main(() => { foreach (string id in ids) Deliver(id); });
        }

        void OnPurchaseFailed(FailedOrder order)
        {
            List<string> ids = ProductIds(order);
            Debug.Log("[IAP] Purchase not completed: " + order.FailureReason + " " + order.Details);
            Main(() =>
            {
                foreach (string id in ids)
                    if (waiting.TryGetValue(id, out Action<bool> done)) { waiting.Remove(id); done?.Invoke(false); }
            });
        }

        void OnPurchaseDeferred(DeferredOrder order)
        {
            List<string> ids = ProductIds(order);
            Main(() =>
            {
                foreach (string id in ids)
                    if (waiting.TryGetValue(id, out Action<bool> done))
                    {
                        waiting.Remove(id);
                        App.Store?.MarkPurchaseDeferred();
                        done?.Invoke(false);
                    }
            });
        }

        public string PriceOf(string productId)
        {
            StoreProduct p = Find(productId);
            return p != null ? p.metadata.localizedPriceString : null;
        }

        public bool TryGetPrice(string productId, out decimal amount, out string isoCurrency)
        {
            StoreProduct p = Find(productId);
            amount = p != null ? p.metadata.localizedPrice : 0m;
            isoCurrency = p != null ? p.metadata.isoCurrencyCode : null;
            return p != null && amount > 0m && !string.IsNullOrEmpty(isoCurrency);
        }

        public void Purchase(string productId, Action<bool> done)
        {
            StoreProduct p = Find(productId);
            if (!Available || p == null || waiting.ContainsKey(productId)) { done?.Invoke(false); return; }
            waiting[productId] = done;
            store.PurchaseProduct(p);
        }

        public void Restore(Action<IList<string>> ownedProductIds)
        {
            if (!Available) { ownedProductIds?.Invoke(new List<string>()); return; }
            if (restoring != null) return;
            restoring = ownedProductIds;
            restored.Clear();
            // App Store: asks StoreKit to sync first. Google Play has nothing to sync; owned items come from FetchPurchases.
            store.RestoreTransactions((ok, error) =>
            {
                if (!ok && !string.IsNullOrEmpty(error)) Debug.Log("[IAP] Restore: " + error);
                store.FetchPurchases();
            });
        }

        void FinishRestore()
        {
            if (restoring == null) return;
            Action<IList<string>> done = restoring;
            restoring = null;
            Main(() => done(new List<string>(restored)));
        }

        StoreProduct Find(string productId) => store != null && productsReady ? store.GetProductById(productId) : null;

        static List<string> ProductIds(Order order)
        {
            var ids = new List<string>();
            if (order?.CartOrdered == null) return ids;
            foreach (CartItem item in order.CartOrdered.Items())
                if (item?.Product?.definition != null) ids.Add(item.Product.definition.id);
            return ids;
        }

        static void Deliver(string productId) { if (App.Store != null && Monetisation.Find(productId) != null) App.Store.Grant(productId); }

        /// <summary>Store callbacks may arrive off the main thread; everything touching the game goes through here.</summary>
        static void Main(Action a) => App.RunOnMainThread(a);
    }
}
#endif
