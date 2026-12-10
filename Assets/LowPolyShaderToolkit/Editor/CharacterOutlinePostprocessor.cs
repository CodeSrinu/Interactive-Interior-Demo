using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>The outline shader reads UV3 as a baked smooth normal and falls back to the vertex normal when UV3 is zero. A mesh with no UV3 at all leaves
    /// that input unbound on some graphics APIs (Metal), the hull then moves in one fixed direction instead of growing outward. This postprocessor gives a
    /// character FBX an all-zero UV3 channel, so the shader takes the skinned vertex normal and the hull follows the animation. It runs on models whose
    /// importer User Data contains <see cref="Marker"/>, which the shipped characters carry.</summary>
    public sealed class CharacterOutlinePostprocessor : AssetPostprocessor
    {
        public const string Marker = "lpt-skinned-outline";

        void OnPostprocessModel(GameObject root)
        {
            if (assetImporter == null || assetImporter.userData == null || !assetImporter.userData.Contains(Marker)) return;
            var meshes = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh)
                .Concat(root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)).Where(m => m != null).Distinct();
            foreach (var mesh in meshes)
                if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3))
                    mesh.SetUVs(3, new Vector3[mesh.vertexCount]);
        }
    }
}
