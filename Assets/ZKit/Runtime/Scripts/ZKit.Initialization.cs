using UnityEngine;
#if ZKIT
using Unity.Services.LevelPlay;
#endif
using Object = UnityEngine.Object;

namespace ZKitSDK
{
    // Startup flow:
    //
    //   Initialize()
    //     ├─ GameAnalytics (iOS: ATT prompt first) ──(tracking resolved)──┬─ Facebook (app activation)
    //     │                                                               └─ LevelPlay.Init
    //     │      LevelPlay ──(OnInitSuccess)──┬─ Ads (banner / interstitial / rewarded)
    //     │                                   └─ ZKitObject
    //     │      LevelPlay ──(OnInitFailed)───── ZKitObject (game starts without ads)
    //     │      ZKitObject: waits for UGS to finish + GA remote configs (no timeout),
    //     │                  then A/B tests, then onReady
    //     └─ Unity Gaming Services ──(success or failure)── IAP
    //
    // Each service has an on/off switch in ZKitSettings (UseGameAnalytics, UseFacebook, UseAds, UseIAP). One that is off
    // is skipped, and nothing waits for it.
    // ATT is answered before LevelPlay.Init, as Apple and LevelPlay require.
    // In the Editor (or without ZKIT), ZKitObject starts right away (not after LevelPlay)
    // and skips the service wait, so onReady fires after 2 s. Ads and IAP keep starting in the background.
    //
    // Every service lives on its own child GameObject under one "ZKit" root that survives scene loads.
    public partial class ZKit
    {
        private const string SettingsPath = "ZKit/ZKitSettings";

        private static GameObject s_Root;

        /// <summary>The service switches of ZKitSettings. Without a settings asset every service is on.</summary>
        public static bool UseGameAnalytics => Settings == null || Settings.UseGameAnalytics;
        public static bool UseFacebook => Settings == null || Settings.UseFacebook;
        public static bool UseAds => Settings == null || Settings.UseAds;
        public static bool UseIAP => Settings == null || Settings.UseIAP;

        public static void Initialize(OnZKitReady onReady, bool isDebug = false)
        {
            m_IsDebug = isDebug;

            if (m_IsInitialized)
            {
                Log("already initialized!");
                return;
            }

            Log("Initialize ZKit");
            m_IsInitialized = true;
            OnReady = onReady;
            m_Settings = Resources.Load<ZKitSettingsScriptableObject>(SettingsPath);
            if (m_Settings == null)
            {
                Debug.LogError("ZK--> ZKitSettings not found at Resources/" + SettingsPath + ". Create it with ZKit → Settings.");
            }

            if (UseIAP)
            {
                InitializeUnityGamingService();
            }
            SetInstallDate();
            InitializeGameAnalytics();

#if UNITY_EDITOR || !ZKIT
            // Editor (or a build without the SDKs): don't wait for LevelPlay, become ready right away.
            // On device the readiness phase starts once LevelPlay has finished initializing.
            // If LevelPlay does start in the editor, it reuses this same object and doesn't start it twice.
            InitializeZKitObject();
#endif
        }

        /// <summary>
        /// Returns the service of type T, creating it on its own child of the persistent "ZKit" root
        /// the first time. Calling it again returns the same instance, so no service is ever created twice.
        /// </summary>
        internal static T GetOrCreateService<T>(string name) where T : Component
        {
            EnsureRoot();

            T existing = s_Root.GetComponentInChildren<T>(true);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(s_Root.transform, false);
            return go.AddComponent<T>();
        }

        /// <summary>Moves a scene object under the persistent "ZKit" root so it survives scene loads.</summary>
        internal static void KeepAlive(Component component)
        {
            EnsureRoot();
            component.transform.SetParent(s_Root.transform, true);
        }

        private static void EnsureRoot()
        {
            if (s_Root == null)
            {
                s_Root = new GameObject("ZKit");
                Object.DontDestroyOnLoad(s_Root);
            }
        }

        #region -- GameAnalytics (+ iOS ATT), Facebook and LevelPlay --

        private static void InitializeGameAnalytics()
        {
            if (!UseGameAnalytics && !UseFacebook && !UseAds)
            {
                // Nothing here tracks the user: no ATT prompt.
                OnTrackingResolved();
                return;
            }

            // On iOS this shows the ATT prompt first; Facebook and LevelPlay start only after the user has answered.
            GetOrCreateService<ZkGameAnalyticsInitializer>("ZkGAHandler").Initialize(OnTrackingResolved, UseGameAnalytics);
        }

        private static void OnTrackingResolved()
        {
            if (UseFacebook)
            {
                InitializeFacebook();
            }

            if (UseAds)
            {
                InitializeLevelPlay();
            }
            else
            {
                InitializeZKitObject();
            }
        }

        private static void InitializeFacebook()
        {
#if ZKIT
            GetOrCreateService<ZkFacebook>("ZkFacebook");
#endif
        }

        private static bool s_LevelPlayStarted;

        private static void InitializeLevelPlay()
        {
            if (s_LevelPlayStarted)
            {
                return;
            }
            s_LevelPlayStarted = true;

#if ZKIT
            string appKey = PlatformSettings?.LevelPlayAppKey;
            if (string.IsNullOrEmpty(appKey))
            {
                Debug.LogError("ZK--> LevelPlay App Key is empty in ZKitSettings; ads are disabled.");
                InitializeZKitObject();
                return;
            }

            LevelPlay.OnInitSuccess += OnLevelPlayInitSuccess;
            LevelPlay.OnInitFailed += OnLevelPlayInitFailed;
            // Ad revenue (ILRD) to GameAnalytics: must subscribe before Init.
            ZkGameAnalyticsILRD.Subscribe();

            if (m_IsDebug)
            {
                // Debug only: verbose adapter logs and the LevelPlay Test Suite (opened after init).
                LevelPlay.SetAdaptersDebug(true);
                LevelPlay.SetMetaData("is_test_suite", "enable");
            }

            LevelPlay.Init(appKey);
            Debug.Log("ZK--> LevelPlay Init");
#endif
        }

#if ZKIT
        private static void OnLevelPlayInitSuccess(LevelPlayConfiguration configuration)
        {
            LevelPlay.OnInitSuccess -= OnLevelPlayInitSuccess;
            LevelPlay.OnInitFailed -= OnLevelPlayInitFailed;
            Debug.Log("ZK--> LevelPlay initialized");

            if (m_IsDebug)
            {
                LevelPlay.LaunchTestSuite();
            }

            InitializeAds();
            InitializeZKitObject();
        }

        private static void OnLevelPlayInitFailed(LevelPlayInitError error)
        {
            LevelPlay.OnInitSuccess -= OnLevelPlayInitSuccess;
            LevelPlay.OnInitFailed -= OnLevelPlayInitFailed;
            Debug.LogError("ZK--> LevelPlay init failed: " + error?.ErrorCode + " " + error?.ErrorMessage +
                           ". The game starts without ads.");

            // Ads are unavailable, but the game must still start.
            InitializeZKitObject();
        }
#endif

        private static void InitializeAds()
        {
            m_ZkLevelPlay = GetOrCreateService<ZkLevelPlay>("ZkLevelPlay");
            m_ZkLevelPlay.Initialize(m_Settings);

            if (m_BannerRequested)
            {
                m_BannerRequested = false;
                m_ZkLevelPlay.ShowBanner();
            }
        }

        private static void InitializeZKitObject()
        {
            m_Instance = GetOrCreateService<ZKitObject>("ZKitObject");
            m_Instance.Initialize(m_Settings, OnReady);
        }

        #endregion

        #region -- Unity Gaming Services and IAP --

        /// <summary>True once Unity Gaming Services has finished starting, whether it succeeded or failed.</summary>
        internal static bool IsUgsInitFinished { get; private set; }

        private static void InitializeUnityGamingService()
        {
            GetOrCreateService<ZkUnityGamingServiceObject>("ZkUnityGamingServiceInitializer")
                .Initialize(OnGamingServiceInitializationSuccess, OnGamingServiceInitializationFailed);
        }

        private static void OnGamingServiceInitializationSuccess()
        {
            Debug.Log("ZK--> UGS init Success");
            IsUgsInitFinished = true;
            InitializeIAP();
        }

        private static void OnGamingServiceInitializationFailed(string error)
        {
            Debug.Log("ZK--> UGS init Failed " + error);
            IsUgsInitFinished = true;
            InitializeIAP(); // the store works without UGS
        }

        private static void InitializeIAP()
        {
            m_IAPManager = GetOrCreateService<ZkIAPManager>("ZkIAPManager");
            _ = m_IAPManager.Initialize();
        }

        #endregion

        /// <summary>The Android or iOS block of ZKitSettings for the running platform.</summary>
        internal static ZkSettingsType PlatformSettings
        {
            get
            {
                if (Settings == null)
                {
                    return null;
                }
#if UNITY_IOS
                return Settings.iOS;
#else
                return Settings.Android;
#endif
            }
        }

        private static void Log(string message)
        {
            if (m_IsDebug)
            {
                Debug.Log("ZK--> " + message);
            }
        }
    }
}
