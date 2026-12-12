using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ZKitSDK.Editor
{
    /// <summary>Adds the ZKIT scripting define once every third-party SDK from ZKInstaller is installed.</summary>
    public static class ZKitOnImport
    {
        public const string Define = "ZKIT";

        private static readonly NamedBuildTarget[] TargetGroups =
        {
            NamedBuildTarget.Standalone,
            NamedBuildTarget.Android,
            NamedBuildTarget.iOS
        };

        public static void UpdateDefines()
        {
            foreach (var package in ZKInstaller.DependencyPackages)
            {
                if (!package.isInstalled)
                {
                    Debug.Log("ZK--> Some packages not installed yet (" + package.Location + "), " + Define + " not added");
                    return;
                }
            }

            foreach (var targetGroup in TargetGroups)
            {
                PlayerSettings.GetScriptingDefineSymbols(targetGroup, out string[] currentDefinesArray);
                List<string> currentDefines = currentDefinesArray.ToList();
                if (!currentDefines.Contains(Define))
                {
                    currentDefines.Add(Define);
                    PlayerSettings.SetScriptingDefineSymbols(targetGroup, currentDefines.ToArray());
                }
            }
            Debug.Log("ZK--> " + Define + " symbol added");
        }
    }
}
