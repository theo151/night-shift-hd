using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Night Shift → Build playtest: a Windows build into "E:\Night Shift V3 Project\Builds\Playtest" (beside the project),
    /// using the project as it is configured now; the result goes to the console and Builds/Playtest/build_report.txt.
    /// Also turns domain reload back on for Play mode, so every play session starts from clean statics like a build does.
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestBuild
    {
        static PlaytestBuild()
        {
            if (EditorSettings.enterPlayModeOptionsEnabled)
            {
                EditorSettings.enterPlayModeOptionsEnabled = false;
                Debug.Log("[NightShift] Play mode now reloads the domain: each session starts clean, as in a build");
            }
        }

        [MenuItem("Night Shift/Build playtest (Windows)")]
        public static void Build() => BuildTo("Playtest");

        // Allow a side-by-side test while the previous playtest is still running.
        public static void BuildTo(string folder)
        {
            if (Application.isPlaying) { Debug.LogWarning("[NightShift] stop Play mode first"); return; }
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Builds", folder));
            Directory.CreateDirectory(dir);
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
            var opts = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.Combine(dir, "NightShift.exe"), target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
            };
            PlayerSettings.bundleVersion = BuildScript.Version + "-playtest";
            // start at 1080p borderless, not the monitor's native size (4K/ultrawide breaks streaming through Parsec)
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(opts);
            var msg = $"{System.DateTime.Now:yyyy-MM-dd HH:mm} build {report.summary.result}  errors {report.summary.totalErrors}  {report.summary.totalSize / 1048576f:0} MB  {report.summary.totalTime}";
            File.WriteAllText(Path.Combine(dir, "build_report.txt"), msg + "\n");
            Debug.Log("[NightShift] " + msg + "  -> " + dir);
        }
    }
}
