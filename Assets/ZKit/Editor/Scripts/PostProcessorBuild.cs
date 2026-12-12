using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using System.IO;
using UnityEditor.iOS.Xcode;
using ZKitSDK;
#endif

namespace ZKitSDK.Editor
{
    /// <summary>
    /// iOS: writes the App Tracking Transparency prompt text (NSUserTrackingUsageDescription) into Info.plist.
    /// ZKit shows the ATT prompt (through GameAnalytics) before starting LevelPlay, and iOS crashes the app
    /// if that key is missing. An existing value (set by another plugin) is kept.
    /// </summary>
    public static class PostProcessorBuild
    {
        [PostProcessBuild(999)]
        public static void OnPostProcessBuild(BuildTarget target, string buildPath)
        {
#if UNITY_IOS
            if (target != BuildTarget.iOS)
            {
                return;
            }

            string plistPath = Path.Combine(buildPath, "Info.plist");
            if (!File.Exists(plistPath))
            {
                Debug.LogError("ZK--> Info.plist not found at " + plistPath);
                return;
            }

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            const string key = "NSUserTrackingUsageDescription";
            if (plist.root[key] == null)
            {
                var settings = Resources.Load<ZKitSettingsScriptableObject>("ZKit/ZKitSettings");
                string text = settings != null && !string.IsNullOrEmpty(settings.AttUsageDescription)
                    ? settings.AttUsageDescription
                    : "Your data will be used to provide you a better and personalized ad experience.";
                plist.root.SetString(key, text);
                plist.WriteToFile(plistPath);
                Debug.Log("ZK--> Added " + key + " to Info.plist");
            }
#endif
        }
    }
}
