using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InteriorDemo.EditorTools
{
    /// <summary>
    /// Turns the raw downloads in Assets/Imported into URP materials and mount-ready prefabs, then
    /// patches the saved scene: desk fan out, ceiling fan in, vintage rugs and the dried vase added to
    /// their swap panels, and every light and fan switched off. Safe to run more than once.
    /// </summary>
    public static class DownloadedAssets
    {
        const string Root = "Assets/Imported";
        const string MatDir = Root + "/Materials";
        const string PrefabDir = Root + "/Prefabs";
        const string ScenePath = "Assets/Scenes/CozyDemo.unity";

        static void L(string s) => Debug.Log("[DL] " + s);

        [MenuItem("Interior Demo/Import Downloaded Assets", priority = 20)]
        public static void ImportMenu() => ImportAll(false);

        [MenuItem("Interior Demo/Rebuild Imported Prefabs", priority = 21)]
        public static void RebuildMenu()
        {
            AssetDatabase.DeleteAsset(PrefabDir);
            AssetDatabase.Refresh();
            ImportAll(true);
        }

        [MenuItem("Interior Demo/Apply Downloads To Scene", priority = 22)]
        public static void ApplyMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyAll();
        }

        /// <summary>Batch entry point: import, open the saved scene, patch and save.</summary>
        public static void ApplyAll()
        {
            ImportAll(false);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            PatchScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            L("scene saved");
        }

        // ------------------------------------------------------------------ import

        public static void ImportAll(bool force)
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();

            var classic = FanMaterial("M_Fan_Classic",
                Root + "/CeilingFans/Classic/Textures/diffuse.jpg",
                Root + "/CeilingFans/Classic/Textures/normal.jpg",
                Root + "/CeilingFans/Classic/Textures/ao.jpg",
                Color.white, 0.12f, 0.38f);

            var orbit = FanMaterial("M_Fan_Orbit",
                Root + "/CeilingFans/Orbit/Textures/ceilingfan1_BaseColor.jpg",
                null,
                Root + "/CeilingFans/Orbit/Textures/ceilingfan1_AmbientOcclusion.jpg",
                Color.white, 0.12f, 0.42f);

            // The Spanish download ships without textures, so it gets a dark bronze finish.
            var spanish = FanMaterial("M_Fan_Spanish", null, null, null,
                new Color(0.16f, 0.13f, 0.11f), 0.65f, 0.45f);

            var rugMat = FanMaterial("M_VintageRug",
                Root + "/Rugs/Textures/Vintage_Rugs.png", null, null,
                Color.white, 0f, 0.15f);

            MakeFan("Fan_Classic", Root + "/CeilingFans/Classic/ceiling_fan.fbx", classic, 1.36f, force);
            MakeFan("Fan_Orbit", Root + "/CeilingFans/Orbit/CeilingFan.fbx", orbit, 1.30f, force);
            MakeFan("Fan_Spanish", Root + "/CeilingFans/Spanish/BlackSpanishCeilingFan.fbx", spanish, 1.32f, force);

            MakeRug("Rug_Vintage_01", "Vintage Rugs_001", rugMat, force);
            MakeRug("Rug_Vintage_02", "Vintage Rugs_008", rugMat, force);
            MakeRug("Rug_Vintage_03", "Vintage Rugs_013", rugMat, force);

            AssetDatabase.SaveAssets();
            L("import complete");
        }

        static Material FanMaterial(string name, string baseTex, string normalTex, string aoTex,
            Color tint, float metallic, float smoothness)
        {
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            if (baseTex != null) mat.SetTexture("_BaseMap", Tex(baseTex, false));
            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", Tex(normalTex, true));
                mat.EnableKeyword("_NORMALMAP");
            }
            if (aoTex != null) mat.SetTexture("_OcclusionMap", Tex(aoTex, false));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D Tex(string path, bool normal)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (ti.textureType != want) { ti.textureType = want; dirty = true; }
                if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) L("missing texture " + path);
            return tex;
        }

        // ------------------------------------------------------------------ prefabs

        static GameObject MakeFan(string name, string modelPath, Material mat, float diameter, bool force)
        {
            string path = PrefabDir + "/" + name + ".prefab";
            if (!force && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { L("missing model " + modelPath); return null; }

            var clone = (GameObject)Object.Instantiate(model);
            var root = new GameObject(name);
            clone.transform.SetParent(root.transform, false);

            StripLights(clone);

            var b = Bounds(clone);
            L(name + " raw size " + b.size.ToString("F2"));

            // Some FBX exporters lay the fan on its side; make the thin axis vertical.
            var s = b.size;
            if (s.y > Mathf.Max(s.x, s.z) * 0.9f)
            {
                clone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                b = Bounds(clone);
                s = b.size;
            }

            float horizontal = Mathf.Max(s.x, s.z);
            if (horizontal > 0.0001f)
            {
                float fit = diameter / horizontal;
                clone.transform.localScale *= fit;
            }

            b = Bounds(clone);
            clone.transform.localPosition -= new Vector3(b.center.x, b.max.y, b.center.z);
            b = Bounds(clone);

            Paint(clone, mat);

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -Mathf.Max(0.25f, b.size.y * 0.5f + 0.12f), 0f);
            box.size = new Vector3(diameter * 0.85f, Mathf.Max(0.5f, b.size.y + 0.24f), diameter * 0.85f);

            var asset = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            L("prefab " + path + " size " + b.size.ToString("F2"));
            return asset;
        }

        static GameObject MakeRug(string name, string meshName, Material mat, bool force)
        {
            string path = PrefabDir + "/" + name + ".prefab";
            if (!force && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Rugs/VintageRugs.fbx");
            if (model == null) { L("missing rug model"); return null; }

            var clone = (GameObject)Object.Instantiate(model);
            var target = FindDeep(clone.transform, meshName);
            if (target == null)
            {
                L("missing rug mesh " + meshName);
                Object.DestroyImmediate(clone);
                return null;
            }

            var root = new GameObject(name);
            target.SetParent(root.transform, true);
            Object.DestroyImmediate(clone);

            Paint(target.gameObject, mat);

            var b = Bounds(target.gameObject);
            target.position -= new Vector3(b.center.x, b.min.y, b.center.z);

            var asset = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            L("prefab " + path + " size " + b.size.ToString("F2"));
            return asset;
        }

        static void StripLights(GameObject go)
        {
            foreach (var l in go.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        }

        static void Paint(GameObject go, Material mat)
        {
            if (mat == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var hit = FindDeep(t.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }

        // ------------------------------------------------------------------- scene

        static void PatchScene()
        {
            var toggles = Object.FindObjectsByType<ToggleAction>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // 1. The desk fan is replaced by the ceiling fan.
            ToggleAction deskFan = null, oldCeiling = null;
            foreach (var t in toggles)
            {
                if (t.title == "Desk fan") deskFan = t;
                else if (t.title == "Ceiling light") oldCeiling = t;
            }
            if (deskFan != null)
            {
                L("removing " + deskFan.gameObject.name);
                Object.DestroyImmediate(deskFan.gameObject);
            }

            // 2. Ceiling point: light fitting or a fan, powered by the same panel and wall switch.
            if (oldCeiling != null && Object.FindObjectsByType<CeilingFixtureAction>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0)
                ReplaceCeiling(oldCeiling);

            // 3. Extra rug styles.
            var rugChoices = new (string label, string prefab)[]
            {
                ("Vintage 1", PrefabDir + "/Rug_Vintage_01.prefab"),
                ("Vintage 2", PrefabDir + "/Rug_Vintage_02.prefab"),
                ("Vintage 3", PrefabDir + "/Rug_Vintage_03.prefab"),
            };
            var iconDir = "Assets/CozyInteriors/Icons/Decor/";
            foreach (var s in Object.FindObjectsByType<SwapAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s.title == "Rug")
                {
                    var list = new List<PrefabChoice>(s.choices);
                    foreach (var c in rugChoices)
                    {
                        if (list.Exists(x => x != null && x.label == c.label)) continue;
                        list.Add(new PrefabChoice
                        {
                            label = c.label,
                            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(c.prefab),
                            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconDir + "CI_Decor_Rug_LargeRect.png"),
                        });
                    }
                    s.choices = list.ToArray();
                    EditorUtility.SetDirty(s);
                    L("rug choices " + s.choices.Length);
                }
            }

            // 4. The dried-flower vase becomes a plant option too (it stays on the sideboard as well).
            foreach (var s in Object.FindObjectsByType<SwapAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s.title != "BedroomPlant" && s.title != "LivingPlant" && s.title != "WindowPlant") continue;
                var list = new List<PrefabChoice>(s.choices);
                if (list.Exists(x => x != null && x.label == "Dried vase")) continue;
                list.Add(new PrefabChoice
                {
                    label = "Dried vase",
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyInteriors/Prefabs/Decor/CI_Decor_Vase_DriedFlowers.prefab"),
                    icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconDir + "CI_Decor_Vase_DriedFlowers.png"),
                });
                s.choices = list.ToArray();
                EditorUtility.SetDirty(s);
                L("plant choices " + s.title + " " + s.choices.Length);
            }

            // 5. Every device starts off.
            foreach (var t in Object.FindObjectsByType<ToggleAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                t.on = false;
                foreach (var l in t.lights) if (l != null) l.enabled = false;
                EditorUtility.SetDirty(t);
            }
            foreach (var f in Object.FindObjectsByType<CeilingFixtureAction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                f.on = false;
                foreach (var l in f.lights) if (l != null) l.enabled = false;
                EditorUtility.SetDirty(f);
            }
            foreach (var lamp in Object.FindObjectsByType<CozyInteriors.LampLight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (lamp.Point != null) lamp.Point.enabled = false;
                if (lamp.Spot != null) lamp.Spot.enabled = false;
                EditorUtility.SetDirty(lamp);
            }

            AssetDatabase.SaveAssets();
            L("scene patched");
        }

        static void ReplaceCeiling(ToggleAction old)
        {
            var lightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyInteriors/Prefabs/Decor/CI_Decor_CeilingLight_ThreeArm.prefab");
            var classic = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Fan_Classic.prefab");
            var orbit = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Fan_Orbit.prefab");
            var spanish = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Fan_Spanish.prefab");
            if (lightPrefab == null || classic == null || orbit == null || spanish == null)
            {
                L("ceiling not replaced, a prefab is missing");
                return;
            }

            var holder = old.transform;
            var downlights = new List<Light>();
            for (int i = holder.childCount - 1; i >= 0; i--)
            {
                var child = holder.GetChild(i);
                if (!child.name.StartsWith("Downlight")) continue;
                var light = child.GetComponent<Light>();
                if (light != null) downlights.Add(light);
            }
            downlights.Reverse();

            var root = new GameObject("Ceiling fixture");
            root.transform.SetParent(holder.parent, false);
            root.transform.localPosition = holder.localPosition;
            root.transform.localRotation = holder.localRotation;
            root.transform.localScale = Vector3.one;

            foreach (var l in downlights) l.transform.SetParent(root.transform, true);

            var action = root.AddComponent<CeilingFixtureAction>();
            action.title = "Ceiling fixture";
            action.styles = new[]
            {
                new PrefabChoice { label = "Three-arm light", prefab = lightPrefab },
                new PrefabChoice { label = "Classic fan", prefab = classic },
                new PrefabChoice { label = "Orbit fan", prefab = orbit },
                new PrefabChoice { label = "Spanish fan", prefab = spanish },
            };
            action.fanStyles = new[] { false, true, true, true };
            action.current = 1;
            action.on = false;
            action.lights = downlights.ToArray();

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(classic, root.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -0.42f, 0f);
            box.size = new Vector3(1.25f, 0.55f, 1.25f);

            foreach (var proxy in Object.FindObjectsByType<ActionProxy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (proxy.action == old) proxy.action = action;

            Object.DestroyImmediate(old.gameObject);
            L("ceiling fixture replaced");
        }
    }
}
