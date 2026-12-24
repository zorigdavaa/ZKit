using System;
using UnityEngine;
#if ZKIT
using GameAnalyticsSDK;
#endif

namespace ZKitSDK
{
    /// <summary>
    /// Starts GameAnalytics. On iOS it first shows the App Tracking Transparency prompt (through GameAnalytics),
    /// and calls onTrackingResolved once the user has answered, so the ad SDK starts after ATT.
    /// On other platforms onTrackingResolved is called right away.
    /// With startGameAnalytics off it only shows the prompt: another SDK starts GameAnalytics.
    /// </summary>
    public class ZkGameAnalyticsInitializer : MonoBehaviour
#if ZKIT
        , IGameAnalyticsATTListener
#endif
    {
        private Action m_OnTrackingResolved;
        private bool m_StartGameAnalytics;

        public void Initialize(Action onTrackingResolved, bool startGameAnalytics = true)
        {
            m_StartGameAnalytics = startGameAnalytics;
            m_OnTrackingResolved = onTrackingResolved;
#if ZKIT
            if (Application.platform == RuntimePlatform.IPhonePlayer)
            {
                GameAnalytics.RequestTrackingAuthorization(this);
                return;
            }

            StartGameAnalytics();
#endif
            ResolveTracking();
        }

        // Runs the callback once, whatever the ATT answer.
        private void ResolveTracking()
        {
            Action callback = m_OnTrackingResolved;
            m_OnTrackingResolved = null;
            callback?.Invoke();
        }

#if ZKIT
        private void StartGameAnalytics()
        {
            if (m_StartGameAnalytics)
            {
                GameAnalytics.Initialize();
            }
        }

        private void InitializeAfterAtt(string status)
        {
            Debug.Log("ZK--> ATT " + status);
            StartGameAnalytics();
            ResolveTracking();
        }

        public void GameAnalyticsATTListenerNotDetermined() => InitializeAfterAtt("not determined");
        public void GameAnalyticsATTListenerRestricted() => InitializeAfterAtt("restricted");
        public void GameAnalyticsATTListenerDenied() => InitializeAfterAtt("denied");
        public void GameAnalyticsATTListenerAuthorized() => InitializeAfterAtt("authorized");
#endif
    }
}
