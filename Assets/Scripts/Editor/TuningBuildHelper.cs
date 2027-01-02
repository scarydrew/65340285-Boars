using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Incremental.Editor
{
    public static class TuningBuildHelper
    {
        [MenuItem("Incremental/Build Windows Player (With Tuning Studio)")]
        public static void BuildWindowsPlayer()
        {
            string outDir = Path.GetFullPath("Builds/65340285Boars");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "65340285Boars.exe");

            var scenes = new[] { "Assets/Scenes/MainCamp.unity" };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[TuningBuildHelper] Build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[TuningBuildHelper] Build succeeded: {exePath} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }
    }
}
