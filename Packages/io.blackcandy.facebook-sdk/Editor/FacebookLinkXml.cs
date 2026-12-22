using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

namespace BlackCandy.FacebookSDK.Editor
{
    /// <summary>
    /// Unity only reads link.xml files under Assets/, so the one in this package is passed to the linker here.
    /// Without it, code stripping removes the Android/iOS wrappers that Facebook.Unity loads by reflection,
    /// and FB.Init fails in release builds.
    /// </summary>
    internal sealed class FacebookLinkXml : IUnityLinkerProcessor
    {
        private const string LinkXmlPath = "Packages/io.blackcandy.facebook-sdk/link.xml";

        public int callbackOrder => 0;

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            return Path.GetFullPath(LinkXmlPath);
        }
    }
}
