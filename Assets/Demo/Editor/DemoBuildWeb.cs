using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>Builds the WebGL player that gets handed to the browser.</summary>
    public static class DemoBuildWeb
    {
        const string ScenePath = "Assets/Scenes/CozyDemo.unity";
        const string OutDir = "Builds/WebGL";

        [MenuItem("Interior Demo/Build WebGL")]
        public static void Build()
        {
            PlayerSettings.companyName = "Agni Dynamics";
            PlayerSettings.productName = "Cozy Corner";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.runInBackground = true;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:Cozy";

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[DEMO] webgl " + s.result + " bytes=" + s.totalSize +
                      " errors=" + s.totalErrors + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
