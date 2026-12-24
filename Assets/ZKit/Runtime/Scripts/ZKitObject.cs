using System.Collections;
using System.Linq;
using UnityEngine;
#if ZKIT && !UNITY_EDITOR
using GameAnalyticsSDK;
#endif

namespace ZKitSDK
{
    /// <summary>
    /// Final startup phase, created once LevelPlay has finished initializing (success or failure):
    /// on device, waits until Unity Gaming Services has finished starting and GameAnalytics remote configs are ready
    /// (no timeout: the game doesn't start without GameAnalytics); in the Editor, waits 2 seconds.
    /// Then sets up A/B tests and calls the game's onReady.
    /// </summary>
    public class ZKitObject : MonoBehaviour
    {
        // How often to log while still waiting, so a stuck start is visible in device logs.
        private const float WaitLogInterval = 5f;

        private ZKitSettingsScriptableObject m_Settings;
        private bool m_Started;

        public void Initialize(ZKitSettingsScriptableObject settings, ZKit.OnZKitReady onReady)
        {
            if (m_Started)
            {
                return;
            }

            m_Started = true;
            m_Settings = settings;
            StartCoroutine(StartupRoutine(onReady));
        }

        private IEnumerator StartupRoutine(ZKit.OnZKitReady onReady)
        {
            yield return WaitForServices();

            InitializeAbTests();

            onReady?.Invoke();
        }

        // On device, waits as long as it takes for both:
        //  - Unity Gaming Services to finish starting (success or failure, so a UGS failure can't block the game), and
        //  - GameAnalytics remote configs (A/B test variants come from them). Offline on a first launch,
        //    this keeps waiting until a connection comes back.
        // A service that is switched off in ZKitSettings is not waited for.
        // In the Editor (or without ZKIT), remote configs aren't used, so it only waits a fixed 2 seconds.
        private IEnumerator WaitForServices()
        {
#if UNITY_EDITOR || !ZKIT
            Debug.Log("ZK--> Editor: waiting 2s instead of UGS and GameAnalytics remote configs");
            yield return new WaitForSeconds(2f);
#else
            float startTime = Time.realtimeSinceStartup;
            float nextLogTime = startTime + WaitLogInterval;

            while (!IsUgsReady() || !IsGameAnalyticsReady())
            {
                if (Time.realtimeSinceStartup >= nextLogTime)
                {
                    Debug.LogWarning("ZK--> Still waiting (" + (int)(Time.realtimeSinceStartup - startTime) + "s): " +
                                     (IsUgsReady() ? "" : "UGS ") +
                                     (IsGameAnalyticsReady() ? "" : "GameAnalytics remote configs"));
                    nextLogTime += WaitLogInterval;
                }
                yield return null;
            }

            Debug.Log("ZK--> Services ready after " +
                      (Time.realtimeSinceStartup - startTime).ToString("0.0") + "s");
#endif
        }

#if ZKIT && !UNITY_EDITOR
        private static bool IsUgsReady() => !ZKit.UseIAP || ZKit.IsUgsInitFinished;

        private static bool IsGameAnalyticsReady() => !ZKit.UseGameAnalytics || GameAnalytics.IsRemoteConfigsReady();
#endif

        // Looks for the game's IABTestManager in the preload scene. None means the game runs no A/B tests.
        // Runs before onReady, so variants are assigned before the game loads its main scene.
        private void InitializeAbTests()
        {
            IABTestManager abTestManager = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .OfType<IABTestManager>()
                .FirstOrDefault();

            if (abTestManager == null)
            {
                Debug.Log("ZK--> No IABTestManager in scene, no A/B tests running");
                return;
            }

            // The manager lives in the preload scene; keep it alive so ZKit.AbTest stays valid in the main scene.
            ZKit.KeepAlive((MonoBehaviour)abTestManager);
            ZKit.AbTest = abTestManager;

            try
            {
                abTestManager.Initialize();
                Debug.Log("ZK--> A/B tests initialized: " + abTestManager.GetType().Name);
            }
            catch (System.Exception ex)
            {
                // A bug in the game's A/B setup must not stop the game from starting.
                Debug.LogError("ZK--> A/B test manager failed to initialize: " + ex);
            }

            if (ZkAbTestQaMenu.ShouldCreate(m_Settings))
            {
                ZKit.GetOrCreateService<ZkAbTestQaMenu>("ZkAbTestQaMenu").Build();
            }
        }
    }
}
