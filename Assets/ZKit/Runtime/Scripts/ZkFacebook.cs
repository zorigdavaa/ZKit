using UnityEngine;
#if ZKIT && ZKIT_FACEBOOK
using Facebook.Unity;
#endif

namespace ZKitSDK
{
    /// <summary>
    /// Starts the Facebook SDK and logs app activations (installs and sessions for Meta ads attribution).
    /// The App ID and Client Token come from FacebookSettings, which BlackCandy → ZKit → Setup Credentials
    /// fills from ZKitSettings. ZKIT_FACEBOOK is defined by the asmdef when io.blackcandy.facebook-sdk is installed.
    /// </summary>
    public class ZkFacebook : MonoBehaviour
    {
#if ZKIT && ZKIT_FACEBOOK
        private bool m_InitPending;
        private float m_TimeScaleBeforeHide = 1f;

        private void Awake()
        {
            Init();
        }

        private void Init()
        {
            if (FB.IsInitialized)
            {
                FB.ActivateApp();
                return;
            }
            if (m_InitPending)
            {
                return;
            }
            m_InitPending = true;
            FB.Init(OnInitComplete, OnHideUnity);
        }

        private void OnInitComplete()
        {
            m_InitPending = false;
            if (FB.IsInitialized)
            {
                FB.ActivateApp();
                Debug.Log("ZK--> Facebook initialized");
            }
            else
            {
                Debug.LogWarning("ZK--> Facebook failed to initialize (check App ID / Client Token in Facebook settings)");
            }
        }

        // A Facebook dialog covers the game: pause it, then put back the game's own time scale.
        private void OnHideUnity(bool isGameShown)
        {
            if (!isGameShown)
            {
                m_TimeScaleBeforeHide = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = m_TimeScaleBeforeHide;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
            {
                // Counts the resume as a session; retries init if it failed earlier.
                Init();
            }
        }
#endif
    }
}
