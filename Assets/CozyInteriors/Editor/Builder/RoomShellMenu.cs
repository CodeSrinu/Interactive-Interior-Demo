using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CozyInteriors.Editor
{
    /// <summary>Tools > Cozy Interiors > Bake Room Shell and Validate Room Shell, for the selected shells or, with nothing selected, every
    /// RoomShell in the open scenes.</summary>
    public static class RoomShellMenu
    {
        static List<RoomShell> Targets()
        {
            var list = new List<RoomShell>();
            foreach (var go in Selection.gameObjects)
            {
                var s = go.GetComponentInParent<RoomShell>();
                if (s != null && !list.Contains(s)) list.Add(s);
            }
            if (list.Count == 0) list.AddRange(Object.FindObjectsByType<RoomShell>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID));
            if (list.Count == 0) Debug.LogWarning("No RoomShell selected or in the open scenes. Add a Room Shell component to the root of the shell pieces.");
            return list;
        }

        /// <summary>Menu: bakes the selected shells, or every shell in the open scenes.</summary>
        [MenuItem("Tools/Cozy Interiors/Bake Room Shell")]
        public static void BakeMenu()
        {
            foreach (var s in Targets()) Bake(s);
        }

        /// <summary>Bakes one shell as one Undo step and logs what it found and any problems.</summary>
        public static void Bake(RoomShell s)
        {
            Undo.RecordObject(s, "Bake Room Shell");
            s.Bake();
            EditorUtility.SetDirty(s);
            int openings = 0;
            foreach (var seg in s.Segments) openings += seg.openings.Length;
            Debug.Log($"{s.name}: baked {s.FloorCells.Count} floor cells, {s.Segments.Count} walls, {openings} openings, ceiling at {s.CeilingHeight:0.###} m.", s);
            foreach (var p in s.Validate()) Debug.LogWarning($"{s.name}: {p}", s);
        }

        /// <summary>Menu: logs the problems of the selected shells, or of every shell in the open scenes.</summary>
        [MenuItem("Tools/Cozy Interiors/Validate Room Shell")]
        public static void ValidateMenu()
        {
            foreach (var s in Targets())
            {
                var problems = s.Validate();
                if (problems.Count == 0) Debug.Log($"{s.name}: no problems found.", s);
                foreach (var p in problems) Debug.LogWarning($"{s.name}: {p}", s);
            }
        }
    }
}
