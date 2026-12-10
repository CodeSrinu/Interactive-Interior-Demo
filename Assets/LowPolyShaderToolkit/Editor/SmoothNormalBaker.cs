using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LowPolyToolkit
{
    /// <summary>Bakes position-averaged normals into UV3 so outlines stay closed on hard-edged low poly meshes. Overwrites UV channel 3.</summary>
    public static class SmoothNormalBaker
    {
        const string MenuPath = "Tools/Low Poly Toolkit/Bake Outline Normals (Selected)"; // bakes into the mesh copy; overwrites UV channel 3

        public static Mesh BakeToUV3(Mesh source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!source.isReadable) throw new InvalidOperationException($"Mesh '{source.name}' is not readable; enable Read/Write in its import settings.");

            var mesh = Object.Instantiate(source);
            const string suffix = "_Outline";
            mesh.name = (source.name.EndsWith(suffix, StringComparison.Ordinal) ? source.name.Substring(0, source.name.Length - suffix.Length) : source.name) + suffix;

            var vertices = mesh.vertices;
            var normals = mesh.normals;
            if (normals.Length != vertices.Length) // no normals (procedural / import Normals = None)
            {
                mesh.RecalculateNormals();
                normals = mesh.normals;
            }
            var sums = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 10000f);
                sums.TryGetValue(key, out var sum);
                sums[key] = sum + normals[i];
            }

            var smooth = new List<Vector3>(vertices.Length);
            for (int i = 0; i < vertices.Length; i++)
                smooth.Add(sums[Vector3Int.RoundToInt(vertices[i] * 10000f)].normalized);
            mesh.SetUVs(3, smooth);
            return mesh;
        }

        /// <summary>Outline materials read UV3 only with Baked Normals on. Swaps each outline material of the renderer that has it off for a copy ("_Baked") with it on.</summary>
        static void EnableBakedNormals(Renderer renderer)
        {
            if (renderer == null) return;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var m = materials[i];
                if (m == null || m.shader == null || m.shader.name != "LowPolyToolkit/Outline" || m.IsKeywordEnabled("_LPT_BAKED_NORMAL")) continue;
                var path = AssetDatabase.GetAssetPath(m);
                if (string.IsNullOrEmpty(path)) continue;
                var copyPath = path.Substring(0, path.Length - ".mat".Length) + "_Baked.mat";
                var copy = AssetDatabase.LoadAssetAtPath<Material>(copyPath);
                if (copy == null)
                {
                    copy = new Material(m);
                    copy.SetFloat("_BakedNormal", 1f);
                    copy.EnableKeyword("_LPT_BAKED_NORMAL");
                    AssetDatabase.CreateAsset(copy, copyPath);
                }
                materials[i] = copy;
            }
            Undo.RecordObject(renderer, "Bake Outline Normals");
            renderer.sharedMaterials = materials;
        }

        [MenuItem(MenuPath, true)]
        static bool BakeSelectedValidate()
        {
            foreach (var go in Selection.gameObjects)
                if (go.GetComponent<MeshFilter>() != null) return true;
            return false;
        }

        [MenuItem(MenuPath)]
        static void BakeSelected()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Bake Outline Normals");
            int group = Undo.GetCurrentGroup();
            var bakedBySource = new Dictionary<Mesh, Mesh>();
            foreach (var go in Selection.gameObjects)
            {
                var filter = go.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                try
                {
                    var source = filter.sharedMesh;
                    if (!bakedBySource.TryGetValue(source, out var baked))
                    {
                        baked = BakeToUV3(source);
                        var sourcePath = AssetDatabase.GetAssetPath(source);
                        var builtIn = string.IsNullOrEmpty(sourcePath) || sourcePath.StartsWith("Library/") || sourcePath.StartsWith("Packages/");
                        var dir = builtIn ? "Assets" : System.IO.Path.GetDirectoryName(sourcePath).Replace('\\', '/');
                        var path = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{baked.name}.asset");
                        try { AssetDatabase.CreateAsset(baked, path); }
                        catch { Object.DestroyImmediate(baked); throw; }
                        bakedBySource[source] = baked;
                    }

                    Undo.RecordObject(filter, "Bake Outline Normals");
                    filter.sharedMesh = baked;
                    EnableBakedNormals(go.GetComponent<Renderer>());
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Low Poly Toolkit] Can't bake outline normals for '{go.name}': {e.Message} (for imported models, enable Read/Write in the model import settings)", go);
                }
            }
            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();
        }
    }
}
