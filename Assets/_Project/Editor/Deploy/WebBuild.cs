using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BuildTools
{
    /// <summary>
    /// Builds the Web (WebGL) version of Hivewreck into Build/Web, using the scenes in the build list.
    /// Run it from the Hivewreck/Build menu, or from the command line with Tools/Deploy/build-web.bat.
    /// The Player Settings keep Gzip compression with decompression fallback on, so the build runs on any static
    /// host (GitHub Pages included) without special server headers.
    /// </summary>
    internal static class WebBuild
    {
        private const string OutputPath = "Build/Web";

        [MenuItem("Hivewreck/Build/Web (WebGL)")]
        private static void BuildFromMenu()
        {
            Build();
        }

        // Called by -executeMethod BuildTools.WebBuild.BuildFromCommandLine
        public static void BuildFromCommandLine()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Build()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            bool ok = summary.result == BuildResult.Succeeded;

            if (ok)
                Debug.Log($"[WebBuild] Succeeded: {scenes.Length} scenes, {summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime.TotalMinutes:F1} min -> {OutputPath}");
            else
                Debug.LogError($"[WebBuild] {summary.result} with {summary.totalErrors} errors");

            return ok;
        }
    }
}
