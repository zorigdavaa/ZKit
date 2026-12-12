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
        private ZKitSettingsScriptableObject m_Settings;
        public delegate void OnPurchaseCompleted(bool success);
        private event OnPurchaseCompleted m_OnPurchaseCompleted;
        // Product the waiting callback is for: an order for another product (re-delivered, approved later) doesn't fire it.
        private string m_PendingProductId;

        // Transaction IDs already granted, so an order the store delivers again isn't granted twice.
        private const string GrantedKey = "ZK_IAP_GrantedTransactions";
        private const int GrantedMax = 100;
        private List<string> m_Granted;
        public bool isConnected = false;
#if zkValidation
        CrossPlatformValidator m_CrossPlatformValidator;
#endif
        // Called fire-and-forget, so failures are caught and logged here instead of being lost.
        public async Task Initialize()
        {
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
            m_Settings = ZKit.Settings;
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

            await controller.Connect();
            FetchProducts();
            InitializeValidator();
        }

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
        // stays pending and the store delivers it again on a later launch.
        private void OnPurchasePending(PendingOrder order)
        {
            // Add your validations here before confirming the purchase.
            ValidatePurchaseIfPossible(order);

            string productId = order.CartOrdered.Items().FirstOrDefault()?.Product?.definition?.id;
            if (string.IsNullOrEmpty(productId))
            {
                Debug.LogError("ZK IAP--> Pending order without a product, left unconfirmed: " + order.Info?.TransactionID);
                return;
            }

            if (!Grant(productId, order.Info?.TransactionID))
            {
                Debug.LogWarning("ZK IAP--> Not granted, left unconfirmed so the store delivers it again: " + productId);
                ReportResult(productId, false);
                return;
            }

            Debug.Log("ZK IAP--> Reward Granted: " + productId);
            ReportResult(productId, true);   // legacy games (no PurchaseHandler) grant in this callback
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
                BuyNoAds(productId);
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
                granted = m_OnPurchaseCompleted != null && m_PendingProductId == productId;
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
            callback.Invoke(success);
        }

        private List<string> GrantedList =>
            m_Granted ??= new List<string>(PlayerPrefs.GetString(GrantedKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));

        private bool WasGranted(string transactionId) =>
            !string.IsNullOrEmpty(transactionId) && GrantedList.Contains(transactionId);

        private void RememberGranted(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || GrantedList.Contains(transactionId)) return;
            GrantedList.Add(transactionId);
            while (GrantedList.Count > GrantedMax) GrantedList.RemoveAt(0);
            PlayerPrefs.SetString(GrantedKey, string.Join("\n", GrantedList));
            PlayerPrefs.Save();
        }

        private bool IsNoAdsProduct(string productId)
        {
            var platform = Application.platform == RuntimePlatform.IPhonePlayer ? m_Settings.iOS : m_Settings.Android;
            return platform != null && !string.IsNullOrEmpty(platform.NoAdsProductID) && productId == platform.NoAdsProductID;
        }
        void OnPurchaseConfirmed(Order order)
        {
            switch (order)
            {
                case FailedOrder failedOrder:

                    Debug.Log($"ZK IAP--> Purchase confirmation failed: {failedOrder.CartOrdered.Items().First().Product.definition.id}, {failedOrder.FailureReason.ToString()}, {failedOrder.Details}");
                    break;
                case ConfirmedOrder:
                    SendAnalytics(order);
                    Debug.Log($"ZK IAP--> Purchase completed:  {order.CartOrdered.Items().First().Product.definition.id}");
                    break;
            }
        }
        private void OnPurchFailed(FailedOrder order)
        {
            ReportResult(order.CartOrdered?.Items().FirstOrDefault()?.Product?.definition?.id, false);
            Debug.LogError("ZK IAP--> Purchase Failed" + order.Info);
        }

        private void OnPurchFetchFailed(PurchasesFetchFailureDescription description)
        {
            Debug.LogError("ZK IAP--> Purchase Fetch Failed" + description.Message);
        }

        // Called after FetchPurchases(), which RestoreTransactions() triggers on success.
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
                        BuyNoAds(definition.id);
                    }
                    else if (definition.type == ProductType.NonConsumable && ZKit.PurchaseHandler != null)
                    {
                        // Restore: owned non-consumables go through the game's handler (once per transaction).
                        Grant(definition.id, order.Info?.TransactionID);
                    }
                }
            }
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            // Waiting for approval (Ask to Buy, pending payment). Not granted now: if it is approved, the store
            // delivers it through OnPurchasePending, even in a later session.
            Debug.LogWarning("ZK IAP--> Purchase deferred, waiting for approval: " + order.Info?.TransactionID);
        }

        private void OnProdFetchFail(ProductFetchFailed failed)
        {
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

            List<ProductDefinition> initialProductsToFetch = new List<ProductDefinition>();

#if UNITY_IOS
        // initialProductsToFetch.Add(new(m_Settings.iOS.NoAdsProductID, ProductType.NonConsumable));
        foreach (var item in m_Settings.iOS.Products)
        {
            // Debug.Log("ZK IAP--> Initializing product: " + item.ID + "(" + item.ProductType.ToString() + ")");
            initialProductsToFetch.Add(new(item.ID, item.ProductType));
        }

#else
            // initialProductsToFetch.Add(new(m_Settings.Android.NoAdsProductID, ProductType.NonConsumable));
            foreach (var item in m_Settings.Android.Products)
            {
                // Debug.Log("ZK IAP--> Initializing product: " + item.ID + "(" + item.ProductType.ToString() + ")");
                initialProductsToFetch.Add(new(item.ID, item.ProductType));
            }
#endif
            Debug.Log("ZK IAP-->  Initializing product: " + initialProductsToFetch.Count);
            controller.FetchProducts(initialProductsToFetch);
            Debug.Log("ZK IAP-->  FetchProducts Called");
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

        }
        public void OnDisconnected(StoreConnectionFailureDescription description)
        {
            Debug.Log("ZK IAP--> IAPMANGER disconnected " + description.Message.ToString());
            isConnected = false;
        }


        public void RestorePurchase()
        {
            m_OnPurchaseCompleted = null;
            m_PendingProductId = null;
            Debug.Log("ZK IAP--> RestorePurchase");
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
            m_OnPurchaseCompleted = null;
            m_PendingProductId = null;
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
            if (controller.GetProducts().Count == 0)
            {
                Debug.LogError("ZK IAP--> No products available for purchase");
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

            m_OnPurchaseCompleted = onPurchaseCompleted;
            m_PendingProductId = productId;
            controller.PurchaseProduct(product);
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

        private void BuyNoAds(string id)
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                if (id == m_Settings.iOS.NoAdsProductID)
                {
                    PlayerPrefs.SetInt(ZkConstants.PremiumUserPref, 1);
                    PlayerPrefs.Save();
                    ZKit.DisableAds();
                }
                Debug.Log("ZK IAP--> BuyNoAds completed for product ID: " + id);
            }
            else if (Application.platform == RuntimePlatform.Android)
            {
                if (id == m_Settings.Android.NoAdsProductID)
                {
                    Debug.Log("ZK IAP--> ProcessPurchase matches! Settings as PremiumUser!");
                    PlayerPrefs.SetInt(ZkConstants.PremiumUserPref, 1);
                    PlayerPrefs.Save();
                    ZKit.DisableAds();
                }
                Debug.Log("ZK IAP--> BuyNoAds completed for product ID: " + id);
            }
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