using System;
using UnityEngine;
using UnityEngine.Events;
#if ZKIT
using GameAnalyticsSDK;
#endif

namespace ZKitSDK
{
    public delegate void ZkRewardedAdCallback(bool isSuccess);

    // Public API. Startup lives in ZKit.Initialization.cs.
    public partial class ZKit
    {
        public const string version = "1.2.1";
        public static bool m_IsDebug = false;
        public static bool m_IsInitialized = false;
        public static ZKitObject m_Instance;
        public static ZkLevelPlay m_ZkLevelPlay;
        public static ZkIAPManager m_IAPManager;
        // Banner requested before ZkLevelPlay existed; shown once LevelPlay finishes initializing.
        private static bool m_BannerRequested;
        private static ZKitSettingsScriptableObject m_Settings;
        public static ZKitSettingsScriptableObject Settings
        {
            get
            {
                if (m_Settings == null)
                {
                    m_Settings = Resources.Load<ZKitSettingsScriptableObject>(SettingsPath);
                }

                return m_Settings;
            }
        }

        public delegate void OnZKitReady();
        private static event OnZKitReady OnReady;

        #region -- Install date --

        public static int GetDaySinceInstall()
        {
            DateTime installDate = GetInstallDate().Date; // removes the time portion
            DateTime today = DateTime.Now.Date;
            TimeSpan timeSpan = today - installDate;
            return timeSpan.Days;
        }
        public static void SetInstallDate()
        {
            if (PlayerPrefs.GetString(ZkConstants.FirstTime, string.Empty) == string.Empty)
            {
                DateTime dateTime = DateTime.Now;
                PlayerPrefs.SetString(ZkConstants.FirstTime, dateTime.ToString());
            }
        }

        public static DateTime GetInstallDate()
        {
            string dateString = PlayerPrefs.GetString(ZkConstants.FirstTime, null);

            if (string.IsNullOrEmpty(dateString))
            {
                return DateTime.Now;
            }

            if (DateTime.TryParse(dateString, out DateTime parsedDate))
            {
                return parsedDate;
            }

            // Optional: handle invalid format fallback
            return DateTime.Now;
        }

        #endregion

        #region -- Level progression --

        public static void NotifyLevelZero()
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> NotifyLevelZero");
            }
            if (!m_IsInitialized)
            {
                return;
            }


#if ZKIT
            if (PlayerPrefs.GetInt("LevelZero", 0) == 0)
            {
                PlayerPrefs.SetInt("LevelZero", 1);
                GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, "level_000");
                GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, "level_000");
            }
#endif
        }

        public static void NotifyLevelStarted(int level)
        {
            if (m_IsDebug)
            {
                Debug.Log("ZKit-> NotifyLevelStarted: " + level);
            }

            if (!m_IsInitialized)
            {
                return;
            }

            NotifyLevelZero();

#if ZKIT
            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, "level_" + level.ToString("000"));
#endif
        }

        public static void NotifyLevelCompleted(int level, string reason = "default")
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> NotifyLevelCompleted: " + level);
            }

            if (!m_IsInitialized)
            {
                return;
            }

#if ZKIT
            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Complete, "level_" + level.ToString("000"),reason);
#endif
        }

        public static void NotifyLevelFailed(int level,string reason = "default")
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> NotifyLevelFailed: " + level);
            }

            if (!m_IsInitialized)
            {
                return;
            }

#if ZKIT
            GameAnalytics.NewProgressionEvent(GAProgressionStatus.Fail, "level_" + level.ToString("000"),reason);
#endif
        }

        #endregion

        #region -- In-app purchases --

        /// <summary>
        /// Gives the player what <paramref name="productId"/> buys and saves it. Return true once it is granted
        /// (ZKit then confirms the purchase with the store), false if it can't be (the purchase stays unconfirmed;
        /// the next BuyProduct of that product, or a later launch, calls the handler again without charging).
        /// </summary>
        public delegate bool PurchaseGrantHandler(string productId, string transactionId);

        /// The game's grant handler (see <see cref="SetPurchaseHandler"/>). Null = legacy: the BuyProduct callback grants.
        public static PurchaseGrantHandler PurchaseHandler { get; private set; }

        /// <summary>
        /// Registers the game's grant handler. Set it before <see cref="Initialize"/>: the store can deliver a purchase
        /// left unconfirmed in an earlier session as soon as it connects. ZKit calls it once per transaction (re-delivered
        /// orders are recognized by transaction ID) for every pending purchase, including ones no BuyProduct call
        /// is waiting for (an unconfirmed order from an earlier session, an Ask to Buy approved later).
        /// The BuyProduct callback then only reports the result, for UI.
        /// </summary>
        public static void SetPurchaseHandler(PurchaseGrantHandler handler) => PurchaseHandler = handler;

        public static void BuyNoAds(ZkIAPManager.OnPurchaseCompleted onPurchaseCompleted)
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> Buy No Ads");
            }

            if (!m_IsInitialized)
            {
                // Only grant for free in the editor; on device an uninitialized SDK means the purchase failed.
                onPurchaseCompleted?.Invoke(Application.isEditor);
                return;
            }

            BuyProduct(PlatformSettings?.NoAdsProductID, onPurchaseCompleted);
        }

        public static void BuyProduct(string productId, ZkIAPManager.OnPurchaseCompleted onPurchaseCompleted)
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> Buy Product: " + productId);
            }
            if (!UseIAP)
            {
                Debug.LogWarning("ZK IAP--> IAP is off in ZKitSettings, purchase failed: " + productId);
                onPurchaseCompleted?.Invoke(false);
                return;
            }
#if UNITY_EDITOR
            // No store in the Editor: every purchase succeeds, granted through the handler like a real one.
            bool granted = PurchaseHandler == null || PurchaseHandler(productId, "editor_" + Guid.NewGuid().ToString("N"));
            onPurchaseCompleted?.Invoke(granted);
#else

            if (m_IAPManager == null || !m_IAPManager.IsInitialized())
            {
                Debug.LogWarning("ZK IAP--> IAP not ready, purchase failed: " + productId);
                onPurchaseCompleted?.Invoke(false);
                return;
            }
            try
            {
                m_IAPManager.OnPurchaseClicked(productId, onPurchaseCompleted);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("ZK IAP--> Purchase exception: " + ex.Message);
                onPurchaseCompleted(false);
            }
#endif
        }

        public static void RestorePurchase()
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> Restore Purchase");
            }

            if (!m_IsInitialized)
            {
                // onPurchaseCompleted(true);
                return;
            }

            if (m_IAPManager == null)
            {
                Debug.LogWarning("ZK IAP--> IAP not ready, cannot restore");
                return;
            }

            m_IAPManager.RestorePurchase();
        }

        public static bool IsNoAds()
        {
            return PlayerPrefs.GetInt(ZkConstants.PremiumUserPref, 0) == 1;
        }

        #endregion

        #region -- Ads --

        public static void DisableAds()
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> DisableAds");
            }

            m_BannerRequested = false;

            if (!m_IsInitialized)
            {
                return;
            }

            m_ZkLevelPlay?.HideBanner();
        }

        public static void ShowBanner()
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> ShowBanner()");
            }

            if (!m_IsInitialized)
            {
                return;
            }

            if (m_ZkLevelPlay == null)
            {
                m_BannerRequested = true;
                return;
            }

            m_ZkLevelPlay.ShowBanner();
        }

        public static void HideBanner()
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> HideBanner");
            }

            m_BannerRequested = false;

            if (!m_IsInitialized || m_ZkLevelPlay == null)
            {
                return;
            }

            m_ZkLevelPlay.HideBanner();
        }

        public static void ShowInterstitial(string placement, UnityAction onSuccess = null)
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> ShowInterstitial()");
            }

            // Ad handler only exists after LevelPlay finishes initializing; never leave the caller waiting.
            if (!m_IsInitialized || m_ZkLevelPlay == null)
            {
                onSuccess?.Invoke();
                return;
            }

            m_ZkLevelPlay.ShowInterstitial(placement, onSuccess);
        }

        public static bool IsRewardedAdReady()
        {
            if (m_ZkLevelPlay == null)
                return false;
            return m_ZkLevelPlay.IsRewardedAdReady();
        }

        public static void ShowRewardedVideo(string placement, ZkRewardedAdCallback callback)
        {

            if (m_IsDebug)
            {
                Debug.Log("ZK--> ShowRewardedVideo()");
            }

            if (!m_IsInitialized)
            {
                // Free reward only in the editor; on device no ad was shown.
                callback?.Invoke(Application.isEditor);
                return;
            }

            if (m_ZkLevelPlay == null)
            {
                callback?.Invoke(false);
                return;
            }

            m_ZkLevelPlay.ShowRewardedVideo(placement, callback);
        }

        public static float GetBannerAdHeight()
        {
            if (!UseAds)
            {
                return 0f;
            }

            if (!m_IsInitialized || m_ZkLevelPlay == null)
            {
                return 150f;
            }

            return m_ZkLevelPlay.GetBannerHeight();
        }

        #endregion

        #region -- Misc --

        public static bool IsInitialized()
        {
            return m_IsInitialized;
        }

        /// <summary>Opens the LevelPlay Test Suite. Works only when ZKit was initialized with isDebug: true, on device.</summary>
        public static void ShowAdsTestSuite()
        {
#if ZKIT
            if (m_IsDebug && UseAds)
            {
                Unity.Services.LevelPlay.LevelPlay.LaunchTestSuite();
            }
#endif
        }
        #endregion

        #region -- A/B testing --

        /// <summary>
        /// The game's A/B test manager: the IABTestManager component found in the preload scene,
        /// already initialized when onReady fires. Null if the preload scene has none (the game isn't running A/B tests).
        /// It is moved under the persistent "ZKit" object, so it stays valid after the main scene loads.
        /// </summary>
        public static IABTestManager AbTest { get; internal set; }

        /// <summary>ZKit.AbTest as the game's own manager type, e.g. ZKit.GetAbTest&lt;MyAbTests&gt;(). Null if absent.</summary>
        public static T GetAbTest<T>() where T : class, IABTestManager
        {
            return AbTest as T;
        }

        // -- Local override for QA --

        private static string AbTestOverrideKey => $"ZKABTEST{Settings.AbTestKey}";

        /// <summary>
        /// Variant for Settings.AbTestKey: the QA override if one is set (in any build),
        /// otherwise the GameAnalytics remote config value ("control" without ZKIT).
        /// </summary>
        public static string GetGAABTestingValue()
        {
            if (HasGAABTestingOverride())
            {
                return PlayerPrefs.GetString(AbTestOverrideKey, string.Empty);
            }
#if ZKIT
            return GameAnalytics.GetRemoteConfigsValueAsString(Settings.AbTestKey, "control");
#else
            return "control";
#endif
        }

        public static bool HasGAABTestingOverride()
        {
            return PlayerPrefs.HasKey(AbTestOverrideKey);
        }

        /// <summary>Saves a QA override for Settings.AbTestKey. Takes effect on the next app start.</summary>
        public static void SetGAABTestingValue(string variant)
        {
            PlayerPrefs.SetString(AbTestOverrideKey, variant);
            PlayerPrefs.Save();
            Debug.Log($"ZK--> A/B QA override set: {Settings.AbTestKey} = {variant} (restart to apply)");
        }

        /// <summary>Removes the QA override. Takes effect on the next app start.</summary>
        public static void DeleteGAABTestingValue()
        {
            PlayerPrefs.DeleteKey(AbTestOverrideKey);
            PlayerPrefs.Save();
            Debug.Log($"ZK--> A/B QA override cleared for {Settings.AbTestKey} (restart to apply)");
        }

        #endregion
    }
}
