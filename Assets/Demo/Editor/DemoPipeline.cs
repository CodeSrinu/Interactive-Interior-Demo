using UnityEditor;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>One batch entry point: rebuild the scene, render reference shots, build desktop and web players.</summary>
    public static class DemoPipeline
    {
        [MenuItem("Interior Demo/Build Everything")]
        public static void BuildAll()
        {
            Debug.Log("[DEMO] pipeline: scene");
            DemoBuild.Rebuild();
            Debug.Log("[DEMO] pipeline: shots");
            DemoShots.Render();
            Debug.Log("[DEMO] pipeline: windows");
            DemoBuildWin.Build();
            Debug.Log("[DEMO] pipeline: webgl");
            DemoBuildWeb.Build();
            Debug.Log("[DEMO] pipeline: done");
        }
    }
}
