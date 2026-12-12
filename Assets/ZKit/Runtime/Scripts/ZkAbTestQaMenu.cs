using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZKitSDK
{
    /// <summary>
    /// Hidden A/B test QA menu, created automatically by ZKit before onReady when:
    ///   - the preload scene has an IABTestManager (no A/B tests, no menu), and
    ///   - it's a development build (or the Editor), or Settings.EnableAbTestQaMenu is on.
    /// It loads the Resources/ZKit/ABTestTester prefab onto its own overlay canvas under the persistent
    /// "ZKit" object, so it's on top of every scene without placing anything in the game's scenes.
    /// Open it by tapping the invisible top-right corner button 10 times.
    /// </summary>
    /// 
    public class ZkAbTestQaMenu : MonoBehaviour
    {
        private const string PrefabPath = "ZKit/ABTestTester";

        // Above any game UI.
        private const int SortingOrder = 32000;

        // The prefab is laid out for a 1080x1920 portrait screen.
        private static readonly Vector2 ReferenceResolution = new Vector2(1080, 1920);

        private EventSystem m_OwnEventSystem;
        private bool m_Built;

        internal static bool ShouldCreate(ZKitSettingsScriptableObject settings)
        {
            if (ZKit.AbTest == null)
            {
                return false;
            }

            return Debug.isDebugBuild || (settings != null && settings.EnableAbTestQaMenu);
        }

        internal void Build()
        {
            if (m_Built)
            {
                return;
            }

            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("ZK--> A/B QA menu prefab not found at Resources/" + PrefabPath);
                return;
            }

            m_Built = true;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            Instantiate(prefab, transform, false);

            UpdateEventSystem();
            SceneManager.sceneLoaded += OnSceneLoaded;
            Debug.Log("ZK--> A/B QA menu ready (tap the top-right corner 10 times)");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpdateEventSystem();
        }

        // UI taps need exactly one active EventSystem. Use the scene's own when it has one;
        // otherwise turn on ours, so the menu still works in scenes without UI.
        private void UpdateEventSystem()
        {
            bool sceneHasOne = FindObjectsByType<EventSystem>(FindObjectsSortMode.None)
                .Any(eventSystem => eventSystem != null && eventSystem != m_OwnEventSystem);

            if (sceneHasOne)
            {
                if (m_OwnEventSystem != null)
                {
                    m_OwnEventSystem.gameObject.SetActive(false);
                }
                return;
            }

            if (m_OwnEventSystem == null)
            {
                GameObject go = new GameObject("ZkEventSystem");
                go.transform.SetParent(transform, false);
                m_OwnEventSystem = go.AddComponent<EventSystem>();
                AddInputModule(go);
            }

            m_OwnEventSystem.gameObject.SetActive(true);
        }

        // Works with either input backend without ZKit depending on the Input System package.
        private static void AddInputModule(GameObject go)
        {
#if ENABLE_INPUT_SYSTEM
            System.Type inputSystemModule =
                System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null)
            {
                go.AddComponent(inputSystemModule);
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
