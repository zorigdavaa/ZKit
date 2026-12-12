using System.IO;
using UnityEditor;
using UnityEngine;
#if ZKIT
using GameAnalyticsSDK;
#endif

namespace ZKitSDK.Editor
{
    public static class ZKitSettings
    {
        public const string Path = "Assets/Resources/ZKit/ZKitSettings.asset";

        [MenuItem("BlackCandy/ZKit/Settings", false, 1)]
        private static void ShowSettings()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(Path);

            if (asset)
            {
                AssetDatabase.OpenAsset(asset);
                Selection.activeObject = asset;
                return;
            }

            Directory.CreateDirectory("Assets/Resources/ZKit");
            ZKitSettingsScriptableObject settingsAsset = ScriptableObject.CreateInstance<ZKitSettingsScriptableObject>();
            AssetDatabase.CreateAsset(settingsAsset, Path);
            AssetDatabase.SaveAssets();
            AssetDatabase.OpenAsset(settingsAsset);
            Selection.activeObject = settingsAsset;
        }

        /// <summary>Copies the GameAnalytics keys from ZKitSettings into the GameAnalytics settings.</summary>
        [MenuItem("BlackCandy/ZKit/Setup Credentials", false, 2)]
        private static void SetupConfigurations()
        {
#if ZKIT
            ZKitSettingsScriptableObject settings = AssetDatabase.LoadAssetAtPath<ZKitSettingsScriptableObject>(Path);
            if (settings == null)
            {
                Debug.LogError("ZK--> " + Path + " not found. Open BlackCandy → ZKit → Settings first.");
                return;
            }

            GameAnalytics.SettingsGA.UsePlayerSettingsBuildNumber = true;
            while (GameAnalytics.SettingsGA.Platforms.Count > 0)
            {
                GameAnalytics.SettingsGA.RemovePlatformAtIndex(0);
            }
            GameAnalytics.SettingsGA.AddPlatform(RuntimePlatform.Android);
            GameAnalytics.SettingsGA.AddPlatform(RuntimePlatform.IPhonePlayer);

            GameAnalytics.SettingsGA.UpdateGameKey(0, settings.Android.GameAnalyticsGameKey);
            GameAnalytics.SettingsGA.UpdateSecretKey(0, settings.Android.GameAnalyticsGameSecret);
            GameAnalytics.SettingsGA.UpdateGameKey(1, settings.iOS.GameAnalyticsGameKey);
            GameAnalytics.SettingsGA.UpdateSecretKey(1, settings.iOS.GameAnalyticsGameSecret);

            EditorUtility.SetDirty(GameAnalytics.SettingsGA);
            AssetDatabase.SaveAssets();
            Debug.Log("ZK--> GameAnalytics credentials updated");
#else
            Debug.LogWarning("ZK--> Run BlackCandy → ZKit → Install Packages first (ZKIT define missing).");
#endif
        }
    }
}
