## [1.0.0] - 2026-12-12
First ZKit release, forked from CandyKit 2.1.1.

### Kept from CandyKit
- `ZKit.Initialize(onReady, isDebug)` start-up: every service under one persistent `ZKit` GameObject; `onReady` waits (no time limit) for Unity Gaming Services and GameAnalytics remote configs on device, 2 s in the Editor.
- Unity IAP 5: `BuyNoAds`, `BuyProduct`, `RestorePurchase`, `IsNoAds`, GameAnalytics business and design events.
- GameAnalytics progression events (`NotifyLevelStarted/Completed/Failed`), ad events.
- A/B tests: `IABTestManager`, `ABTest` (`InitWithGA`, `InitWithZK`), `ZKit.AbTest` / `GetAbTest<T>()`, hidden QA menu.
- Same public ad API: `ShowBanner`, `HideBanner`, `GetBannerAdHeight`, `ShowInterstitial`, `IsRewardedAdReady`, `ShowRewardedVideo`.

### Changed
- Ads: AppLovin MAX replaced by Unity LevelPlay (Ads Mediation `com.unity.services.levelplay`, 9.x Ad Unit API).
- Ad revenue (ILRD): LevelPlay impressions go to GameAnalytics as the `ironsource` network.
- iOS: ATT prompt (through GameAnalytics) is answered before `LevelPlay.Init`; `NSUserTrackingUsageDescription` is written to Info.plist on build (`AttUsageDescription` setting).
- If LevelPlay fails to initialize, the game still starts (without ads) instead of waiting forever.
- `isDebug: true` turns on LevelPlay adapter logs and opens the LevelPlay Test Suite (replaces the MAX Mediation Debugger). `ZKit.ShowAdsTestSuite()` opens it again.
- New setting `UseLevelPlayPlacements` (off by default): pass placement names to LevelPlay `ShowAd` and respect dashboard placement capping. The banner uses a `Banner` placement.
- New optional per-platform bid floors: `BannerBidFloor`, `InterstitialBidFloor`, `RewardedBidFloor` (USD, 0 = none).
- Banner respects the device safe area (notch, home indicator); `GetBannerAdHeight` returns the banner's real size in dp.
- Names: namespace `ZKitSDK`, class `ZKit`, define `ZKIT`, menu `BlackCandy/ZKit`, log prefix `ZK-->`, PlayerPrefs prefix `Zk`, settings at `Resources/ZKit/ZKitSettings`. All asset GUIDs are new, so ZKit and CandyKit don't clash.

### Removed
- Tenjin (SDK, SKAdNetwork conversion values, "no Tenjin" country lists, purchase and ad revenue forwarding).
- AppLovin MAX.
- Firebase Analytics and Crashlytics.
- Facebook SDK.
- Google Play In-App Review (`RequestReview`).
- FPS design events (`SubmitFpsCritical/Average` settings).
- `AdServices.framework` iOS post-build step (was for Tenjin attribution).
