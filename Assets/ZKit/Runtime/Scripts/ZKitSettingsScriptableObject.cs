using System.Collections.Generic;
using UnityEngine;

namespace ZKitSDK
{
    [CreateAssetMenu(fileName = "ZKitSettings", menuName = "ZKit/ZKitSettings", order = 1)]
    public class ZKitSettingsScriptableObject : ScriptableObject
    {
        void OnValidate()
        {
            if (AbTestKey != null && AbTestKey.Length > 15)
            {
                Debug.LogError("AbTestKey must be max 15 characters!");
                AbTestKey = AbTestKey.Substring(0, 15);
            }
        }

        [Header("Services ZKit starts")]
        [Tooltip("Off: ZKit doesn't start GameAnalytics and onReady doesn't wait for its remote configs. Turn off when " +
                 "another SDK (TinySauce, VoodooSauce) starts it. ZKit events are still sent to it.")]
        public bool UseGameAnalytics = true;
        [Tooltip("Off: ZKit doesn't start the Facebook SDK.")]
        public bool UseFacebook = true;
        [Tooltip("Off: LevelPlay is never started and no ad is shown. Ad calls stay safe to use in the game's code.")]
        public bool UseAds = true;
        [Tooltip("Off: Unity Gaming Services and the store are never started, and every purchase fails.")]
        public bool UseIAP = true;

        [Header("LevelPlay")]
        [Tooltip("Pass the game's placement names to LevelPlay ShowAd (enables dashboard placement capping). " +
                 "Turn on only when every placement name the game uses is created in the LevelPlay dashboard. " +
                 "Placement names always go to GameAnalytics ad events either way.")]
        public bool UseLevelPlayPlacements = false;
        [Tooltip("Android only. On: the banner stays above the system navigation bar and display cutouts. " +
                 "Off: it sits on the bottom edge of the screen. Turn off in fullscreen games: LevelPlay can keep the " +
                 "space of the navigation bar (48 dp) free even while the bar is hidden.")]
        public bool BannerRespectSafeArea = true;
        [Space]
        public ZkSettingsType Android;
        public ZkSettingsType iOS;

        [Header("Facebook")]
        [Tooltip("Meta App Dashboard → App settings → Basic → App ID. Copied to FacebookSettings by Setup Credentials.")]
        public string FacebookAppID;
        [Tooltip("Meta App Dashboard → App settings → Advanced → Client token.")]
        public string FacebookAppClientToken;

        [Header("iOS App Tracking Transparency")]
        [Tooltip("Shown in the iOS ATT prompt (NSUserTrackingUsageDescription). Written to Info.plist on build.")]
        public string AttUsageDescription = "Your data will be used to provide you a better and personalized ad experience.";

        [Header("AB Testing")]
        public string AbTestKey = "button_color";
        public List<string> ABTestValues = new List<string>() { "control", "variant" };
        [Tooltip("Show the hidden A/B QA menu (tap the top-right corner 10 times) in release builds too. " +
                 "It is always available in development builds and the Editor, if the preload scene has an IABTestManager.")]
        public bool EnableAbTestQaMenu = false;
    }

    [System.Serializable]
    public class ZkSettingsType
    {
        [Header("Game Analytics")]
        public string GameAnalyticsGameKey;
        public string GameAnalyticsGameSecret;
        [Header("LevelPlay")]
        public string LevelPlayAppKey;
        public string BannerAdUnitId;
        public string InterstitialAdUnitId;
        public string RewardedVideoAdUnitId;
        [Tooltip("Optional bid floors in USD (minimum accepted bid). 0 = no floor. " +
                 "Raises eCPM but lowers fill; usually set later, from dashboard data.")]
        [Min(0)] public double BannerBidFloor;
        [Min(0)] public double InterstitialBidFloor;
        [Min(0)] public double RewardedBidFloor;
        [Header("In-App Purchase")]
        public string NoAdsProductID;
        public List<ZkProduct> Products = new List<ZkProduct>();
    }
}
