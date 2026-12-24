using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
#if ZKIT
using GameAnalyticsSDK;
#endif
#if ZKIT
using Facebook.Unity.Editor;
using Facebook.Unity.Settings;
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

        /// <summary>Copies the GameAnalytics and Facebook keys from ZKitSettings into those SDKs' own settings.</summary>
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

            // A service that is off belongs to another SDK (or isn't used): leave its settings alone.
            if (settings.UseGameAnalytics) SetupGameAnalytics(settings);
            else Debug.Log("ZK--> GameAnalytics is off in ZKitSettings; its settings are not changed.");

            if (settings.UseFacebook) SetupFacebook(settings);
            else Debug.Log("ZK--> Facebook is off in ZKitSettings; its settings are not changed.");
#else
            Debug.LogWarning("ZK--> Run BlackCandy → ZKit → Install Packages first (ZKIT define missing).");
#endif
        }

#if ZKIT
        private static void SetupGameAnalytics(ZKitSettingsScriptableObject settings)
        {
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
        }

        private static void SetupFacebook(ZKitSettingsScriptableObject settings)
        {
            if (string.IsNullOrEmpty(settings.FacebookAppID) || string.IsNullOrEmpty(settings.FacebookAppClientToken))
            {
                Debug.LogWarning("ZK--> Facebook App ID or Client Token is empty in ZKitSettings; Facebook settings not changed.");
                return;
            }

            if (FacebookSettings.NullableInstance == null)
            {
                // Creates Assets/FacebookSDK/SDK/Resources/FacebookSettings.asset.
                FacebookSettingsEditor.Edit();
            }

            FacebookSettings.AppLabels = new List<string> { Application.productName };
            FacebookSettings.AppIds = new List<string> { settings.FacebookAppID };
            FacebookSettings.ClientTokens = new List<string> { settings.FacebookAppClientToken };
            FacebookSettings.SelectedAppIndex = 0;
            EditorUtility.SetDirty(FacebookSettings.Instance);
            AssetDatabase.SaveAssets();

            // Writes the App ID into Assets/Plugins/Android/AndroidManifest.xml.
            ManifestMod.GenerateManifest();
            Debug.Log("ZK--> Facebook credentials updated");
        }
#endif
    }
}
