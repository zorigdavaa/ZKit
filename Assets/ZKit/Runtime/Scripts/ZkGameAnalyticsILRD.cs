using UnityEngine;
#if ZKIT && UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if ZKIT
using System.Collections.Concurrent;
using Unity.Services.LevelPlay;
#endif

namespace ZKitSDK
{
    /// <summary>
    /// Sends LevelPlay impression-level ad revenue (ILRD) to GameAnalytics through the GameAnalytics native SDK,
    /// as the "ironsource" ad network (the same native calls GameAnalytics' own ironSource integration uses).
    ///
    /// Uses the global LevelPlay.OnImpressionDataReady event so it works on every Ads Mediation 9.x version
    /// (on 9.5.0+ that event is deprecated in favour of per-ad events, but still delivered).
    /// The event fires on a background thread, so impressions are queued and sent from the main thread
    /// by Flush(), which ZkLevelPlay calls every frame.
    /// </summary>
    public static class ZkGameAnalyticsILRD
    {
#if ZKIT
        private static readonly ConcurrentQueue<LevelPlayImpressionData> s_Queue = new ConcurrentQueue<LevelPlayImpressionData>();
        private static bool s_Subscribed;
        private static string s_Version;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaClass s_GA;
#endif
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void addImpressionEvent(string adNetworkName, string adNetworkVersion, string impressionData, string customFields);
#endif

        /// <summary>Subscribes to LevelPlay ILRD. Call before LevelPlay.Init.</summary>
        internal static void Subscribe()
        {
            if (s_Subscribed)
            {
                return;
            }
            s_Subscribed = true;
#pragma warning disable CS0618 // Deprecated on 9.5.0+, kept for compatibility with 9.0–9.4.
            LevelPlay.OnImpressionDataReady += OnImpressionDataReady;
#pragma warning restore CS0618
        }

        // Background thread: only queue, no Unity API calls here.
        private static void OnImpressionDataReady(LevelPlayImpressionData impression)
        {
            if (impression != null)
            {
                s_Queue.Enqueue(impression);
            }
        }

        /// <summary>Sends queued impressions. Main thread only.</summary>
        internal static void Flush()
        {
            while (s_Queue.TryDequeue(out LevelPlayImpressionData impression))
            {
                Send(impression);
            }
        }

        private static void Send(LevelPlayImpressionData impression)
        {
            if (string.IsNullOrEmpty(impression.AllData))
            {
                return;
            }

            if (ZKit.m_IsDebug)
            {
                Debug.Log($"ZK--> ILRD {impression.AdNetwork} / {impression.AdFormat} / {impression.Revenue ?? 0}");
            }

            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (s_GA == null)
                {
                    s_GA = new AndroidJavaClass("com.gameanalytics.sdk.GameAnalytics");
                }
                s_GA.CallStatic("addImpressionIronSourceEvent", Version, impression.AllData);
#elif UNITY_IOS && !UNITY_EDITOR
                addImpressionEvent("ironsource", Version, impression.AllData, null);
#endif
            }
            catch (System.Exception ex)
            {
                // Revenue reporting must never break the game.
                Debug.LogWarning("ZK--> GameAnalytics ILRD failed: " + ex.Message);
            }
        }

        // LevelPlay plugin version without a "-label" suffix, as GameAnalytics expects.
        private static string Version
        {
            get
            {
                if (s_Version == null)
                {
                    string v = LevelPlay.PluginVersion ?? string.Empty;
                    int dash = v.IndexOf('-');
                    s_Version = dash >= 0 ? v.Substring(0, dash) : v;
                }
                return s_Version;
            }
        }
#endif
    }
}
