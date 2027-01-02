using System.Collections;
using UnityEngine;
using UnityEngine.Events;
#if ZKIT
using GameAnalyticsSDK;
using Unity.Services.LevelPlay;
#endif

namespace ZKitSDK
{
    /// <summary>
    /// Ad mediation layer (LevelPlay). To switch mediation, replace this class with one that has the same
    /// public methods (Initialize, ShowBanner, HideBanner, GetBannerHeight, ShowInterstitial, IsRewardedAdReady,
    /// ShowRewardedVideo); ZKit.cs calls only those.
    /// LevelPlay banner, interstitial and rewarded ads. Created by ZKit once LevelPlay.Init succeeded.
    /// Sends GameAnalytics ad events, and flushes queued impression-level revenue (ILRD) to GameAnalytics
    /// every frame (see ZkGameAnalyticsILRD). All LevelPlay ad callbacks arrive on the main thread.
    /// </summary>
    public class ZkLevelPlay : MonoBehaviour
    {
        // Fallback banner height (dp) before the banner exists. LevelPlayAdSize.BANNER is 320x50.
        private const float BannerHeightDp = 50f;

        private string bannerAdUnitId;
        private string interstitialAdUnitId;
        private string rewardedVideoAdUnitId;
        private bool m_UsePlacements;
        private bool m_BannerRespectSafeArea = true;
        private double m_BannerBidFloor;
        private double m_InterstitialBidFloor;
        private double m_RewardedBidFloor;

        private string currentRewardedAdPlacement = "Rewarded";
        private string currentInterstitialAdPlacement = "Interstitial";

        private int interstitialRetryAttempt;
        private int rewardedVideoRetryAttempt;

        private ZkRewardedAdCallback m_RewardedAdCallback;
        // LevelPlay does not promise the order of OnAdRewarded and OnAdClosed,
        // so the reward is recorded here and the callback fires once, from whichever event comes last.
        private bool m_RewardEarned;
        private bool m_RewardedAdClosed;
        private Coroutine m_RewardFallback;

        private UnityAction onInterstitialClosed;

        private bool m_BannerWanted;
        private bool m_BannerLoaded;

#if ZKIT
        private LevelPlayBannerAd bannerAd;
        private LevelPlayInterstitialAd interstitialAd;
        private LevelPlayRewardedAd rewardedAd;
#endif

        public void Initialize(ZKitSettingsScriptableObject settings)
        {
#if ZKIT
            ZkSettingsType platform = ZKit.PlatformSettings;
            if (platform == null)
            {
                Debug.LogError("ZK--> No ZKitSettings, ads are disabled");
                return;
            }

            bannerAdUnitId = platform.BannerAdUnitId;
            interstitialAdUnitId = platform.InterstitialAdUnitId;
            rewardedVideoAdUnitId = platform.RewardedVideoAdUnitId;
            m_BannerBidFloor = platform.BannerBidFloor;
            m_InterstitialBidFloor = platform.InterstitialBidFloor;
            m_RewardedBidFloor = platform.RewardedBidFloor;
            m_UsePlacements = settings != null && settings.UseLevelPlayPlacements;
            m_BannerRespectSafeArea = settings == null || settings.BannerRespectSafeArea;

            CreateInterstitialAd();
            CreateRewardedAd();
            if (!ZKit.IsNoAds())
            {
                CreateBannerAd();
            }

            Debug.Log("ZK--> init ZkLevelPlay");
#endif
        }

#if ZKIT
        private void Update()
        {
            // ILRD arrives on a background thread and is queued; send it to GameAnalytics from the main thread.
            ZkGameAnalyticsILRD.Flush();
        }
#endif

        private void OnDestroy()
        {
#if ZKIT
            if (interstitialAd != null)
            {
                interstitialAd.OnAdLoaded -= OnInterstitialLoadedEvent;
                interstitialAd.OnAdLoadFailed -= OnInterstitialLoadFailedEvent;
                interstitialAd.OnAdDisplayed -= OnInterstitialDisplayedEvent;
                interstitialAd.OnAdDisplayFailed -= OnInterstitialDisplayFailedEvent;
                interstitialAd.OnAdClicked -= OnInterstitialClickedEvent;
                interstitialAd.OnAdClosed -= OnInterstitialClosedEvent;
                interstitialAd.DestroyAd();
                interstitialAd = null;
            }

            if (rewardedAd != null)
            {
                rewardedAd.OnAdLoaded -= OnRewardedAdLoadedEvent;
                rewardedAd.OnAdLoadFailed -= OnRewardedAdLoadFailedEvent;
                rewardedAd.OnAdDisplayed -= OnRewardedAdDisplayedEvent;
                rewardedAd.OnAdDisplayFailed -= OnRewardedAdDisplayFailedEvent;
                rewardedAd.OnAdClicked -= OnRewardedAdClickedEvent;
                rewardedAd.OnAdRewarded -= OnRewardedAdRewardedEvent;
                rewardedAd.OnAdClosed -= OnRewardedAdClosedEvent;
                rewardedAd.DestroyAd();
                rewardedAd = null;
            }

            DestroyBannerAd();
#endif
        }

        #region -- Banner --

        /// <summary>Banner height in dp (density-independent pixels, not screen pixels).</summary>
        public float GetBannerHeight()
        {
#if ZKIT
            LevelPlayAdSize size = bannerAd?.GetAdSize();
            if (size != null && size.Height > 0)
            {
                return size.Height;
            }
#endif
            return BannerHeightDp;
        }

        public void ShowBanner()
        {
#if ZKIT
            if (ZKit.IsNoAds())
            {
                Debug.Log("ZK--> Not showing banner ad because NoAds purchased!");
                return;
            }

            m_BannerWanted = true;
            CreateBannerAd();
            if (m_BannerLoaded)
            {
                bannerAd.ShowAd();
            }
            // Otherwise it is shown from OnBannerAdLoadedEvent.
#endif
        }

        public void HideBanner()
        {
            m_BannerWanted = false;
#if ZKIT
            bannerAd?.HideAd();
#endif
        }

#if ZKIT
        private void CreateBannerAd()
        {
            if (bannerAd != null || string.IsNullOrEmpty(bannerAdUnitId))
            {
                return;
            }

            var config = new LevelPlayBannerAd.Config.Builder();
            config.SetSize(LevelPlayAdSize.BANNER);
            config.SetPosition(LevelPlayBannerPosition.BottomCenter);
            // Load hidden; ShowBanner decides when it is visible. LevelPlay refreshes it after that.
            config.SetDisplayOnLoad(false);
            // Android only: keep the banner clear of the navigation bar and display cutouts.
            config.SetRespectSafeArea(m_BannerRespectSafeArea);
            if (m_UsePlacements)
            {
                // Needs a "Banner" placement in the LevelPlay dashboard, like every other placement.
                config.SetPlacementName("Banner");
            }
            if (m_BannerBidFloor > 0)
            {
                config.SetBidFloor(m_BannerBidFloor);
            }

            bannerAd = new LevelPlayBannerAd(bannerAdUnitId, config.Build());
            bannerAd.OnAdLoaded += OnBannerAdLoadedEvent;
            bannerAd.OnAdLoadFailed += OnBannerAdLoadFailedEvent;
            bannerAd.OnAdDisplayFailed += OnBannerAdDisplayFailedEvent;
            bannerAd.OnAdClicked += OnBannerAdClickedEvent;
            // Load once for the banner's lifetime; LevelPlay handles refresh and retries.
            bannerAd.LoadAd();
        }

        private void DestroyBannerAd()
        {
            if (bannerAd == null)
            {
                return;
            }

            bannerAd.OnAdLoaded -= OnBannerAdLoadedEvent;
            bannerAd.OnAdLoadFailed -= OnBannerAdLoadFailedEvent;
            bannerAd.OnAdDisplayFailed -= OnBannerAdDisplayFailedEvent;
            bannerAd.OnAdClicked -= OnBannerAdClickedEvent;
            bannerAd.DestroyAd();
            bannerAd = null;
            m_BannerLoaded = false;
        }

        private void OnBannerAdLoadedEvent(LevelPlayAdInfo adInfo)
        {
            m_BannerLoaded = true;
            if (m_BannerWanted && !ZKit.IsNoAds())
            {
                bannerAd.ShowAd();
            }
            else
            {
                bannerAd.HideAd();
            }
        }

        private void OnBannerAdLoadFailedEvent(LevelPlayAdError error)
        {
            Debug.Log("ZK--> Banner load failed: " + error?.ErrorMessage + " Code: " + error?.ErrorCode);
        }

        private void OnBannerAdDisplayFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogWarning("ZK--> Banner display failed: " + error?.ErrorMessage + " Code: " + error?.ErrorCode);
        }

        private void OnBannerAdClickedEvent(LevelPlayAdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.Banner, adInfo?.AdNetwork ?? "UnknownNetwork", "Banner");
        }
#endif

        #endregion

        #region -- Interstitial --

        public void ShowInterstitial(string placement, UnityAction onClosed)
        {
#if ZKIT
            if (ZKit.IsNoAds())
            {
                Debug.Log("ZK--> Not showing ad because NoAds purchased!");
                onClosed?.Invoke();
                return;
            }

            if (interstitialAd == null || !interstitialAd.IsAdReady())
            {
                LoadInterstitialAd();
                onClosed?.Invoke();
                return;
            }

            if (m_UsePlacements && !string.IsNullOrEmpty(placement) && LevelPlayInterstitialAd.IsPlacementCapped(placement))
            {
                Debug.Log("ZK--> Interstitial placement capped: " + placement);
                onClosed?.Invoke();
                return;
            }

            onInterstitialClosed = onClosed;
            currentInterstitialAdPlacement = string.IsNullOrEmpty(placement) ? "Interstitial" : placement;
            if (m_UsePlacements && !string.IsNullOrEmpty(placement))
            {
                interstitialAd.ShowAd(placementName: placement);
            }
            else
            {
                interstitialAd.ShowAd();
            }
#else
            onClosed?.Invoke();
#endif
        }

        private void LoadInterstitialAd()
        {
#if ZKIT
            interstitialAd?.LoadAd();
#endif
        }

#if ZKIT
        private void CreateInterstitialAd()
        {
            if (string.IsNullOrEmpty(interstitialAdUnitId))
            {
                Debug.LogWarning("ZK--> Interstitial Ad Unit ID is empty");
                return;
            }

            LevelPlayInterstitialAd.Config config = null;
            if (m_InterstitialBidFloor > 0)
            {
                config = new LevelPlayInterstitialAd.Config.Builder().SetBidFloor(m_InterstitialBidFloor).Build();
            }
            interstitialAd = new LevelPlayInterstitialAd(interstitialAdUnitId, config);
            interstitialAd.OnAdLoaded += OnInterstitialLoadedEvent;
            interstitialAd.OnAdLoadFailed += OnInterstitialLoadFailedEvent;
            interstitialAd.OnAdDisplayed += OnInterstitialDisplayedEvent;
            interstitialAd.OnAdDisplayFailed += OnInterstitialDisplayFailedEvent;
            interstitialAd.OnAdClicked += OnInterstitialClickedEvent;
            interstitialAd.OnAdClosed += OnInterstitialClosedEvent;
            interstitialAd.LoadAd();
        }

        private void OnInterstitialLoadedEvent(LevelPlayAdInfo adInfo)
        {
            interstitialRetryAttempt = 0;
        }

        private void OnInterstitialLoadFailedEvent(LevelPlayAdError error)
        {
            // Retry with exponentially higher delays, up to 64 seconds.
            interstitialRetryAttempt++;
            float retryDelay = Mathf.Pow(2, Mathf.Min(6, interstitialRetryAttempt));
            Debug.Log("ZK--> Interstitial load failed (" + error?.ErrorCode + ": " + error?.ErrorMessage + "), retry in " + retryDelay + "s");
            Invoke(nameof(LoadInterstitialAd), retryDelay);
        }

        private void OnInterstitialDisplayedEvent(LevelPlayAdInfo adInfo)
        {
            IncreaseAdWatchCount(ZkConstants.InterWatchCount);
            GameAnalytics.StartTimer(currentInterstitialAdPlacement);
        }

        private void OnInterstitialDisplayFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            GameAnalytics.StopTimer(currentInterstitialAdPlacement);
            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, adInfo?.AdNetwork ?? "UnknownNetwork", currentInterstitialAdPlacement);
            FinishInterstitial();
        }

        private void OnInterstitialClickedEvent(LevelPlayAdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.Interstitial, adInfo?.AdNetwork ?? "UnknownNetwork", currentInterstitialAdPlacement);
        }

        private void OnInterstitialClosedEvent(LevelPlayAdInfo adInfo)
        {
            long duration = GameAnalytics.StopTimer(currentInterstitialAdPlacement);
            GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.Interstitial, adInfo?.AdNetwork ?? "UnknownNetwork", currentInterstitialAdPlacement, duration);
            FinishInterstitial();
        }

        // Calls the game back once and preloads the next ad.
        private void FinishInterstitial()
        {
            UnityAction callback = onInterstitialClosed;
            onInterstitialClosed = null;
            LoadInterstitialAd();
            callback?.Invoke();
        }
#endif

        #endregion

        #region -- Rewarded --

        public bool IsRewardedAdReady()
        {
#if ZKIT
            return rewardedAd != null && rewardedAd.IsAdReady();
#else
            return false;
#endif
        }

        public void ShowRewardedVideo(string placement, ZkRewardedAdCallback callback)
        {
#if ZKIT
            if (!IsRewardedAdReady())
            {
                LoadRewardedAd();
                callback?.Invoke(false);
                return;
            }

            if (m_UsePlacements && !string.IsNullOrEmpty(placement) && LevelPlayRewardedAd.IsPlacementCapped(placement))
            {
                Debug.Log("ZK--> Rewarded placement capped: " + placement);
                callback?.Invoke(false);
                return;
            }

            m_RewardedAdCallback = callback;
            m_RewardEarned = false;
            m_RewardedAdClosed = false;
            currentRewardedAdPlacement = string.IsNullOrEmpty(placement) ? "Rewarded" : placement;
            if (m_UsePlacements && !string.IsNullOrEmpty(placement))
            {
                rewardedAd.ShowAd(placementName: placement);
            }
            else
            {
                rewardedAd.ShowAd();
            }
#else
            callback?.Invoke(false);
#endif
        }

        private void LoadRewardedAd()
        {
#if ZKIT
            rewardedAd?.LoadAd();
#endif
        }

#if ZKIT
        private void CreateRewardedAd()
        {
            if (string.IsNullOrEmpty(rewardedVideoAdUnitId))
            {
                Debug.LogWarning("ZK--> Rewarded Ad Unit ID is empty");
                return;
            }

            LevelPlayRewardedAd.Config config = null;
            if (m_RewardedBidFloor > 0)
            {
                config = new LevelPlayRewardedAd.Config.Builder().SetBidFloor(m_RewardedBidFloor).Build();
            }
            rewardedAd = new LevelPlayRewardedAd(rewardedVideoAdUnitId, config);
            rewardedAd.OnAdLoaded += OnRewardedAdLoadedEvent;
            rewardedAd.OnAdLoadFailed += OnRewardedAdLoadFailedEvent;
            rewardedAd.OnAdDisplayed += OnRewardedAdDisplayedEvent;
            rewardedAd.OnAdDisplayFailed += OnRewardedAdDisplayFailedEvent;
            rewardedAd.OnAdClicked += OnRewardedAdClickedEvent;
            rewardedAd.OnAdRewarded += OnRewardedAdRewardedEvent;
            rewardedAd.OnAdClosed += OnRewardedAdClosedEvent;
            // Eager preload so a rewarded ad is usually ready when the game offers one.
            rewardedAd.LoadAd();
        }

        private void OnRewardedAdLoadedEvent(LevelPlayAdInfo adInfo)
        {
            rewardedVideoRetryAttempt = 0;
        }

        private void OnRewardedAdLoadFailedEvent(LevelPlayAdError error)
        {
            rewardedVideoRetryAttempt++;
            float retryDelay = Mathf.Pow(2, Mathf.Min(6, rewardedVideoRetryAttempt));
            Debug.Log("ZK--> Rewarded load failed (" + error?.ErrorCode + ": " + error?.ErrorMessage + "), retry in " + retryDelay + "s");
            Invoke(nameof(LoadRewardedAd), retryDelay);
        }

        private void OnRewardedAdDisplayedEvent(LevelPlayAdInfo adInfo)
        {
            IncreaseAdWatchCount(ZkConstants.RVWatchCount);
            GameAnalytics.StartTimer(currentRewardedAdPlacement);
        }

        private void OnRewardedAdDisplayFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            GameAnalytics.StopTimer(currentRewardedAdPlacement);
            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, adInfo?.AdNetwork ?? "UnknownNetwork", currentRewardedAdPlacement);
            LoadRewardedAd();
            CompleteRewardedAd(false);
        }

        private void OnRewardedAdClickedEvent(LevelPlayAdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.RewardedVideo, adInfo?.AdNetwork ?? "UnknownNetwork", currentRewardedAdPlacement);
        }

        private void OnRewardedAdRewardedEvent(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            m_RewardEarned = true;
            GameAnalytics.NewAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, adInfo?.AdNetwork ?? "UnknownNetwork", currentRewardedAdPlacement);
            if (m_RewardedAdClosed)
            {
                // Reward arrived after close: grant now instead of waiting for the fallback.
                CompleteRewardedAd(true);
            }
        }

        private void OnRewardedAdClosedEvent(LevelPlayAdInfo adInfo)
        {
            m_RewardedAdClosed = true;
            long duration = GameAnalytics.StopTimer(currentRewardedAdPlacement);
            GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.RewardedVideo, adInfo?.AdNetwork ?? "UnknownNetwork", currentRewardedAdPlacement, duration);
            LoadRewardedAd();

            if (m_RewardEarned)
            {
                CompleteRewardedAd(true);
            }
            else
            {
                // Some networks deliver the reward right after close; give it a moment before reporting failure.
                // Realtime wait: games often set timeScale = 0 while an ad is open.
                if (m_RewardFallback != null) StopCoroutine(m_RewardFallback);
                m_RewardFallback = StartCoroutine(CompleteRewardedAdAfterDelay(0.5f));
            }
        }

        private IEnumerator CompleteRewardedAdAfterDelay(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            m_RewardFallback = null;
            CompleteRewardedAd(m_RewardEarned);
        }

        // Fires the game's callback at most once per shown ad.
        private void CompleteRewardedAd(bool success)
        {
            if (m_RewardFallback != null)
            {
                StopCoroutine(m_RewardFallback);
                m_RewardFallback = null;
            }
            ZkRewardedAdCallback callback = m_RewardedAdCallback;
            m_RewardedAdCallback = null;
            m_RewardEarned = false;
            m_RewardedAdClosed = false;
            callback?.Invoke(success);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                GameAnalytics.PauseTimer(currentRewardedAdPlacement);
                GameAnalytics.PauseTimer(currentInterstitialAdPlacement);
            }
            else
            {
                GameAnalytics.ResumeTimer(currentRewardedAdPlacement);
                GameAnalytics.ResumeTimer(currentInterstitialAdPlacement);
            }
        }
#endif

        #endregion

        public void IncreaseAdWatchCount(string key)
        {
            PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + 1);
        }
    }
}
