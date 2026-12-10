using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>Desktop build used only to check the scene loads outside the editor.</summary>
    public static class DemoBuildWin
    {
        [MenuItem("Interior Demo/Build Windows (diagnostic)")]
        public static void Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/CozyDemo.unity" },
                locationPathName = "Builds/Win/CozyCorner.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[DEMO] win " + s.result + " bytes=" + s.totalSize + " errors=" + s.totalErrors);
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
