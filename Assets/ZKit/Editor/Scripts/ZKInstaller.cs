#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;
using static System.IO.Path;
using static UnityEditor.AssetDatabase;

namespace ZKitSDK.Editor
{
    public static class ZKInstaller
    {
        // SessionState survives domain reloads (but not closing the editor)
        const string KeyRunning = "ZK_Installing";
        const string KeyIndex = "ZK_InstallIndex";

        // Installed in this order. EDM must come before Facebook (its editor code needs EDM).
        // Facebook is a .unitypackage imported into Assets/FacebookSDK, as in CandyKit.
        // LevelPlay ("Ads Mediation") comes from the Unity registry.
        // After it, install ad network adapters from Ads Mediation → Network Manager.
        public static List<PackageData> DependencyPackages = new List<PackageData>()
        {
            // new PackageData()
            // {
            //     Url = "https://github.com/googlesamples/unity-jar-resolver.git?path=upm",
            //     Location = "Packages/com.google.external-dependency-manager",
            //     Type = 0,
            // },
            new PackageData()
            {
                Url = "https://github.com/GameAnalytics/GA-SDK-UNITY.git",
                Location = "Packages/com.gameanalytics.sdk",
                // TinySauce / VoodooSauce bring their own copy in Assets; a second one would clash with it.
                AssemblyName = "GameAnalyticsSDK",
                Type = 0,
            },
            new PackageData()
            {
                Url = "https://github.com/Tur-Ochir/blackcandy-packages/releases/download/facebook-unity-sdk-v18.1.0/facebook-sdk.unitypackage",
                Location = "Assets/FacebookSDK",
                Type = 1,
            },
            new PackageData()
            {
                Url = "com.unity.services.levelplay",
                Location = "Packages/com.unity.services.levelplay",
                Type = 0,
            },
        };

        public static CancellationTokenSource tokenSource = new CancellationTokenSource();
        static ZKInstallerProgressWindow progressWindow;

        public static void Cancel()
        {
            try { tokenSource?.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        // ---------------------------------------------------------------
        // Resume after a domain reload (Client.Add / ImportPackage trigger them)
        // ---------------------------------------------------------------
        [InitializeOnLoadMethod]
        static void ResumeAfterReload()
        {
            if (!SessionState.GetBool(KeyRunning, false)) return;
            int index = SessionState.GetInt(KeyIndex, 0);
            EditorApplication.delayCall += () => { _ = Run(index); };
        }

        [MenuItem("BlackCandy/ZKit/Install Packages", false, 0)]
        public static void InstallPackages()
        {
            SessionState.SetBool(KeyRunning, true);
            SessionState.SetInt(KeyIndex, 0);
            _ = Run(0);
        }

        static async Task Run(int start)
        {
            Cancel();
            tokenSource = new CancellationTokenSource();
            progressWindow = ZKInstallerProgressWindow.Open();
            int total = DependencyPackages.Count;

            try
            {
                for (int i = start; i < total; i++)
                {
                    // Remember where we are in case a reload kills this method
                    SessionState.SetInt(KeyIndex, i);

                    // i = packages already completed

                    var item = DependencyPackages[i];
                    progressWindow.Report($"Installing package {i + 1} of {total} {item.Location}", i, total);
                    bool ok = item.isUPM
                        ? await InstallUPMPackage(item)
                        : await DownloadAndInstallPackage(item);

                    if (!ok)
                    {
                        progressWindow.Complete($"Failed on package {i + 1}. See Console for details.");
                        return;
                    }
                }

                progressWindow.Complete("Successfully installed all packages");
            }
            catch (OperationCanceledException)
            {
                Debug.Log("ZKit install cancelled.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (progressWindow != null) progressWindow.Complete("Error: " + e.Message);
            }
            finally
            {
                // Does not run when a domain reload tears us down, which is exactly
                // what we want: the flag stays set and ResumeAfterReload picks up.
                ZKitOnImport.UpdateDefines();
                SessionState.SetBool(KeyRunning, false);
            }
        }

        // ---------------------------------------------------------------
        // UPM
        // ---------------------------------------------------------------
        private static async Task<bool> InstallUPMPackage(PackageData package)
        {
            // 1. Already installed?
            if (package.isInstalled)
            {
                Debug.Log($"Already Installed: {package.Location}");
                return true;
            }
            // var listRequest = Client.List(true); // offline lookup
            // while (!listRequest.IsCompleted)
            // {
            //     tokenSource.Token.ThrowIfCancellationRequested();
            //     await Task.Delay(100);
            // }

            // if (listRequest.Status == StatusCode.Success)
            // {
            //     foreach (var installedPkg in listRequest.Result)
            //     {
            //         // packageId for git packages looks like "name@url", so compare name
            //         if (package.PackageId == installedPkg.name)
            //         {
            //             Debug.Log($"Package already installed, skipping: {package.PackageId}");
            //             return true;
            //         }
            //     }
            // }

            // 2. Install
            var request = Client.Add(package.Url);
            while (!request.IsCompleted)
            {
                tokenSource.Token.ThrowIfCancellationRequested();
                await Task.Delay(100);
            }

            if (request.Status == StatusCode.Success)
            {
                Debug.Log($"Installed: {request.Result.packageId}");
                return true;
            }

            Debug.LogError($"Failed UPM install: {package.Url}\n{request.Error?.message}");
            return false;
        }

        // ---------------------------------------------------------------
        // .unitypackage
        // ---------------------------------------------------------------
        private static async Task<bool> DownloadAndInstallPackage(PackageData package)
        {
            if (package.isInstalled)
            {
                Debug.Log($"Already Installed: {package.Location}");
                return true;
            }

            string fileName = GetFileName(package.Url);
            string tempPath = Combine(GetTempPath(), fileName);

            Debug.Log($"Downloading {fileName}");

            using (var request = UnityWebRequest.Get(package.Url))
            {
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    tokenSource.Token.ThrowIfCancellationRequested();
                    await Task.Delay(100);
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"Failed Download: {fileName}\n{request.error}");
                    return false;
                }

                File.WriteAllBytes(tempPath, request.downloadHandler.data);
            }

            Debug.Log($"Downloaded: {fileName}");

            AssetDatabase.ImportPackage(tempPath, false);
            Debug.Log($"Imported: {fileName}");

            await Task.Delay(1000);
            return true;
        }
    }

    public sealed class PackageData
    {
        public string Url;
        public string Location;
        public int Type; // 0: UPM, 1: .unitypackage
        // Optional: an assembly of this SDK. If the project already has it from somewhere else, the package isn't added.
        public string AssemblyName;
        // public string PackageId = "None";
        public bool isUPM => Type == 0;
        public bool isInstalled => IsValidFolder(Location) ||
            (!string.IsNullOrEmpty(AssemblyName) &&
             UnityEditor.Compilation.CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName) != null);
    }

    internal sealed class ZKInstallerProgressWindow : EditorWindow
    {
        [SerializeField] string status;
        [SerializeField] float progress;
        [SerializeField] bool isComplete;

        public static ZKInstallerProgressWindow Open()
        {
            // Close stale windows left over from a previous run / domain reload
            foreach (var w in Resources.FindObjectsOfTypeAll<ZKInstallerProgressWindow>())
            {
                if (w != null) w.Close();
            }

            var window = CreateInstance<ZKInstallerProgressWindow>();
            window.titleContent = new GUIContent("ZKit Installer");
            window.minSize = window.maxSize = new Vector2(420, 100);
            window.status = "Preparing package installation... Can take some time";
            window.progress = 0f;
            window.isComplete = false;
            window.ShowUtility(); // not modal: keeps the editor loop running normally
            return window;
        }

        public void Report(string message, float completedPackages, int totalPackages)
        {
            status = message;
            progress = totalPackages == 0 ? 1f : completedPackages / totalPackages;
            Repaint();
        }

        public void Complete(string message)
        {
            status = message;
            progress = 1f;
            isComplete = true;
            Repaint();
        }

        void OnGUI()
        {
            GUILayout.Space(12);
            EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
            GUILayout.Space(8);

            if (isComplete)
            {
                if (GUILayout.Button("Close"))
                {
                    ZKInstaller.Cancel();
                    Close();
                }
            }
            else
            {
                Rect progressRect = EditorGUILayout.GetControlRect(false, 18);
                EditorGUI.ProgressBar(progressRect, progress, $"{progress:P0}");
            }
        }
    }
}
#endif
