using System.Text;
using UnityEditor;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>Headless inspection helpers: prints prefab conventions so the builder uses real numbers.</summary>
    public static class DemoDiag
    {
        static void Log(string s) => Debug.Log("[DEMO] " + s);

        const string Shell = "Assets/CozyInteriors/Prefabs/Shell/";
        const string Rooms = "Assets/CozyInteriors/Prefabs/Rooms/";

        public static void RunAll()
        {
            Log("=== BEGIN DIAG ===");
            Materials();
            ShellPieces();
            RoomPrefabs();
            Furniture();
            Log("=== END DIAG ===");
        }

        public static void ShellPieces()
        {
            string[] ids =
            {
                "CI_Shell_Wall_2m", "CI_Shell_Wall_1m", "CI_Shell_Wall_0p5m", "CI_Shell_Corner_Inner",
                "CI_Shell_Wall_Window_2m", "CI_Shell_Window_Sash", "CI_Shell_Window_Casement", "CI_Shell_Window_RoundTop",
                "CI_Shell_Wall_Door_1m", "CI_Shell_Door_Panel", "CI_Shell_Door_Plank", "CI_Shell_Door_Barn",
                "CI_Shell_HalfWall_2m", "CI_Shell_HalfWall_1m", "CI_Shell_Floor_Planks_2m", "CI_Shell_Ceiling_Flat_2m",
                "CI_Shell_Trim_Crown_2m", "CI_Shell_Trim_Dado_2m", "CI_Shell_Wall_Arch_1p5m", "CI_Shell_Threshold"
            };
            foreach (var id in ids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Shell + id + ".prefab");
                if (asset == null) { Log($"MISSING {id}"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                var r = go.GetComponentInChildren<Renderer>();
                var b = r != null ? r.bounds : new Bounds(go.transform.position, Vector3.zero);
                var sb = new StringBuilder();
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t != go.transform)
                        sb.Append($" | child {t.name} lp={V(t.localPosition)} le={V(t.localEulerAngles)}");
                }
                Log($"PIECE {id} rootPos={V(go.transform.position)} worldSize={V(b.size)} worldCenter={V(b.center)} children=[{go.transform.childCount}]{sb}");
                Object.DestroyImmediate(go);
            }
        }

        public static void RoomPrefabs()
        {
            foreach (var id in new[] { "CI_Room_Living", "CI_Room_Bedroom" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + id + ".prefab");
                if (asset == null) { Log($"MISSING {id}"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                Vector3 min = Vector3.one * 999, max = Vector3.one * -999;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    min = Vector3.Min(min, r.bounds.min);
                    max = Vector3.Max(max, r.bounds.max);
                }
                Log($"ROOM {id} rootPos={V(go.transform.position)} bounds min={V(min)} max={V(max)} size={V(max - min)}");
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("CI_Shell") && t.parent == go.transform)
                        Log($"  PART {t.name} p={V(t.localPosition)} e={V(t.localEulerAngles)}");
                }
                Object.DestroyImmediate(go);
            }
        }

        public static void Furniture()
        {
            string[] ids =
            {
                "Living/CI_Living_Sofa_ThreeSeat", "Living/CI_Living_CoffeeTable", "Living/CI_Living_Armchair_Wingback",
                "Living/CI_Living_Fireplace_Mantel", "Living/CI_Living_Sideboard", "Living/CI_Living_Lamp_Floor",
                "Living/CI_Living_Lamp_Table", "Living/CI_Living_Rug_LargeRect",
                "Bedroom/CI_Bedroom_Bed_Double", "Bedroom/CI_Bedroom_Wardrobe_Double", "Bedroom/CI_Bedroom_BedsideTable_Drawer",
                "Bedroom/CI_Bedroom_Lamp_Bedside", "Decor/CI_Decor_Rug_LargeRect", "Decor/CI_Decor_Curtain_Long",
                "Decor/CI_Decor_CeilingLight_ThreeArm", "Decor/CI_Decor_Plant_Monstera", "Decor/CI_Decor_Frame_Medium",
                "Office/CI_Office_DeskFan"
            };
            foreach (var id in ids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyInteriors/Prefabs/" + id + ".prefab");
                if (asset == null) { Log($"MISSING {id}"); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                var b = new Bounds(go.transform.position, Vector3.zero);
                bool first = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                var sb = new StringBuilder();
                foreach (var l in go.GetComponentsInChildren<Light>(true))
                    sb.Append($" | light {l.name} type={l.type} range={l.range} inten={l.intensity} on={l.enabled}");
                var comps = new StringBuilder();
                foreach (var c in go.GetComponentsInChildren<Component>(true))
                    if (!(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer) && !(c is Collider) && c != null)
                        comps.Append($" {c.GetType().Name}");
                Log($"PROP {id} pivot={V(go.transform.position)} size={V(b.size)} min={V(b.min)} max={V(b.max)} comps=[{comps}]{sb}");
                Object.DestroyImmediate(go);
            }
        }

        public static void Materials()
        {
            foreach (var p in new[]
                     {
                         "Assets/CozyInteriors/Materials/CI_M_Soft.mat", "Assets/CozyInteriors/Materials/CI_M_Emissive.mat",
                         "Assets/CozyInteriors/Materials/CI_M_Glass.mat", "Assets/CozyInteriors/Materials/CI_M_Soft_TwoSided.mat"
                     })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                Log($"MAT {p} shader={m?.shader?.name} valid={(m != null && m.shader != null && m.shader.isSupported)}");
            }
            var def = Resources.Load<ScriptableObject>("CI_Defaults");
            Log($"DEFAULTS found={def != null} type={def?.GetType().Name}");
            foreach (var id in new[] { "CI_Theme_Honey", "CI_Light_Day", "CI_Light_Evening", "CI_Light_Night", "CI_Volume_Day" })
            {
                var o = AssetDatabase.LoadAssetAtPath<Object>("Assets/CozyInteriors/Themes/" + id + ".asset")
                        ?? AssetDatabase.LoadAssetAtPath<Object>("Assets/CozyInteriors/Lighting/" + id + ".asset");
                Log($"ASSET {id} found={o != null} type={o?.GetType().Name}");
            }
            var cat = AssetDatabase.LoadAssetAtPath<Object>("Assets/CozyInteriors/Catalog/CI_Catalog.asset");
            Log($"CATALOG found={cat != null} type={cat?.GetType().Name}");
        }

        static string V(Vector3 v) => $"({v.x:0.###},{v.y:0.###},{v.z:0.###})";
    }
}
