using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Real-money purchases, through RevenueCat (https://www.revenuecat.com), which talks to
    /// the App Store and Google Play for us and checks every purchase on its servers.
    ///
    /// Connected only on an iPhone or Android build whose RevenueCat key is set in the
    /// shop catalog (<see cref="ShopCatalog.revenueCatAppleKey"/>,
    /// <see cref="ShopCatalog.revenueCatGoogleKey"/>). Until then, and in the editor, real-money
    /// deals show SOON as before.
    ///
    /// Every product is a one-time purchase, matched to its deal or coin pack by
    /// <see cref="ShopCatalog.Deal.productId"/>. A purchase gives the deal at once
    /// (<see cref="ShopAnimalGrid.Grant"/>). The ones bought once and kept (Double Coins,
    /// Unlimited Saves, All Keyboards, Everything) come back on Restore Purchases, and
    /// quietly at launch on a new phone or after a reinstall.
    /// </summary>
    public static class Purchases
    {
        public enum RestoreResult { NotConnected, NothingToRestore, Restored, Failed }
        public enum BuyResult { NotConnected, Bought, Cancelled, Failed }

        /// <summary>Google Play's word for one-time products; App Store ignores it.</summary>
        const string OneTime = "inapp";

        static global::Purchases _rc = null;
        static readonly Dictionary<string, string> _prices = new Dictionary<string, string>();
        static bool _buying;

        /// <summary>The store's prices arrived, or a purchase changed what is owned.</summary>
        public static event Action Changed;

        /// <summary>Whether a store is wired in and can be asked.</summary>
        public static bool Connected
        {
            get { return _rc != null && _rc.IsConfigured(); }
        }

        /// <summary>A purchase is on its way; another tap waits for it.</summary>
        public static bool Buying { get { return _buying; } }

        // ------------------------------------------------------------------ start-up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if (string.IsNullOrEmpty(ApiKey())) return;
            // RevenueCat's native side calls back by this object's name, so there is one,
            // and it lasts the whole run.
            var go = new GameObject("RevenueCat");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _rc = go.AddComponent<global::Purchases>();
            _rc.useRuntimeSetup = true;      // before its Start: it is configured from code
            go.AddComponent<Starter>();
#endif
        }

        static string ApiKey()
        {
            var shop = ShopCatalog.Load();
            if (shop == null) return null;
#if UNITY_IOS
            return shop.revenueCatAppleKey;
#elif UNITY_ANDROID
            return shop.revenueCatGoogleKey;
#else
            return null;
#endif
        }

        /// <summary>
        /// Configures RevenueCat once its component has started, then fetches the store's
        /// prices and gives back anything kept that this player already owns.
        /// </summary>
        [DefaultExecutionOrder(1000)]
        class Starter : MonoBehaviour
        {
            void Start()
            {
                if (_rc == null) return;
                try
                {
                    _rc.Configure(global::Purchases.PurchasesConfiguration.Builder.Init(ApiKey()).Build());
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PawType] RevenueCat could not start: " + e.Message);
                    return;
                }
                FetchPrices();
                // Kept purchases come back on a new phone without a tap. No sign-in prompt:
                // this only reads what RevenueCat already knows.
                _rc.GetCustomerInfo(delegate (global::Purchases.CustomerInfo info, global::Purchases.Error error)
                {
                    if (error == null && info != null && Restored(info.AllPurchasedProductIdentifiers) > 0) Raise();
                });
            }
        }

        static void FetchPrices()
        {
            var ids = new List<string>();
            foreach (var d in AllProducts()) if (!ids.Contains(d.productId)) ids.Add(d.productId);
            if (ids.Count == 0) return;
            _rc.GetProducts(ids.ToArray(), delegate (List<global::Purchases.StoreProduct> products, global::Purchases.Error error)
            {
                if (error != null) { Debug.LogWarning("[PawType] Store prices: " + error.Message); return; }
                foreach (var p in products)
                    if (p != null && !string.IsNullOrEmpty(p.Identifier) && !string.IsNullOrEmpty(p.PriceString))
                        _prices[p.Identifier] = p.PriceString;
                Raise();
            }, OneTime);
        }

        static void Raise()
        {
            var h = Changed;
            if (h != null) h();
        }

        // ------------------------------------------------------------------ prices, buying

        /// <summary>
        /// What a deal or coin pack costs, in the player's own currency once the store has
        /// said; until then the catalog's price label.
        /// </summary>
        public static string Price(ShopCatalog.Deal d)
        {
            if (d == null) return "";
            string p;
            if (!string.IsNullOrEmpty(d.productId) && _prices.TryGetValue(d.productId, out p)) return p;
            return d.priceLabel;
        }

        /// <summary>
        /// Buys a deal or coin pack through the store. On success what it holds is given
        /// before <paramref name="done"/> hears <see cref="BuyResult.Bought"/>.
        /// </summary>
        public static void Buy(ShopCatalog.Deal d, Action<BuyResult> done)
        {
            if (!Connected || d == null || string.IsNullOrEmpty(d.productId))
            {
                if (done != null) done(BuyResult.NotConnected);
                return;
            }
            if (_buying) return;
            _buying = true;
            var deal = d;
            _rc.PurchaseProduct(d.productId, delegate (global::Purchases.PurchaseResult r)
            {
                _buying = false;
                BuyResult result;
                if (r == null) result = BuyResult.Failed;
                else if (r.UserCancelled) result = BuyResult.Cancelled;
                else if (r.Error != null)
                {
                    Debug.LogWarning("[PawType] Purchase of " + deal.productId + " failed: " + r.Error.Message);
                    result = BuyResult.Failed;
                }
                else
                {
                    ShopAnimalGrid.Grant(deal);
                    result = BuyResult.Bought;
                }
                if (done != null) done(result);
                if (result == BuyResult.Bought) Raise();
            }, OneTime);
        }

        // ------------------------------------------------------------------ restoring

        /// <summary>
        /// Asks the store for this player's past purchases; <paramref name="done"/> hears how
        /// it went. Only from a tap on Restore Purchases: the store may ask the player to
        /// sign in.
        /// </summary>
        public static void Restore(Action<RestoreResult> done)
        {
            if (!Connected)
            {
                if (done != null) done(RestoreResult.NotConnected);
                return;
            }
            _rc.RestorePurchases(delegate (global::Purchases.CustomerInfo info, global::Purchases.Error error)
            {
                RestoreResult result;
                if (error != null || info == null)
                {
                    if (error != null) Debug.LogWarning("[PawType] Restore failed: " + error.Message);
                    result = RestoreResult.Failed;
                }
                else result = Restored(info.AllPurchasedProductIdentifiers) > 0 ? RestoreResult.Restored : RestoreResult.NothingToRestore;
                if (done != null) done(result);
                if (result == RestoreResult.Restored) Raise();
            });
        }

        /// <summary>
        /// Gives back every deal the store says this player owns that is bought once and
        /// kept, and is not already here; returns how many there were.
        /// </summary>
        public static int Restored(IEnumerable<string> productIds)
        {
            var shop = ShopCatalog.Load();
            if (shop == null || shop.deals == null || productIds == null) return 0;
            int count = 0;
            foreach (var id in productIds)
                foreach (var d in shop.deals)
                    if (d != null && d.productId == id && Restorable(d) && !ShopAnimalGrid.Owns(d))
                    {
                        ShopAnimalGrid.Grant(d);
                        count++;
                    }
            return count;
        }

        /// <summary>
        /// A deal the stores can restore: bought once and kept, with nothing in it that is
        /// used up (coins, power-ups or picks are the stores' consumables and never return).
        /// Double Coins, Unlimited Saves, All Keyboards and Everything.
        /// </summary>
        public static bool Restorable(ShopCatalog.Deal d)
        {
            if (d == null || !d.oncePerPlayer || d.payment != ShopCatalog.Payment.RealMoney) return false;
            if (d.coins > 0 || d.animalPicks > 0 || d.keyboardPicks > 0) return false;
            if (d.powerUps != null)
                foreach (var c in d.powerUps) if (c != null && c.amount > 0) return false;
            return true;
        }

        /// <summary>Every real-money deal and coin pack with a store product id.</summary>
        static IEnumerable<ShopCatalog.Deal> AllProducts()
        {
            var shop = ShopCatalog.Load();
            if (shop == null) yield break;
            if (shop.deals != null)
                foreach (var d in shop.deals)
                    if (d != null && d.payment == ShopCatalog.Payment.RealMoney && !string.IsNullOrEmpty(d.productId)) yield return d;
            if (shop.coinPacks != null)
                foreach (var d in shop.coinPacks)
                    if (d != null && d.payment == ShopCatalog.Payment.RealMoney && !string.IsNullOrEmpty(d.productId)) yield return d;
        }
    }
}
