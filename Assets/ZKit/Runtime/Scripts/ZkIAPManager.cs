using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using ZKitSDK;
#if ZKIT
using GameAnalyticsSDK;
#endif
using System;
using System.Linq;
#if zkValidation
using UnityEngine.Purchasing.Security;
#endif
using System.Threading.Tasks;

namespace ZKitSDK
{
    public class ZkIAPManager : MonoBehaviour
    {
        private StoreController controller;
        public delegate void OnPurchaseCompleted(bool success);
        private event OnPurchaseCompleted m_OnPurchaseCompleted;
        // Product the waiting callback is for: an order for another product (re-delivered, approved later) doesn't fire it.
        private string m_PendingProductId;

        // Transaction IDs already granted, so an order the store delivers again isn't granted twice.
        private const string GrantedKey = "ZK_IAP_GrantedTransactions";
        private const int GrantedMax = 100;
        private List<string> m_Granted;
        // Paid purchases not given to the player yet (no callback was waiting, or the game's handler returned false).
        // Kept unconfirmed: the next BuyProduct of that product gives it without charging again.
        private readonly List<PendingOrder> m_LatePurchases = new List<PendingOrder>();
        public bool isConnected = false;
        private bool m_IsConnecting;
        private bool m_IsFetchingProducts;
#if zkValidation
        CrossPlatformValidator m_CrossPlatformValidator;
#endif
        // Called fire-and-forget, so failures are caught and logged here instead of being lost.
        public async Task Initialize()
        {
            if (controller != null) return;
            try
            {
                await InitializeInternal();
            }
            catch (Exception ex)
            {
                Debug.LogError("ZK IAP--> Initialize failed: " + ex);
            }
        }

        private async Task InitializeInternal()
        {
            controller = UnityIAPServices.StoreController();


            //Main Events
            controller.OnPurchasePending += OnPurchasePending;
            controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
            controller.OnPurchaseFailed += OnPurchFailed;

            //UnNeccasary events for now, but can be used in future if needed
            controller.OnAuthAccountChanged += OnAuthAccountChanged;
            controller.OnCheckEntitlement += OnCheckEntitlement;
            controller.OnProductsFetched += OnProductsFetched;
            controller.OnProductsFetchFailed += OnProdFetchFail;
            controller.OnPurchaseDeferred += OnPurchaseDeferred;
            controller.OnPurchasesFetched += OnPurchFetched;
            controller.OnPurchasesFetchFailed += OnPurchFetchFailed;
            controller.OnStoreConnected += OnConnected;
            controller.OnStoreDisconnected += OnDisconnected;

            InitializeValidator();
            StartCoroutine(ReconnectWhenOnline());
            await ConnectStore(); // products are fetched in OnConnected, purchases in OnProductsFetched
        }

        #region -- Connection --

        private bool IsReady => isConnected && controller.GetProducts().Count > 0;

        private async Task ConnectStore()
        {
            if (m_IsConnecting) return;
            m_IsConnecting = true;
            try
            {
                await controller.Connect();
            }
            catch (Exception ex)
            {
                Debug.LogError("ZK IAP--> Connect failed: " + ex);
            }
            finally
            {
                m_IsConnecting = false;
            }
        }

        // Unity IAP stops retrying after a while (e.g. the game was started offline), so try again
        // when the player comes back to the game, gets online, or uses the shop.
        private void EnsureReady()
        {
            if (controller == null || IsReady) return;

            if (!isConnected) _ = ConnectStore();
            else FetchProducts();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) EnsureReady();
        }

        private IEnumerator ReconnectWhenOnline()
        {
            var wait = new WaitForSecondsRealtime(5f);
            bool wasOffline = Application.internetReachability == NetworkReachability.NotReachable;
            while (true)
            {
                yield return wait;
                bool isOffline = Application.internetReachability == NetworkReachability.NotReachable;
                if (wasOffline && !isOffline) EnsureReady();
                wasOffline = isOffline;
            }
        }

        #endregion

        private void InitializeValidator()
        {
            //Cannot get  GooglePlayTangle.Data(),  AppleTangle.Data(), from upm package so commented validation
#if zkValidation
            try
            {
                m_CrossPlatformValidator = new CrossPlatformValidator(
                    GooglePlayTangle.Data(),
                    AppleTangle.Data(),
                    Application.identifier
                );
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"ZK IAP--> Failed to initialize CrossPlatformValidator: {ex.Message}");
            }
#endif
        }

        // Every pending order comes here: one just bought, one left unconfirmed in an earlier session, or a deferred
        // one (Ask to Buy) approved later. It is confirmed only once the reward is granted and saved; otherwise it
        // stays pending: the next BuyProduct of that product, or a later launch, tries again.
        private void OnPurchasePending(PendingOrder order)
        {
            // Add your validations here before confirming the purchase.
            ValidatePurchaseIfPossible(order);

            string productId = GetProductId(order);
            string transactionId = order.Info?.TransactionID;
            if (string.IsNullOrEmpty(productId))
            {
                Debug.LogError("ZK IAP--> Pending order without a product, left unconfirmed: " + transactionId);
                return;
            }

            // Already given, only the confirmation did not reach the store. Without a handler the callback is
            // what gives the reward, so it must not run a second time for a consumable.
            if (WasGranted(transactionId))
            {
                Debug.Log("ZK IAP--> Already granted: " + productId + " (" + transactionId + ")");
                if (ZKit.PurchaseHandler != null || !IsConsumable(order)) ReportResult(productId, true);
                controller.ConfirmPurchase(order);
                return;
            }

            m_LatePurchases.RemoveAll(late => late.Info?.TransactionID == transactionId);
            if (!Grant(productId, transactionId))
            {
                m_LatePurchases.Add(order);
                Debug.LogWarning("ZK IAP--> Paid but not given yet, the next BuyProduct gives it to the player: " + productId);
                ReportResult(productId, false);
                return;
            }

            Debug.Log("ZK IAP--> Reward Granted: " + productId);
            ReportResult(productId, true);   // legacy games (no PurchaseHandler) grant in this callback
            // Saved before confirming: if that fails, the store delivers it again and it must not be granted twice.
            RememberGranted(transactionId);
            if (!IsConsumable(order)) RememberGranted(OwnedKey(productId));
            controller.ConfirmPurchase(order);
        }

        // Gives the reward for one transaction, once. True when it is granted (now or earlier).
        private bool Grant(string productId, string transactionId)
        {
            if (WasGranted(transactionId))
            {
                Debug.Log("ZK IAP--> Already granted: " + productId + " (" + transactionId + ")");
                return true;
            }

            bool granted;
            if (IsNoAdsProduct(productId))
            {
                GrantNoAds(productId);
                granted = true;
            }
            else if (ZKit.PurchaseHandler != null)
            {
                try
                {
                    granted = ZKit.PurchaseHandler(productId, transactionId);
                }
                catch (Exception ex)
                {
                    Debug.LogError("ZK IAP--> PurchaseHandler failed for " + productId + ": " + ex);
                    granted = false;
                }
            }
            else
            {
                // Legacy: the BuyProduct callback grants. With no callback waiting for this product nothing would.
                return m_OnPurchaseCompleted != null && m_PendingProductId == productId;
            }

            if (granted) RememberGranted(transactionId);
            return granted;
        }

        // Fires the waiting BuyProduct callback if it is for this product (null = any).
        private void ReportResult(string productId, bool success)
        {
            if (m_OnPurchaseCompleted == null) return;
            if (productId != null && m_PendingProductId != null && productId != m_PendingProductId) return;
            var callback = m_OnPurchaseCompleted;
            m_OnPurchaseCompleted = null;
            m_PendingProductId = null;
            try
            {
                callback.Invoke(success);
            }
            catch (Exception ex)
            {
                // A bug in the game's code must not stop the purchase from being confirmed.
                Debug.LogException(ex);
            }
        }

        // An earlier purchase that never got an answer from the store.
        private void CancelWaitingPurchase() => ReportResult(null, false);

        private static string GetProductId(Order order) =>
            order.CartOrdered?.Items()?.FirstOrDefault()?.Product?.definition?.id;

        private static bool IsConsumable(Order order) =>
            order.CartOrdered?.Items()?.FirstOrDefault()?.Product?.definition?.type == ProductType.Consumable;

        private List<string> GrantedList =>
            m_Granted ??= new List<string>(PlayerPrefs.GetString(GrantedKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));

        private bool WasGranted(string transactionId) =>
            !string.IsNullOrEmpty(transactionId) && GrantedList.Contains(transactionId);

        private static string OwnedKey(string productId) => "owned:" + productId;

        private void RememberGranted(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || GrantedList.Contains(transactionId)) return;
            GrantedList.Add(transactionId);
            while (GrantedList.Count > GrantedMax) GrantedList.RemoveAt(0);
            PlayerPrefs.SetString(GrantedKey, string.Join("\n", GrantedList));
            PlayerPrefs.Save();
        }

        private void ForgetGranted(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || !GrantedList.Remove(transactionId)) return;
            PlayerPrefs.SetString(GrantedKey, string.Join("\n", GrantedList));
            PlayerPrefs.Save();
        }

        private static bool IsNoAdsProduct(string productId) =>
            !string.IsNullOrEmpty(productId) && productId == ZKit.PlatformSettings?.NoAdsProductID;

        void OnPurchaseConfirmed(Order order)
        {
            switch (order)
            {
                case FailedOrder failedOrder:

                    Debug.Log($"ZK IAP--> Purchase confirmation failed: {GetProductId(failedOrder)}, {failedOrder.FailureReason.ToString()}, {failedOrder.Details}");
                    break;
                case ConfirmedOrder:
                    // A confirmed consumable never comes back. Non-consumables do, on every start, so their IDs are kept.
                    if (IsConsumable(order)) ForgetGranted(order.Info?.TransactionID);
                    StartCoroutine(SendAnalyticsWhenReady(order));
                    Debug.Log($"ZK IAP--> Purchase completed:  {GetProductId(order)}");
                    break;
            }
        }
        private void OnPurchFailed(FailedOrder order)
        {
            Debug.LogError($"ZK IAP--> Purchase Failed: {GetProductId(order)}, {order.FailureReason}, {order.Details}");
            ReportResult(GetProductId(order), false);
        }

        private void OnPurchFetchFailed(PurchasesFetchFailureDescription description)
        {
            Debug.LogError("ZK IAP--> Purchase Fetch Failed" + description.Message);
        }

        // Called after FetchPurchases(): on every start, and when RestoreTransactions() succeeds.
        // This is where owned non-consumables (No Ads) are actually restored.
        private void OnPurchFetched(Orders orders)
        {
            Debug.Log("ZK IAP--> Purchases fetched, confirmed: " + orders.ConfirmedOrders.Count);
            foreach (var order in orders.ConfirmedOrders)
            {
                foreach (var item in order.CartOrdered.Items())
                {
                    var definition = item?.Product?.definition;
                    if (definition == null) continue;
                    if (IsNoAdsProduct(definition.id))
                    {
                        GrantNoAds(definition.id);
                    }
                    else if (definition.type == ProductType.NonConsumable && ZKit.PurchaseHandler != null)
                    {
                        // Restore: owned non-consumables go through the game's handler, once per install. Remembered by
                        // product too: this runs on every start, and a restored order may have another or no transaction ID.
                        string owned = OwnedKey(definition.id);
                        if (!WasGranted(owned) && Grant(definition.id, order.Info?.TransactionID)) RememberGranted(owned);
                    }
                }
            }
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            // Waiting for approval (Ask to Buy, pending payment). Not granted now: if it is approved, the store
            // delivers it through OnPurchasePending, even in a later session.
            // The callback is answered now, so the game's shop doesn't wait for it.
            Debug.LogWarning("ZK IAP--> Purchase deferred, waiting for approval: " + GetProductId(order));
            ReportResult(GetProductId(order), false);
        }

        private void OnProdFetchFail(ProductFetchFailed failed)
        {
            m_IsFetchingProducts = false;
            Debug.LogError("ZK IAP--> Fetch prod Failed! Reason: " + failed.FailureReason);
            foreach (var product in failed.FailedFetchProducts)
            {
                Debug.LogError("ZK IAP--> Failed product ID: " + product.id);
            }
        }

        private void OnProductsFetched(List<Product> list)
        {
            foreach (var item in list)
            {
                Debug.Log("ZK IAP--> Fetched prod " + item);
            }
            m_IsFetchingProducts = false;
            // Restores No Ads after a reinstall and brings back purchases that were never confirmed.
            if (list.Count > 0) controller.FetchPurchases();
        }

        private void OnCheckEntitlement(Entitlement entitlement)
        {
            Debug.Log("ZK IAP--> CheckEntitlement " + entitlement.Product);
            Debug.Log("ZK IAP--> CheckEntitlement " + entitlement.ErrorMessage);
            Debug.Log("ZK IAP--> CheckEntitlement " + entitlement.Status);
        }

        private void OnAuthAccountChanged()
        {
            Debug.Log("ZK IAP--> OnAuthAccountChanged");
        }

        void FetchProducts()
        {
            if (m_IsFetchingProducts) return;

            var platform = ZKit.PlatformSettings;
            var products = new List<ProductDefinition>();
            if (platform?.Products != null)
            {
                foreach (var item in platform.Products)
                {
                    if (item != null && !string.IsNullOrEmpty(item.ID) && products.All(p => p.id != item.ID))
                    {
                        products.Add(new(item.ID, item.ProductType));
                    }
                }
            }

            string noAdsId = platform?.NoAdsProductID;
            if (!string.IsNullOrEmpty(noAdsId) && products.All(p => p.id != noAdsId))
            {
                products.Add(new(noAdsId, ProductType.NonConsumable));
            }

            if (products.Count == 0)
            {
                Debug.LogWarning("ZK IAP--> No product IDs in ZKitSettings");
                return;
            }

            Debug.Log("ZK IAP-->  Initializing product: " + products.Count);
            m_IsFetchingProducts = true;
            controller.FetchProducts(products);
        }

        bool isFirsttime()
        {
            if (PlayerPrefs.GetInt(ZkConstants.FirstIAP, 0) == 0)
            {
                PlayerPrefs.SetInt(ZkConstants.FirstIAP, 1);
                return true;
            }
            return false;
        }

        public void OnConnected()
        {
            Debug.Log("ZK IAP--> IAPMANGER initialized");
            isConnected = true;
            FetchProducts();
        }
        public void OnDisconnected(StoreConnectionFailureDescription description)
        {
            Debug.Log("ZK IAP--> IAPMANGER disconnected " + description.Message.ToString());
            isConnected = false;
        }


        public void RestorePurchase()
        {
            Debug.Log("ZK IAP--> RestorePurchase");
            EnsureReady();
            controller.RestoreTransactions(OnRestore);
        }


        private void OnRestore(bool success, string error)
        {
            string message;
            if (success)
            {
                // success only means the restore request completed, not that No Ads is owned.
                // Ownership is checked in OnPurchFetched, which IAP calls after a successful restore.
                message = "ZK-> Restore request completed, checking fetched purchases";
            }
            else
            {
                message = "ZK-> Restore failed with error: " + error;
            }

            Debug.Log(message);
        }

        public void ValidatePurchaseIfPossible(PendingOrder order)
        {
            if (CanCrossPlatformValidate())
            {
                ValidatePurchase(order);
            }
            else
            {
                Debug.Log("ZK IAP--> Cannot Validate: " + order.Info.Receipt);
            }
        }

        bool CanCrossPlatformValidate()
        {
#if zkValidation
            return IsGooglePlay() ||
                   Application.platform == RuntimePlatform.IPhonePlayer ||
                   Application.platform == RuntimePlatform.OSXPlayer ||
                   Application.platform == RuntimePlatform.tvOS;
#endif
            return false;
        }

        void ValidatePurchase(PendingOrder orderInfo)
        {
#if zkValidation
            try
            {
                var result = m_CrossPlatformValidator.Validate(orderInfo.Info.Receipt);

                if (IsGooglePlay())
                {
                    Debug.Log("Validated Receipt. Contents:");
                    foreach (IPurchaseReceipt productReceipt in result)
                    {
                        Debug.Log(productReceipt.productID);
                    }
                }
                else
                {
                    Debug.Log("Validated Receipt.");
                }
            }
            catch (IAPSecurityException ex)
            {
                Debug.LogError("Invalid receipt, not unlocking content. " + ex);
            }
#endif
        }

        bool IsGooglePlay()
        {
            return Application.platform == RuntimePlatform.Android && DefaultStoreHelper.GetDefaultStoreName() == UnityEngine.Purchasing.GooglePlay.Name;
        }

        public void OnPurchaseClicked(string productId, OnPurchaseCompleted onPurchaseCompleted)
        {
            if (productId == null)
            {
                Debug.LogError("ZK IAP--> productId is null");
                onPurchaseCompleted?.Invoke(false);

                return;
            }

            if (onPurchaseCompleted == null)
            {
                Debug.LogError("ZK IAP--> onPurchaseCompleted is null");
                onPurchaseCompleted?.Invoke(false);
                return;
            }
            if (controller == null)
            {
                Debug.LogError("ZK IAP--> controller is null");
                onPurchaseCompleted?.Invoke(false);
                return;
            }

            var paidOrder = m_LatePurchases.FirstOrDefault(late => GetProductId(late) == productId);
            if (paidOrder != null)
            {
                Debug.Log("ZK IAP--> Already paid, giving it without a new purchase: " + productId);
                CancelWaitingPurchase();
                m_OnPurchaseCompleted = onPurchaseCompleted;
                m_PendingProductId = productId;
                OnPurchasePending(paidOrder);
                return;
            }

            if (controller.GetProducts().Count == 0)
            {
                Debug.LogError("ZK IAP--> No products available for purchase");
                EnsureReady();
                onPurchaseCompleted?.Invoke(false);
                return;
            }
            var product = controller.GetProducts().FirstOrDefault(product => product.definition.id == productId);
            Debug.Log("ZK IAP--> Purchase clicked: " + productId);
            if (product == null)
            {
                Debug.LogError($"ZK IAP--> The product service has no product with the ID {productId}");
                onPurchaseCompleted.Invoke(false);
                return;
            }

            CancelWaitingPurchase();
            m_OnPurchaseCompleted = onPurchaseCompleted;
            m_PendingProductId = productId;
            controller.PurchaseProduct(product);
        }

        // A purchase from an earlier session can arrive before GameAnalytics and the product prices are ready.
        private IEnumerator SendAnalyticsWhenReady(Order order)
        {
#if ZKIT
            while (!GameAnalytics.Initialized) yield return null;
#endif
            while (!IsReady) yield return null;
            SendAnalytics(order);
        }

        public void SendAnalytics(Order order)
        {
            // 1. Guard against empty order items
            var cartItems = order.CartOrdered.Items();
            if (cartItems == null || !cartItems.Any())
            {
                Debug.LogWarning("ZK IAP--> SendAnalytics skipped: No items found in order.");
                return;
            }

            Product product = cartItems.First().Product;
            if (product == null) return;
            product = controller.GetProductById(product.definition.id) ?? product; // the fetched one has the price

            // 2. Extract product details safely
            decimal priceDecimal = product.metadata.localizedPrice;
            double unitPrice = decimal.ToDouble(priceDecimal);
            string productId = product.definition.id;
            string currencyCode = product.metadata.isoCurrencyCode;

            // Safely convert price to cents (integer) for GameAnalytics
            int priceInCents = decimal.ToInt32(priceDecimal * 100);

            // 3. GameAnalytics business event
#if ZKIT
            GameAnalytics.NewBusinessEvent(currencyCode, priceInCents, product.definition.type.ToString(), productId, "Default");
#endif
            Debug.Log($"ZK IAP--> Purchase Analytics logged for price: {unitPrice} {currencyCode}");
            IncreaseIAPCount();

            // 4. Level & Design Events
            int level = -1;
            try
            {
                level = GetLevel();
            }
            catch (Exception ex)
            {
                Debug.LogError($"ZK IAP--> Error getting level: {ex}");
            }
            finally
            {
#if ZKIT
                GameAnalytics.NewDesignEvent($"iap_level:level_{level:D3}");
                if (isFirsttime())
                {
                    GameAnalytics.NewDesignEvent($"iap_first_level:level_{level:D3}");
                    GameAnalytics.NewDesignEvent($"iap_first_day:day_{ZKit.GetDaySinceInstall():D3}");
                }
#endif
            }
            Debug.Log("ZK IAP--> Analytics completed for product ID: " + productId);

        }

        private void GrantNoAds(string id)
        {
            PlayerPrefs.SetInt(ZkConstants.PremiumUserPref, 1);
            PlayerPrefs.Save();
            ZKit.DisableAds();
            Debug.Log("ZK IAP--> No Ads granted: " + id);
        }

        private int GetLevel()
        {
            return PlayerPrefs.GetInt("player_level", 1);
        }

        public bool IsInitialized()
        {
            return controller != null;
        }
        public string GetProductPrice(string id)
        {
            if (IsInitialized())
            {
                Product product = controller.GetProductById(id);
                if (product != null && product.metadata != null)
                {
                    return product.metadata.localizedPriceString;
                }
            }

            // Fallback price for testing in the editor
            return Application.isEditor ? "$4.99 (Test Price)" : "N/A";
        }

        public void IncreaseIAPCount()
        {
            int Count = PlayerPrefs.GetInt(ZkConstants.IAPCount, 0);
            Count++;
            PlayerPrefs.SetInt(ZkConstants.IAPCount, Count);
        }
        // public void IncreaseRevenueCount(float amount)
        // {
        //     float Count = PlayerPrefs.GetFloat(ZkConstants.IAPRevenuePref, 0);
        //     Count += amount;
        //     PlayerPrefs.SetFloat(ZkConstants.IAPRevenuePref, Count);
        // }
        // public int GetIAPConversionValue()
        // {
        //     float Count = PlayerPrefs.GetFloat(ZkConstants.IAPRevenuePref, 0);
        //     switch (Count)
        //     {
        //         case < 0.5f: return 0;
        //         case < 1: return 8;
        //         case < 3: return 16;
        //         case < 7: return 16;
        //         case < 12: return 24;
        //         default: return 36;
        //     }
        // }
    }
}