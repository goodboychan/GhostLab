using System;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace GhostLab.Editor
{
    sealed class QuestPassthroughBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        const string Plugin = "Packages/com.unity.xr.meta-openxr/Runtime/Plugins/android/arm64/libUnityARFoundationMeta.so";
        const string ApkEntry = "lib/arm64-v8a/libUnityARFoundationMeta.so";

        // Apply after OpenXR has selected the native plug-ins for the Android target.
        public int callbackOrder => 100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            var importer = AssetImporter.GetAtPath(Plugin) as PluginImporter;
            if (importer == null || !importer.GetCompatibleWithPlatform(BuildTarget.Android))
                throw new BuildFailedException("The Unity Meta package has no compatible Quest camera provider at " + Plugin);
            importer.SetIncludeInBuildDelegate(_ => true);
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android ||
                !report.summary.outputPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) return;
            using var apk = ZipFile.OpenRead(report.summary.outputPath);
            var entry = apk.GetEntry(ApkEntry);
            if (entry == null || entry.Length == 0)
                throw new BuildFailedException("Missing Quest passthrough native provider in APK: " + ApkEntry);
        }
    }
}
