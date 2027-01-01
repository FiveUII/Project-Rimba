using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectRimba.Editor
{
    public static class WindowsBuildPipeline
    {
        [MenuItem("Project Rimba/Build/Build Windows 64-bit (.exe)")]
        public static void BuildWindows64()
        {
            PlayerSettings.productName = "Jungle Revenge";
            PlayerSettings.companyName = "Rimba Studio";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            var enabledScenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                {
                    enabledScenes.Add(s.path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                Debug.LogError("[WindowsBuildPipeline] FAILED: No enabled scenes in EditorBuildSettings.");
                return;
            }

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Windows"));
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }
            Directory.CreateDirectory(outDir);

            string exePath = Path.Combine(outDir, "JungleRevenge.exe");
            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[WindowsBuildPipeline] FAILED: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
                return;
            }

            Debug.Log($"[WindowsBuildPipeline] SUCCEEDED: path={exePath}, sizeBytes={summary.totalSize}, timeSec={summary.totalTime.TotalSeconds:F1}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
        }
    }
}
