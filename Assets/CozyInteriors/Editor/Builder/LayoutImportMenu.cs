using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CozyInteriors.Editor
{
    /// <summary>Tools > Cozy Interiors > Import Layout JSON: places a saved layout as prefab instances in the open scene, one Undo step, so a
    /// room furnished in Play mode can be kept as a scene.</summary>
    public static class LayoutImportMenu
    {
        /// <summary>Menu: asks for a layout file and imports it into the open scene.</summary>
        [MenuItem("Tools/Cozy Interiors/Import Layout JSON")]
        public static void ImportMenu()
        {
            var shell = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<RoomShell>() : null;
            if (shell == null) shell = Object.FindFirstObjectByType<RoomShell>();
            if (shell == null) { Debug.LogWarning("Import Layout JSON needs a baked RoomShell in the open scene."); return; }
            var catalog = FindCatalog();
            if (catalog == null) { Debug.LogWarning("Import Layout JSON found no CozyCatalog asset in the project."); return; }
            var path = EditorUtility.OpenFilePanel("Import Layout JSON", Application.persistentDataPath, "json");
            if (string.IsNullOrEmpty(path)) return;
            var root = Import(File.ReadAllText(path), shell, catalog, Path.GetFileNameWithoutExtension(path), out _);
            if (root != null) Selection.activeGameObject = root;
        }

        /// <summary>The first CozyCatalog asset in the project, by path.</summary>
        public static CozyCatalog FindCatalog()
        {
            var guids = AssetDatabase.FindAssets("t:CozyCatalog");
            System.Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<CozyCatalog>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        /// <summary>Places the layout's items under a new root next to the shell, as one Undo step; returns the root, or null when the layout
        /// could not be read (the reason is in result.error). The wall finishes go on the shell as a ShellFinishes component; the floor finish and the
        /// theme are not imported.</summary>
        public static GameObject Import(string json, RoomShell shell, CozyCatalog catalog, string name, out LoadResult result)
        {
            if (!shell.IsBaked || shell.IsStale())
            {
                result = new LoadResult { error = shell.IsBaked ? RoomBuilder.Stale : RoomBuilder.NotBaked };
                Debug.LogWarning(result.error);
                return null;
            }
            var items = new List<PlacedItem>();
            result = RoomBuilder.Resolve(json, catalog, shell, items);
            if (!result.Ok) { Debug.LogWarning("Import Layout JSON: " + result.error); return null; }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            var root = new GameObject("CI_Layout_" + name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, shell.gameObject.scene);
            foreach (var it in items)
            {
                if (it.entry.prefab == null) continue;
                var go = PrefabUtility.IsPartOfPrefabAsset(it.entry.prefab)
                    ? (GameObject)PrefabUtility.InstantiatePrefab(it.entry.prefab, root.scene)
                    : Object.Instantiate(it.entry.prefab);
                go.name = it.entry.id;
                go.transform.SetParent(root.transform, false);
                var rp = Placement.RoomPose(it);
                go.transform.SetPositionAndRotation(shell.RoomToWorld(rp.position), shell.RoomRotation * rp.rotation);
            }
            // wall finishes go on the shell through a ShellFinishes component, because the renderer user value is not saved in a scene
            var fin = shell.GetComponent<ShellFinishes>();
            if (fin == null) fin = Undo.AddComponent<ShellFinishes>(shell.gameObject);
            else Undo.RecordObject(fin, "Import Layout JSON");
            fin.shell = shell;
            fin.wall = string.IsNullOrEmpty(result.layout.wall) ? "Paint" : result.layout.wall;
            fin.walls = new string[shell.Segments.Count];
            foreach (var w in result.layout.walls) if (w.segment >= 0 && w.segment < fin.walls.Length) fin.walls[w.segment] = w.finish;
            foreach (var seg in shell.Segments) foreach (var r in seg.dado) if (r != null) Undo.RecordObject(r, "Import Layout JSON");
            fin.Apply();
            Undo.RegisterCreatedObjectUndo(root, "Import Layout JSON"); // after the children exist, so redo brings them back too
            Undo.CollapseUndoOperations(group);
            foreach (var s in result.skipped) Debug.LogWarning("Import Layout JSON skipped: " + s);
            foreach (var s in result.clamped) Debug.LogWarning("Import Layout JSON corrected: " + s);
            foreach (var s in result.invalid) Debug.LogWarning("Import Layout JSON placed against the rules: " + s);
            Debug.Log($"Import Layout JSON: placed {root.transform.childCount} items under {root.name}.", root);
            return root;
        }
    }
}
