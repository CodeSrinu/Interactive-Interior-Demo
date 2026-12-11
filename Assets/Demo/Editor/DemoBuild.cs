using System.Collections.Generic;
using CozyInteriors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace InteriorDemo.EditorTools
{
    /// <summary>Builds the whole demo scene from the Cozy Interiors kit: shell, lighting, props and interactions.</summary>
    public static class DemoBuild
    {
        const string ShellDir = "Assets/CozyInteriors/Prefabs/Shell/";
        const string PropDir = "Assets/CozyInteriors/Prefabs/";
        const string IconDir = "Assets/CozyInteriors/Icons/";
        const string ScenePath = "Assets/Scenes/CozyDemo.unity";

        const float W = 10f, D = 8f, DivX = 6f, Half = 0.075f;

        static readonly string[] FloorFinishes = { "Planks", "Herringbone", "SquareTile", "HexTile", "Terrazzo", "Carpet" };
        static readonly string[] WallFinishes = { "Paint", "PaintDado", "Stripes", "Dots", "TileLower", "Brick" };

        static Transform floorGroup;
        static ToggleAction lightSwitch;
        static CozyInteriors.CozyTheme[] themeSet;
        static Transform themeHost;

        static void L(string s) => Debug.Log("[DEMO] " + s);

        [MenuItem("Interior Demo/Rebuild Scene")]
        public static void Rebuild()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var room = new GameObject("Room").transform;
            var shell = room.gameObject.AddComponent<RoomShell>();
            var shellRoot = new GameObject("Shell").transform;
            shellRoot.SetParent(room, false);

            BuildFloors(shellRoot);
            BuildWalls(shellRoot);
            BuildCorners(shellRoot);
            shell.Bake();
            L("baked segments=" + shell.Segments.Count + " ceiling=" + shell.CeilingHeight);
            foreach (var p in shell.Validate()) L("SHELL NOTE: " + p);

            var finishes = room.gameObject.AddComponent<ShellFinishes>();
            finishes.shell = shell;
            finishes.wall = "Paint";

            var lighting = BuildLighting();
            var ui = BuildPlayer();
            BuildProps();
            BuildWindowFills(room);
            BuildInteractions(room, lighting);
            var floorAction = BuildSurfaces(room, finishes);
            if (ui != null) ui.Bind(lighting, floorAction);

            EditorSceneManager.MarkSceneDirty(scene);
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            L("saved " + ScenePath);
        }

        // ------------------------------------------------------------------- shell

        static GameObject Inst(string path, Transform parent, Vector3 pos, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { L("MISSING " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one;
            return go;
        }

        static GameObject Piece(Transform parent, string id, Vector3 pos, float yaw)
            => Inst(ShellDir + "CI_Shell_" + id + ".prefab", parent, pos, yaw);

        static GameObject Prop(string folder, string id, Transform parent, Vector3 pos, float yaw)
            => Inst(PropDir + folder + "/" + id + ".prefab", parent, pos, yaw);

        static void BuildFloors(Transform parent)
        {
            var floors = new GameObject("Floor").transform;
            floors.SetParent(parent, false);
            floorGroup = floors;
            var ceil = new GameObject("Ceiling").transform;
            ceil.SetParent(parent, false);

            for (int x = 0; x < (int)W; x += 2)
                for (int z = 0; z < (int)D; z += 2)
                {
                    Piece(floors, "Floor_Herringbone_2m", new Vector3(x, 0f, z), 0f);
                    Piece(ceil, "Ceiling_Flat_2m", new Vector3(x, ShellPieces.WallHeight, z), 0f);
                }
        }

        struct WSeg
        {
            public string id;
            public float len;
            public bool dado;
            public bool crown;

            public WSeg(string id, float len, bool dado = true, bool crown = true)
            {
                this.id = id; this.len = len; this.dado = dado; this.crown = crown;
            }
        }

        static void WallRun(Transform parent, Vector3 start, Vector3 dir, float yaw, WSeg[] segs)
        {
            var p = start;
            var back = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            foreach (var s in segs)
            {
                Piece(parent, s.id, p, yaw);
                if (s.len >= 1f)
                {
                    string size = s.len >= 2f ? "2m" : "1m";
                    if (s.crown) Piece(parent, "Trim_Crown_" + size, p + back * Half + Vector3.up * 2.6f, yaw);
                    if (s.dado) Piece(parent, "Trim_Dado_" + size, p + back * Half + Vector3.up * 0.9f, yaw);
                }
                p += dir * s.len;
            }
        }

        static void BuildWalls(Transform parent)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(parent, false);

            WallRun(walls, new Vector3(W, 0f, 0f), Vector3.left, 180f, new[]
            {
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_Window_2m", 2f),
                new WSeg("Wall_2m", 2f),
            });

            WallRun(walls, Vector3.zero, Vector3.forward, 270f, new[]
            {
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_Window_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
            });

            WallRun(walls, new Vector3(0f, 0f, D), Vector3.right, 0f, new[]
            {
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_1m", 1f),
                new WSeg("Wall_Door_1m", 1f, false),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
            });

            WallRun(walls, new Vector3(W, 0f, D), Vector3.back, 90f, new[]
            {
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_Window_2m", 2f),
                new WSeg("Wall_2m", 2f),
            });

            var div = new GameObject("Divider").transform;
            div.SetParent(walls, false);
            WallRun(div, new Vector3(DivX, 0f, D), Vector3.back, 90f, new[]
            {
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_2m", 2f),
                new WSeg("Wall_0p5m", 0.5f, false, false),
                new WSeg("Wall_Arch_1p5m", 1.5f, false),
                new WSeg("HalfWall_2m", 2f, false, false),
            });
        }

        static void BuildCorners(Transform parent)
        {
            var corners = new GameObject("Corners").transform;
            corners.SetParent(parent, false);
            Piece(corners, "Corner_Inner", new Vector3(-Half, 0f, -Half), 0f);
            Piece(corners, "Corner_Inner", new Vector3(W + Half, 0f, -Half), 270f);
            Piece(corners, "Corner_Inner", new Vector3(W + Half, 0f, D + Half), 180f);
            Piece(corners, "Corner_Inner", new Vector3(-Half, 0f, D + Half), 90f);
        }

        // ----------------------------------------------------------------- lighting

        static DemoLighting BuildLighting()
        {
            var go = new GameObject("Lighting");
            var dl = go.AddComponent<DemoLighting>();

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(go.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(38f, 70f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9411765f, 0.8392157f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.25f;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            var vol = new GameObject("Volume").AddComponent<Volume>();
            vol.transform.SetParent(go.transform, false);
            vol.isGlobal = true;
            vol.priority = 1f;

            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyInteriors/Lighting/CI_Sky.mat");
            dl.sun = sun;
            dl.volume = vol;
            dl.sky = sky;
            dl.shadeMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyInteriors/Materials/CI_M_Emissive.mat");
            dl.day = AssetDatabase.LoadAssetAtPath<LightPreset>("Assets/CozyInteriors/Lighting/CI_Light_Day.asset");
            dl.evening = AssetDatabase.LoadAssetAtPath<LightPreset>("Assets/CozyInteriors/Lighting/CI_Light_Evening.asset");
            dl.night = AssetDatabase.LoadAssetAtPath<LightPreset>("Assets/CozyInteriors/Lighting/CI_Light_Night.asset");

            var day = dl.day;
            if (day != null)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = day.ambientSky;
                RenderSettings.ambientEquatorColor = day.ambientEquator;
                RenderSettings.ambientGroundColor = day.ambientGround;
                if (sky != null)
                {
                    var inst = new Material(sky) { name = "CI_Sky_Scene" };
                    if (inst.HasProperty("_TopColor")) inst.SetColor("_TopColor", day.skyTop);
                    if (inst.HasProperty("_HorizonColor")) inst.SetColor("_HorizonColor", day.skyHorizon);
                    RenderSettings.skybox = inst;
                }
                if (day.volumeProfile != null) vol.sharedProfile = day.volumeProfile;
            }
            RenderSettings.fog = false;

            themeSet = new[]
            {
                AssetDatabase.LoadAssetAtPath<CozyInteriors.CozyTheme>("Assets/CozyInteriors/Themes/CI_Theme_Honey.asset"),
                AssetDatabase.LoadAssetAtPath<CozyInteriors.CozyTheme>("Assets/CozyInteriors/Themes/CI_Theme_Sage.asset"),
                AssetDatabase.LoadAssetAtPath<CozyInteriors.CozyTheme>("Assets/CozyInteriors/Themes/CI_Theme_Walnut.asset"),
                AssetDatabase.LoadAssetAtPath<CozyInteriors.CozyTheme>("Assets/CozyInteriors/Themes/CI_Theme_Linen.asset"),
            };
            var palettes = new List<LowPolyToolkit.LowPolyPalette>();
            foreach (var t in themeSet) if (t != null && t.palette != null) palettes.Add(t.palette);
            var tc = go.AddComponent<ThemeController>();
            tc.themes = palettes.ToArray();
            themeHost = go.transform;

            return dl;
        }

        // ------------------------------------------------------------------- player

        static DemoUI BuildPlayer()
        {
            var go = new GameObject("Player");
            go.layer = 2;
            go.transform.position = new Vector3(3.5f, 0.05f, 7.0f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.02f;

            var camGo = new GameObject("MainCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 63f;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(3.5f, 1.67f, 7.0f);
            camGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<DemoUI>();

            var rig = go.AddComponent<PlayerRig>();
            rig.cam = cam;
            rig.ui = ui;
            ui.rig = rig;
            return ui;
        }

        // -------------------------------------------------------------------- props

        static void BuildProps()
        {
            var props = new GameObject("Props").transform;

            Put("Decor", "CI_Decor_Doormat", new Vector3(3.5f, 0f, 7.6f), 0f, props);
            Put("Living", "CI_Living_Sideboard", new Vector3(1.65f, 0f, 7.684f), 0f, props);
            Put("Decor", "CI_Decor_Vase_DriedFlowers", new Vector3(2.42f, 0.85f, 7.7f), 0f, props);
            Put("Living", "CI_Living_MagazineRack", new Vector3(1.15f, 0f, 5.75f), 285f, props);
            Put("Living", "CI_Living_FloorCushion", new Vector3(0.95f, 0f, 3.6f), 40f, props);
            Put("Decor", "CI_Decor_Curtain_Long", new Vector3(3.0f, 2.32f, 0.11f), 180f, props);
            Put("Decor", "CI_Decor_Curtain_Long", new Vector3(0.11f, 2.32f, 3.0f), 270f, props);

            Put("Decor", "CI_Decor_Rug_LargeRect", new Vector3(8.0f, 0f, 2.6f), 0f, props);
            Put("Bedroom", "CI_Bedroom_BedsideTable_Drawer", new Vector3(9.02f, 0f, 7.72f), 0f, props);
            Put("Bedroom", "CI_Bedroom_Armchair_Reading", new Vector3(9.35f, 0f, 2.55f), 163f, props);
            Put("Bedroom", "CI_Bedroom_Mirror_Floor", new Vector3(6.33f, 0f, 4.45f), 270f, props);
            Put("Decor", "CI_Decor_Curtain_Long", new Vector3(9.89f, 2.32f, 3.0f), 90f, props);
            Put("Bedroom", "CI_Bedroom_Slippers", new Vector3(6.9f, 0f, 3.6f), 15f, props);
        }

        static void Put(string folder, string id, Vector3 pos, float yaw, Transform parent)
            => Prop(folder, id, parent, pos, yaw);

        // --------------------------------------------------------------- interactives

        static void BuildWindowFills(Transform room)
        {
            var root = new GameObject("Openings").transform;
            root.SetParent(room, false);

            WindowStyle(root, "Window_South", new Vector3(3f, 0.9f, 0f), 180f);
            WindowStyle(root, "Window_West", new Vector3(0f, 0.9f, 3f), 270f);
            WindowStyle(root, "Window_East", new Vector3(W, 0.9f, 3f), 90f);

            var door = new GameObject("FrontDoor").transform;
            door.SetParent(root, false);
            door.localPosition = new Vector3(3.5f, 0f, D);
            door.localRotation = Quaternion.identity;

            var swap = door.gameObject.AddComponent<SwapAction>();
            swap.title = "Front door";
            swap.current = 0;
            swap.choices = new[]
            {
                DoorChoice("Panel", "CI_Shell_Door_Panel"),
                DoorChoice("Plank", "CI_Shell_Door_Plank"),
                DoorChoice("Glazed", "CI_Shell_Door_Glazed"),
                DoorChoice("French", "CI_Shell_Door_French"),
            };
            var leaf = Prop("Shell", "CI_Shell_Door_Panel", door, Vector3.zero, 0f);
            if (leaf != null) leaf.name = "CI_Shell_Door_Panel";
        }

        static PrefabChoice DoorChoice(string label, string id) => new PrefabChoice
        {
            label = label,
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellDir + id + ".prefab"),
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Shell/" + id + ".png"),
        };

        static void WindowStyle(Transform parent, string name, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var swap = go.AddComponent<SwapAction>();
            swap.title = "Window";
            swap.current = 0;
            swap.choices = new[]
            {
                new PrefabChoice
                {
                    label = "Sash", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellDir + "CI_Shell_Window_Sash.prefab"),
                    icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Shell/CI_Shell_Window_Sash.png"),
                },
                new PrefabChoice
                {
                    label = "Casement", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellDir + "CI_Shell_Window_Casement.prefab"),
                    icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Shell/CI_Shell_Window_Casement.png"),
                },
                new PrefabChoice
                {
                    label = "Frosted", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShellDir + "CI_Shell_Window_Frosted.prefab"),
                    icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Shell/CI_Shell_Window_Frosted.png"),
                },
            };
            var fill = Prop("Shell", "CI_Shell_Window_Sash", go.transform, Vector3.zero, 0f);
            if (fill != null) fill.name = "CI_Shell_Window_Sash";
        }

        static void BuildInteractions(Transform room, DemoLighting lighting)
        {
            var root = new GameObject("Interactions").transform;

            Swap(root, "Sofa", new Vector3(3.6f, 0f, 3.9f), 0f, new[]
            {
                PropChoice("Living", "CI_Living_Sofa_ThreeSeat", "Three seat"),
                PropChoice("Living", "CI_Living_Sofa_Loveseat", "Loveseat"),
            }, 0);

            Swap(root, "Armchair", new Vector3(1.3f, 0f, 2.4f), 263f, new[]
            {
                PropChoice("Living", "CI_Living_Armchair_Wingback", "Wingback"),
                PropChoice("Living", "CI_Living_RockingChair", "Rocking chair"),
                PropChoice("Living", "CI_Living_Pouf", "Pouf"),
                PropChoice("Living", "CI_Living_FloorCushion", "Floor cushion"),
            }, 0);

            Swap(root, "Bookcase", new Vector3(0.36f, 0f, 5.5f), 270f, new[]
            {
                PropChoice("Living", "CI_Living_Bookcase_Tall", "Tall bookcase"),
                PropChoice("Living", "CI_Living_Bookcase_Low", "Low bookcase"),
                PropChoice("Office", "CI_Office_LadderShelf", "Ladder shelf"),
                PropChoice("Office", "CI_Office_Bookcase_Glazed", "Glazed bookcase"),
                new PrefabChoice
                {
                    label = "Wall shelf", icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Living/CI_Living_WallShelf.png"),
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "Living/CI_Living_WallShelf.prefab"),
                    offset = new Vector3(0f, 1.15f, 0f),
                },
            }, 0);

            Swap(root, "CoffeeTable", new Vector3(3.6f, 0f, 2.7f), 0f, new[]
            {
                PropChoice("Living", "CI_Living_CoffeeTable", "Coffee table"),
                PropChoice("Living", "CI_Living_Footstool", "Footstool"),
                PropChoice("Living", "CI_Living_SideTable", "Side table"),
            }, 0);

            Swap(root, "Rug", new Vector3(3.6f, 0f, 2.9f), 0f, new[]
            {
                PropChoice("Decor", "CI_Decor_Rug_LargeRect", "Large rug"),
                PropChoice("Decor", "CI_Decor_Rug_BraidedOval", "Braided oval"),
                PropChoice("Decor", "CI_Decor_Rug_Round", "Round rug"),
                PropChoice("Decor", "CI_Decor_Rug_Sheepskin", "Sheepskin"),
                PropChoice("Decor", "CI_Decor_Rug_Runner", "Runner"),
            }, 0);

            var fireplace = Swap(root, "Fireplace", new Vector3(5.669f, 0f, 5.2f), 90f, new[]
            {
                PropChoice("Living", "CI_Living_Fireplace_Mantel", "Mantel fireplace"),
                PropChoice("Living", "CI_Living_Bookcase_Low", "Low bookcase"),
                PropChoice("Living", "CI_Living_Sideboard", "Sideboard"),
            }, 0);

            if (fireplace != null)
            {
                var guard = fireplace.AddComponent<FireplaceLightGuard>();
                guard.swap = fireplace.GetComponent<SwapAction>();
            }

            Swap(root, "BedroomPlant", new Vector3(6.5f, 0f, 1.5f), 0f, PlantChoices(), 1);

            Swap(root, "LivingPlant", new Vector3(4.42f, 0f, 7.35f), 0f, PlantChoices(), 0);

            // The old static snake plant by the east window is a plant too, so it becomes a swap point.
            Swap(root, "WindowPlant", new Vector3(9.55f, 0f, 0.55f), 0f, PlantChoices(), 5);

            Swap(root, "LivingArt", new Vector3(1.65f, 1.62f, 7.9f), 0f, new[]
            {
                PropChoice("Decor", "CI_Decor_Frame_Cluster", "Gallery wall"),
                PropChoice("Decor", "CI_Decor_Frame_Medium", "One print"),
                PropChoice("Decor", "CI_Decor_Frame_Small", "Small print"),
            }, 0);

            Swap(root, "Bed", new Vector3(8.0f, 0f, 6.919f), 0f, new[]
            {
                PropChoice("Bedroom", "CI_Bedroom_Bed_Double", "Double bed"),
                PropChoice("Bedroom", "CI_Bedroom_Bed_Single", "Single bed"),
            }, 0);

            Swap(root, "Wardrobe", new Vector3(7.0f, 0f, 0.34f), 180f, new[]
            {
                PropChoice("Bedroom", "CI_Bedroom_Wardrobe_Double", "Double wardrobe"),
                PropChoice("Bedroom", "CI_Bedroom_Wardrobe_Narrow", "Narrow wardrobe"),
                PropChoice("Bedroom", "CI_Bedroom_Chest_Tall", "Tall chest"),
            }, 0);

            Swap(root, "BedroomArt", new Vector3(8.0f, 1.95f, 7.9f), 0f, new[]
            {
                PropChoice("Decor", "CI_Decor_Frame_Medium", "One print"),
                PropChoice("Decor", "CI_Decor_Frame_Small", "Small print"),
                PropChoice("Decor", "CI_Decor_Frame_Cluster", "Gallery wall"),
            }, 0);

            Lamp(root, "FloorLamp", "Living", "CI_Living_Lamp_Floor", new Vector3(5.62f, 0f, 3.95f), 0f, lighting);
            Lamp(root, "TableLamp", "Living", "CI_Living_Lamp_Table", new Vector3(1.12f, 0.85f, 7.72f), 0f, lighting);
            Lamp(root, "BedsideLamp", "Bedroom", "CI_Bedroom_Lamp_Bedside", new Vector3(9.02f, 0.58f, 7.72f), 0f, lighting);

            // ---- ceiling light with the wall switch
            var ceiling = Prop("Decor", "CI_Decor_CeilingLight_ThreeArm", root, new Vector3(3.6f, 2.65f, 4.2f), 0f);
            if (ceiling != null)
            {
                var lamp = ceiling.GetComponentInChildren<LampLight>(true);
                // The kit fixture uses one omni point that also lights the ceiling. Replace it with
                // three downward spots under the shades and leave the authored emitters disabled.
                if (lamp != null)
                {
                    if (lamp.Point != null) { lamp.Point.enabled = false; lamp.Point.intensity = 0f; }
                    if (lamp.Spot != null) { lamp.Spot.enabled = false; lamp.Spot.intensity = 0f; }
                }

                var t = ceiling.AddComponent<ToggleAction>();
                t.title = "Ceiling light";
                t.lamp = lamp;
                t.lighting = lighting;
                t.lights = AddDownlights(ceiling.transform);
                t.on = false;
                lightSwitch = t;
            }

            var pendant = Prop("Bedroom", "CI_Bedroom_Pendant_Fabric", root, new Vector3(8.0f, 2.65f, 3.15f), 0f);
            if (pendant != null)
            {
                var lamp = pendant.GetComponentInChildren<LampLight>(true);
                if (lamp != null)
                {
                    // The authored spot is off by default; bring it up so the bedroom entrance reads lit.
                    if (lamp.Spot != null)
                    {
                        lamp.Spot.intensity = 3.2f;
                        lamp.Spot.range = 7f;
                        lamp.Spot.spotAngle = 118f;
                        lamp.Spot.innerSpotAngle = 70f;
                    }
                }

                var t = pendant.AddComponent<ToggleAction>();
                t.title = "Bedroom pendant";
                t.lamp = lamp;
                t.lighting = lighting;
                if (lamp != null && lamp.Point != null && lamp.Spot != null)
                    t.lights = new[] { lamp.Point, lamp.Spot };
                t.on = false;
            }

            // ---- fan
            var fan = Prop("Office", "CI_Office_DeskFan", root, new Vector3(2.02f, 0.85f, 7.72f), 200f);
            if (fan != null)
            {
                var t = fan.AddComponent<ToggleAction>();
                t.title = "Desk fan";
                t.oscillate = true;
                t.oscillateAngle = 26f;
                t.oscillateSpeed = 1.1f;
                t.yawBase = 200f;
                t.spin = new[] { fan.transform };
            }

            // ---- switch plate forwards to the ceiling light
            var sw = Prop("Decor", "CI_Decor_Switch_Plate", root, new Vector3(4.3f, 1.15f, 7.91f), 0f);
            if (sw != null)
            {
                foreach (var c in sw.GetComponents<Collider>()) Object.DestroyImmediate(c);
                var box = sw.AddComponent<BoxCollider>();
                box.size = new Vector3(0.42f, 0.42f, 0.24f);
                box.center = new Vector3(0f, 0f, -0.07f);
                var proxy = sw.AddComponent<ActionProxy>();
                proxy.action = lightSwitch;
                proxy.subtle = false;
            }
        }

        static void Lamp(Transform parent, string name, string folder, string id, Vector3 pos, float yaw,
            DemoLighting lighting)
        {
            var go = Prop(folder, id, parent, pos, yaw);
            if (go == null) return;
            go.name = name;

            var lamp = go.GetComponentInChildren<LampLight>(true);
            var t = go.AddComponent<ToggleAction>();
            t.title = name == "FloorLamp" ? "Floor lamp" : name == "TableLamp" ? "Table lamp" : "Bedside lamp";
            t.lamp = lamp;
            t.lighting = lighting;
            t.on = false;

            var light = lamp != null ? lamp.Point : go.GetComponentInChildren<Light>(true);
            if (light != null) light.enabled = false;
        }

        static PrefabChoice PropChoice(string folder, string id, string label) => new PrefabChoice
        {
            label = label,
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + folder + "/" + id + ".prefab"),
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + folder + "/" + id + ".png"),
        };

        static readonly string[] PlantIds =
        {
            "Monstera", "OliveTree", "FernStand", "Cactus",
            "SucculentTrio", "SnakePlant", "IvyShelf", "PothosHanging",
        };

        static readonly string[] PlantLabels =
        {
            "Monstera", "Olive tree", "Fern", "Cactus",
            "Succulents", "Snake plant", "Ivy shelf", "Pothos",
        };

        static PrefabChoice[] PlantChoices()
        {
            var list = new PrefabChoice[PlantIds.Length];
            for (int i = 0; i < PlantIds.Length; i++)
            {
                var c = PropChoice("Decor", "CI_Decor_Plant_" + PlantIds[i], PlantLabels[i]);
                // Pothos is authored as a ceiling-hung item (PlacementType.Ceiling), so its pivot is at
                // the mount. Lift it to the ceiling when it is picked at a floor plant spot.
                if (PlantIds[i] == "PothosHanging") c.offset = new Vector3(0f, 2.55f, 0f);
                list[i] = c;
            }
            return list;
        }

        /// <summary>Three warm spots under the kit's three-arm shade, replacing its single omni point.</summary>
        static Light[] AddDownlights(Transform fixture)
        {
            var offsets = new[]
            {
                new Vector3(0f, -0.2f, 0.22f),
                new Vector3(-0.19f, -0.2f, -0.12f),
                new Vector3(0.19f, -0.2f, -0.12f),
            };

            var lights = new Light[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                var go = new GameObject("Downlight " + (i + 1));
                go.transform.SetParent(fixture, false);
                go.transform.localPosition = offsets[i];
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.80784315f, 0.6117647f);
                light.intensity = 1.45f;
                light.range = 4.6f;
                light.spotAngle = 88f;
                light.innerSpotAngle = 50f;
                light.shadows = LightShadows.None;
                light.enabled = false;
                lights[i] = light;
            }
            return lights;
        }

        static GameObject Swap(Transform parent, string name, Vector3 pivot, float yaw, PrefabChoice[] choices, int current)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var swap = go.AddComponent<SwapAction>();
            swap.title = name;
            swap.choices = choices;
            swap.current = current;

            var c = choices[current];
            if (c.prefab == null) { L("missing prefab for " + name); return go; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(c.prefab, go.transform);
            inst.transform.localPosition = c.offset;
            inst.transform.localRotation = Quaternion.Euler(0f, c.yaw, 0f);
            inst.transform.localScale = Vector3.one;
            inst.name = c.prefab.name;
            return go;
        }

        // ----------------------------------------------------------------- surfaces

        static RoomAction BuildSurfaces(Transform room, ShellFinishes finishes)
        {
            var walls = new List<Renderer>();
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.transform.name;
                if (n.StartsWith("CI_Shell_Wall") || n.StartsWith("CI_Shell_Corner") || n.StartsWith("CI_Shell_HalfWall"))
                    walls.Add(r);
            }

            var ceiling = new List<Renderer>();
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.name.StartsWith("CI_Shell_Ceiling")) ceiling.Add(r);
            }
            var ceilingScope = ceiling.ToArray();

            var wallAction = room.gameObject.AddComponent<RoomAction>();
            wallAction.title = "Paintwork";
            wallAction.kind = RoomAction.Kind.Walls;
            wallAction.walls = walls.ToArray();
            wallAction.paints = PaintSet();
            wallAction.paintNames = PaintNames;
            wallAction.paintSwatches = PaintSwatches;
            wallAction.wallFinishIds = new[] { 0, 1, 2, 3, 4, 5 };
            wallAction.wallFinishNames = WallFinishes;
            wallAction.shellFinishes = finishes;

            var floorPieces = new List<GameObject>();
            foreach (Transform t in floorGroup) floorPieces.Add(t.gameObject);

            var floorGo = new GameObject("FloorAction");
            floorGo.transform.SetParent(room, false);
            var floorAction = floorGo.AddComponent<RoomAction>();
            floorAction.title = "Flooring";
            floorAction.kind = RoomAction.Kind.Floor;
            floorAction.floorPieces = floorPieces.ToArray();
            var sizes = new int[floorPieces.Count];
            for (int i = 0; i < sizes.Length; i++) sizes[i] = 2;
            floorAction.floorPieceSizes = sizes;
            floorAction.floor2m = FloorPrefabs(false);
            floorAction.floor1m = FloorPrefabs(true);
            floorAction.floorNames = FloorFinishes;
            floorAction.floorIcons = FloorIcons();
            floorAction.themeController = themeHost != null ? themeHost.GetComponent<ThemeController>() : null;
            floorAction.themes = themeSet;

            foreach (var c in room.GetComponentsInChildren<Collider>(true))
            {
                string n = c.gameObject.name;
                DemoAction a = null;
                Renderer[] scope = null;
                if (n.StartsWith("CI_Shell_Floor")) a = floorAction;
                else if (n.StartsWith("CI_Shell_Ceiling")) { a = lightSwitch; scope = ceilingScope; }
                else if (n.StartsWith("CI_Shell_Wall") || n.StartsWith("CI_Shell_Corner") || n.StartsWith("CI_Shell_HalfWall"))
                    a = wallAction;
                if (a == null) continue;
                var proxy = c.gameObject.GetComponent<ActionProxy>();
                if (proxy == null) proxy = c.gameObject.AddComponent<ActionProxy>();
                proxy.action = a;
                if (scope != null) proxy.scope = scope;
            }

            return floorAction;
        }

        static readonly string[] PaintNames = { "Warm white", "Oat", "Sage", "Clay", "Dusk", "Olive" };
        static readonly Color[] PaintSwatches =
        {
            new Color(0.95f, 0.93f, 0.88f), new Color(0.89f, 0.84f, 0.73f), new Color(0.74f, 0.80f, 0.72f),
            new Color(0.88f, 0.74f, 0.67f), new Color(0.72f, 0.78f, 0.86f), new Color(0.62f, 0.66f, 0.53f),
        };
        static readonly Color[] PaintTints =
        {
            new Color(1f, 1f, 1f), new Color(0.95f, 0.90f, 0.80f), new Color(0.82f, 0.90f, 0.81f),
            new Color(0.97f, 0.84f, 0.78f), new Color(0.80f, 0.86f, 0.94f), new Color(0.74f, 0.79f, 0.68f),
        };

        static Material[] PaintSet()
        {
            System.IO.Directory.CreateDirectory("Assets/Demo/Materials");
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyInteriors/Materials/CI_M_Soft.mat");
            var list = new List<Material>();
            for (int i = 0; i < PaintTints.Length; i++)
            {
                string path = "Assets/Demo/Materials/M_Wall_" + PaintNames[i].Replace(" ", "") + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(src);
                    m.name = "M_Wall_" + PaintNames[i].Replace(" ", "");
                    AssetDatabase.CreateAsset(m, path);
                }
                m.shader = src.shader;
                var c = PaintTints[i];
                m.SetVector("_Tint", new Vector4(c.r, c.g, c.b, 1f));
                EditorUtility.SetDirty(m);
                list.Add(m);
            }
            AssetDatabase.SaveAssets();
            return list.ToArray();
        }

        static GameObject[] FloorPrefabs(bool oneMetre)
        {
            var list = new List<GameObject>();
            foreach (var f in FloorFinishes)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(
                    ShellDir + "CI_Shell_Floor_" + f + (oneMetre ? "_1m" : "_2m") + ".prefab");
                list.Add(p);
                if (p == null) L("MISSING floor " + f);
            }
            return list.ToArray();
        }

        static Texture2D[] FloorIcons()
        {
            var list = new List<Texture2D>();
            foreach (var f in FloorFinishes)
                list.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "Shell/CI_Shell_Floor_" + f + "_1m.png"));
            return list.ToArray();
        }
    }
}
