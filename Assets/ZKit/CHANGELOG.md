## [Unreleased]
### Added
- Facebook SDK is back, as a UPM package: `io.blackcandy.facebook-sdk` 18.0.0 in this repository's `Packages/` folder
  (Meta's SDK without the Windows plugins; FacebookSettings.asset is created in the game at
  `Assets/FacebookSDK/SDK/Resources`). Install Packages adds it after External Dependency Manager.
- `ZkFacebook`: `FB.Init` + `FB.ActivateApp` after the iOS ATT answer, and again on every resume.
  A Facebook dialog pauses the game and then restores the game's own `Time.timeScale` (CandyKit always set it to 1).
- Settings `FacebookAppID`, `FacebookAppClientToken`; Setup Credentials copies them to FacebookSettings and regenerates
  the Android manifest.
- Facebook code is gated by `ZKIT_FACEBOOK`, which the asmdefs define when the package is installed, so a project
  that updates ZKit before installing the package still compiles.

### Fixed
- IAP: a pending purchase that arrived with no `BuyProduct` callback waiting (an order left unconfirmed in an earlier
  session, an Ask to Buy approved later) was confirmed without a reward. Games now register
  `ZKit.SetPurchaseHandler(PurchaseGrantHandler)` before `Initialize`: it is called once per transaction for every
  pending purchase, and the order is confirmed only when it returns true (else it stays pending and is delivered again).
  Granted transaction IDs are kept in PlayerPrefs (`ZK_IAP_GrantedTransactions`, last 100) so re-delivered orders aren't
  granted twice. The `BuyProduct` callback only fires for its own product. Without a handler, the old callback flow is
  kept, but an order with no matching callback is left unconfirmed instead of being confirmed with no reward.
- IAP: in the Editor `BuyProduct` goes through the purchase handler too. Restored non-consumables are passed to it.
- IAP: deferred purchases are logged as a warning, not an error.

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
- Facebook SDK (brought back later as a UPM package, see Unreleased).
- Google Play In-App Review (`RequestReview`).
- FPS design events (`SubmitFpsCritical/Average` settings).
- `AdServices.framework` iOS post-build step (was for Tenjin attribution).
