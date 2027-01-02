## [1.2.1] - 2027-01-02
### Added
- `BannerRespectSafeArea` in ZKitSettings (Android only, on by default, so existing games don't change). Turn it off in
  fullscreen games where the banner floats above the bottom edge, over the space of the hidden navigation bar.

## [1.2.0] - 2026-12-24
IAP fixes from CandyKit 2.2.0. `SetPurchaseHandler` and the rest of the public API are unchanged.
### Fixed
- `BuyNoAds` failed unless No Ads was also added to Products. It is now registered from `NoAdsProductID`. Duplicate and
  empty entries in Products are skipped.
- No Ads and other owned non-consumables came back after a reinstall only with the Restore button. Purchases are now
  fetched on every start.
- A paid purchase that wasn't given yet (the app was closed, no handler set, the handler returned false) waited for a
  later launch. Now the next `BuyProduct` of that product also gives it, without charging again.
- `BuyProduct` got no answer when the payment was waiting for approval. It now returns `false`; if it is paid later, the
  handler gets it.
- Started offline, the store never connected until the next launch. It reconnects when the player gets online, returns to
  the game or uses the shop.
- IAP didn't start when Unity Gaming Services failed.
- An exception in the `BuyProduct` callback stopped the purchase from being confirmed.
- Purchases delivered at start could be reported before GameAnalytics had started, and were lost there.
- IDs of confirmed consumables are no longer kept, so they can't push a non-consumable out of the granted list (last 100).

## [1.1.0] - 2026-12-24
### Added
- Each service can be switched off in ZKitSettings: `UseGameAnalytics`, `UseFacebook`, `UseAds`, `UseIAP`. All are on by
  default, so existing games don't change. A service that is off is never started and `onReady` doesn't wait for it.
  Same values in code: `ZKit.UseAds` etc. Made for games that also have TinySauce / VoodooSauce, which start
  GameAnalytics and Facebook themselves.
  - iOS: the ATT prompt is skipped only when GameAnalytics, Facebook and ads are all off.
  - Ads off: `ShowInterstitial` continues right away, `ShowRewardedVideo` returns false, `GetBannerAdHeight` is 0.
  - IAP off: `BuyProduct` returns false, in the Editor too.
- Setup Credentials leaves the settings of a switched-off GameAnalytics or Facebook alone.
- Install Packages doesn't add GameAnalytics when the project already has a `GameAnalyticsSDK` assembly.
- Facebook SDK is back, as in CandyKit: Install Packages downloads the Facebook SDK `.unitypackage`
  (blackcandy-packages release facebook-unity-sdk-v18.1.0) and imports it into `Assets/FacebookSDK`, after
  External Dependency Manager. `ZKIT` is added only once it is there too.
- `ZkFacebook`: `FB.Init` + `FB.ActivateApp` after the iOS ATT answer, and again on every resume.
  A Facebook dialog pauses the game and then restores the game's own `Time.timeScale` (CandyKit always set it to 1).
- Settings `FacebookAppID`, `FacebookAppClientToken`; Setup Credentials copies them to FacebookSettings and regenerates
  the Android manifest.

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
- Facebook SDK (brought back later, see Unreleased).
- Google Play In-App Review (`RequestReview`).
- FPS design events (`SubmitFpsCritical/Average` settings).
- `AdServices.framework` iOS post-build step (was for Tenjin attribution).
