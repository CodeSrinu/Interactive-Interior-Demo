using System;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Keeps the wall finishes of a baked RoomShell in a scene. A renderer's shader user value is not saved with the scene, so this
    /// component stores the finish names and sets them again whenever it is enabled, in the editor and in Play mode. Import Layout JSON adds
    /// it; the RoomBuilder sets finishes on its own and does not need it.</summary>
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Shell Finishes")]
    public sealed class ShellFinishes : MonoBehaviour
    {
        /// <summary>The shell whose walls are set; the RoomShell on this object when empty.</summary>
        public RoomShell shell;
        /// <summary>Finish of every wall segment (one of BuilderSettings.WallFinishes).</summary>
        public string wall = "Paint";
        /// <summary>Per-segment overrides by segment index; an empty entry uses wall.</summary>
        public string[] walls = new string[0];

        void OnEnable() => Apply();

        /// <summary>Sets the finish of every wall segment and turns the dado rails on where the finish has one.</summary>
        public void Apply()
        {
            var s = shell != null ? shell : GetComponent<RoomShell>();
            if (s == null) return;
            for (int i = 0; i < s.Segments.Count; i++)
                ApplyTo(s.Segments[i], i < walls.Length && !string.IsNullOrEmpty(walls[i]) ? walls[i] : wall);
        }

        /// <summary>Sets one segment's finish: the user value on its wall renderers and the dado rails on or off. Unknown names give Paint.</summary>
        public static void ApplyTo(WallSegment segment, string finish)
        {
            uint idx = (uint)Mathf.Max(0, Array.IndexOf(BuilderSettings.WallFinishes, finish));
            foreach (var r in segment.pieces) if (r is MeshRenderer mr) mr.SetShaderUserValue(idx);
            bool dado = Array.IndexOf(BuilderSettings.DadoFinishes, finish) >= 0;
            foreach (var r in segment.dado) if (r != null) r.enabled = dado;
        }
    }
}
