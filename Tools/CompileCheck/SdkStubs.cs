// Signature-only stand-ins for the parts of Unity IAP 5.6 (com.unity.purchasing) and Google Mobile Ads 11.7
// (com.google.ads.mobile, with UMP) that Assets/PlanetResort/Monetisation uses, so the adapters can be
// type-checked without the packages:  dotnet build -p:Sdk=true
// Written from the packages' public API; nothing here runs. A real Editor compile with the packages installed
// remains the authority.
#if PLANETRESORT_SDK_STUBS
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable, Subscription }
    public class ProductDefinition { public ProductDefinition(string id, ProductType type) { this.id = id; } public string id { get; } }
    public class ProductMetadata { public string localizedPriceString => null; public decimal localizedPrice => 0m; public string isoCurrencyCode => null; }
    public class Product { public ProductDefinition definition => null; public ProductMetadata metadata => null; public bool availableToPurchase => false; }
    public class CartItem { public Product Product => null; }
    public interface ICart { IReadOnlyList<CartItem> Items(); }
    public interface IOrderInfo { string TransactionID { get; } string Receipt { get; } }
    public abstract class Order { public ICart CartOrdered => null; public IOrderInfo Info => null; }
    public class PendingOrder : Order { }
    public class ConfirmedOrder : Order { }
    public class DeferredOrder : Order { }
    public enum PurchaseFailureReason { UserCancelled, Unknown }
    public class FailedOrder : Order { public PurchaseFailureReason FailureReason => default; public string Details => null; }
    public class Orders { public IReadOnlyList<ConfirmedOrder> ConfirmedOrders => null; public IReadOnlyList<PendingOrder> PendingOrders => null; public IReadOnlyList<DeferredOrder> DeferredOrders => null; }
    public class StoreConnectionFailureDescription { }
    public class ProductFetchFailed { }
    public class PurchasesFetchFailureDescription { }
    public interface IRetryPolicy { }
    public class StoreController
    {
        public event Action<StoreConnectionFailureDescription> OnStoreDisconnected;
        public event Action<List<Product>> OnProductsFetched;
        public event Action<ProductFetchFailed> OnProductsFetchFailed;
        public event Action<Orders> OnPurchasesFetched;
        public event Action<PurchasesFetchFailureDescription> OnPurchasesFetchFailed;
        public event Action<PendingOrder> OnPurchasePending;
        public event Action<Order> OnPurchaseConfirmed;
        public event Action<FailedOrder> OnPurchaseFailed;
        public event Action<DeferredOrder> OnPurchaseDeferred;
        public Task Connect() => Task.CompletedTask;
        public void FetchProducts(List<ProductDefinition> products, IRetryPolicy retryPolicy = null) { }
        public void FetchPurchases() { }
        public Product GetProductById(string id) => null;
        public void PurchaseProduct(Product product) { }
        public void PurchaseProduct(string productId) { }
        public void ConfirmPurchase(PendingOrder order) { }
        public void RestoreTransactions(Action<bool, string> callback) { }
    }
    public static class UnityIAPServices { public static StoreController StoreController() => null; }
}

namespace GoogleMobileAds.Api
{
    public class AdRequest { }
    public class AdError { public string GetMessage() => null; }
    public class LoadAdError : AdError { }
    public class Reward { }
    public class InitializationStatus { }
    public static class MobileAds { public static void Initialize(Action<InitializationStatus> done) { } }
    public class RewardedAd
    {
        public static void Load(string adUnitId, AdRequest request, Action<RewardedAd, LoadAdError> done) { }
        public bool CanShowAd() => false;
        public void Show(Action<Reward> userRewardEarned) { }
        public void Destroy() { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
    }
    public class InterstitialAd
    {
        public static void Load(string adUnitId, AdRequest request, Action<InterstitialAd, LoadAdError> done) { }
        public bool CanShowAd() => false;
        public void Show() { }
        public void Destroy() { }
        public event Action OnAdFullScreenContentClosed;
        public event Action<AdError> OnAdFullScreenContentFailed;
    }
}

namespace GoogleMobileAds.Ump.Api
{
    public class FormError { }
    public class ConsentRequestParameters { }
    public enum PrivacyOptionsRequirementStatus { Unknown, NotRequired, Required }
    public static class ConsentInformation
    {
        public static void Update(ConsentRequestParameters request, Action<FormError> done) { }
        public static bool CanRequestAds() => false;
        public static PrivacyOptionsRequirementStatus PrivacyOptionsRequirementStatus => default;
    }
    public static class ConsentForm
    {
        public static void LoadAndShowConsentFormIfRequired(Action<FormError> done) { }
        public static void ShowPrivacyOptionsForm(Action<FormError> done) { }
    }
}
#endif
