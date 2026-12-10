using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>Renders the demo scene to PNG files so the build can be checked without opening the editor.</summary>
    public static class DemoShots
    {
        const string ScenePath = "Assets/Scenes/CozyDemo.unity";
        const int Width = 1400, Height = 788;

        [MenuItem("Interior Demo/Render Shots")]
        public static void Render()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Tools/Shots");

            // day look: lamps off, shades read as unlit
            Shader.SetGlobalFloat("_CI_LampLevel", 0f);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type != LightType.Directional) l.enabled = false;

            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.Log("[DEMO] no camera"); return; }

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();

            Shot(cam, rt, "01_entry", new Vector3(3.5f, 1.62f, 7.2f), new Vector3(3.4f, 1.1f, 1.4f));
            Shot(cam, rt, "02_living", new Vector3(1.15f, 1.62f, 6.6f), new Vector3(4.1f, 0.9f, 2.5f));
            Shot(cam, rt, "03_seating", new Vector3(1.05f, 1.5f, 2.5f), new Vector3(4.7f, 0.9f, 4.5f));
            Shot(cam, rt, "04_fireplace", new Vector3(2.9f, 1.45f, 4.3f), new Vector3(5.7f, 1.0f, 5.3f));
            Shot(cam, rt, "05_arch", new Vector3(4.75f, 1.62f, 2.75f), new Vector3(8.4f, 1.1f, 3.5f));
            Shot(cam, rt, "06_bedroom", new Vector3(6.55f, 1.62f, 2.8f), new Vector3(8.3f, 1.0f, 6.4f));
            Shot(cam, rt, "07_bedwide", new Vector3(6.55f, 1.55f, 3.9f), new Vector3(8.5f, 0.95f, 6.8f));
            Shot(cam, rt, "08_lookback", new Vector3(2.6f, 1.62f, 2.0f), new Vector3(4.2f, 1.2f, 7.8f));

            Object.DestroyImmediate(rt);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[DEMO] shots done");
        }

        static void Shot(Camera cam, RenderTexture rt, string name, Vector3 pos, Vector3 look)
        {
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
            cam.targetTexture = rt;
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;

            var bytes = tex.EncodeToPNG();
            File.WriteAllBytes("Tools/Shots/" + name + ".png", bytes);

            // average brightness, so a black frame is obvious in the log
            var px = tex.GetPixels32();
            double sum = 0;
            for (int i = 0; i < px.Length; i += 37) sum += (px[i].r + px[i].g + px[i].b) / 3.0;
            double mean = sum / Mathf.CeilToInt(px.Length / 37f);
            Debug.Log($"[DEMO] shot {name} mean={mean:0.0} bytes={bytes.Length}");

            Object.DestroyImmediate(tex);
        }
    }
}
