using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>Window > Low Poly Toolkit > Palette Manager. Recolor the scene with a palette, tweak weather, edit and export palettes.</summary>
    public sealed class PaletteManagerWindow : EditorWindow
    {
        const string EnvironmentName = "Low Poly Environment";
        const string AssetPrefix = "LPT_Palette_";
        const float RowLabelWidth = 120f;
        const float NameWidth = 110f;
        static readonly Color AppliedTint = new Color(0.25f, 0.55f, 1f, 0.22f); // translucent: reads on light and dark skins

        static readonly string[] RowNames =
            { "Foliage", "Wood", "Stone", "Water / Sky", "Red / Orange", "Yellow / Sand", "Earth / Skin", "Neutrals" };

        static readonly (string field, string tooltip)[] EnvironmentFields =
        {
            ("palette", "Palette every toolkit material in the scene is drawn with. Pick one with Apply below."),
            ("blendTarget", "Second palette to fade toward (e.g. Summer to Autumn)."),
            ("blend", "0 = Palette only, 1 = Blend Target only."),
            ("snowAmount", "Snow cover on upward-facing surfaces of Lit materials."),
            ("snowColor", "Color of the snow cover."),
            ("wetness", "Darkens Lit materials and makes them glossy, as after rain."),
            ("windDirection", "World XZ direction the wind blows."),
            ("windStrength", "How far wind-enabled materials (foliage) bend."),
            ("windSpeed", "How fast wind-enabled materials sway."),
        };

        readonly List<LowPolyPalette> palettes = new List<LowPolyPalette>();
        LowPolyPalette selected;
        SerializedObject environmentObject, paletteObject;
        Vector2 scroll;
        LowPolyEnvironment cachedEnv; // refreshed on hierarchy/focus/undo/play-mode changes, not every OnGUI

        [MenuItem("Window/Low Poly Toolkit/Palette Manager")]
        static void Open() => GetWindow<PaletteManagerWindow>("Palette Manager");

        /// <summary>The active scene environment, or a new Undo-registered "Low Poly Environment" GameObject.</summary>
        public static LowPolyEnvironment FindOrCreateEnvironment()
        {
            var env = FindEnvironment();
            if (env != null) return env;
            var go = new GameObject(EnvironmentName);
            Undo.RegisterCreatedObjectUndo(go, "Create Low Poly Environment");
            return go.AddComponent<LowPolyEnvironment>();
        }

        public static void ApplyPalette(LowPolyEnvironment env, LowPolyPalette palette)
        {
            if (env == null) throw new ArgumentNullException(nameof(env));
            Undo.RecordObject(env, "Apply Palette");
            env.palette = palette;
            PrefabUtility.RecordPrefabInstancePropertyModifications(env);
            env.Apply();
            EditorSceneManager.MarkSceneDirty(env.gameObject.scene);
        }

        /// <summary>Writes the 256x256 atlas PNG. Paths inside Assets/ are imported as Point, no mips, uncompressed, sRGB, Clamp.</summary>
        public static void ExportPng(LowPolyPalette palette, string path)
        {
            var tex = palette.BakeTexture();
            try { File.WriteAllBytes(path, tex.EncodeToPNG()); }
            finally { DestroyImmediate(tex); }

            var assetPath = FileUtil.GetProjectRelativePath(Path.GetFullPath(path).Replace('\\', '/'));
            if (!assetPath.StartsWith("Assets/")) return;
            AssetDatabase.ImportAsset(assetPath);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        static LowPolyEnvironment FindEnvironment() =>
            LowPolyEnvironment.Active != null
                ? LowPolyEnvironment.Active
                : FindAnyObjectByType<LowPolyEnvironment>(FindObjectsInactive.Include);

        void OnEnable()
        {
            RefreshPalettes();
            cachedEnv = FindEnvironment();
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            environmentObject?.Dispose();
            paletteObject?.Dispose();
            environmentObject = paletteObject = null;
        }

        void OnProjectChange() { RefreshPalettes(); Repaint(); }
        void OnHierarchyChange() { cachedEnv = FindEnvironment(); Repaint(); }
        void OnFocus() => cachedEnv = FindEnvironment();
        void OnPlayModeChanged(PlayModeStateChange _) { cachedEnv = FindEnvironment(); Repaint(); }
        void OnUndoRedo() { cachedEnv = FindEnvironment(); RefreshScene(); Repaint(); }

        void RefreshPalettes()
        {
            palettes.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:LowPolyPalette"))
                palettes.Add(AssetDatabase.LoadAssetAtPath<LowPolyPalette>(AssetDatabase.GUIDToAssetPath(guid)));
            // Summer preset first, then by name; explicit so FindAssets order doesn't matter.
            var sorted = palettes.Where(p => p != null)
                .OrderBy(p => string.Equals(p.name, AssetPrefix + "Summer", StringComparison.Ordinal) ? 0 : 1).ThenBy(p => p.name, StringComparer.Ordinal).ToList();
            palettes.Clear();
            palettes.AddRange(sorted);
        }

        // Palette edits don't touch the scene, so ExecuteAlways Update won't re-blend or redraw on its own.
        static void RefreshScene()
        {
            var env = LowPolyEnvironment.Active;
            if (env != null) env.Apply();
            InternalEditorUtility.RepaintAllViews();
        }

        void OnGUI()
        {
            // Destroyed or newly created environment since the last refresh (e.g. Create button), or a script enabled another one: re-find.
            var active = LowPolyEnvironment.Active;
            if (cachedEnv == null || (active != null && cachedEnv != active)) cachedEnv = FindEnvironment();
            var env = cachedEnv;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawEnvironment(env);
            EditorGUILayout.Space();
            DrawPaletteList(env);
            EditorGUILayout.Space();
            DrawSelectedPalette(env);
            EditorGUILayout.EndScrollView();
        }

        void DrawEnvironment(LowPolyEnvironment env)
        {
            EditorGUILayout.LabelField("Scene Environment", EditorStyles.boldLabel);
            if (env == null)
            {
                EditorGUILayout.HelpBox("This scene has no Low Poly Environment. Toolkit materials show their own Palette Map, with no snow, wetness or wind. " +
                                        "Create one (or click Apply on a palette) to control the whole scene from here.", MessageType.Info);
                if (GUILayout.Button(new GUIContent("Create Environment", "Adds a \"Low Poly Environment\" GameObject to the active scene (undoable).")))
                    FindOrCreateEnvironment();
                return;
            }

            if (!env.isActiveAndEnabled)
                EditorGUILayout.HelpBox("Low Poly Environment is disabled. Enable it to see changes.", MessageType.Warning);

            if (environmentObject == null || environmentObject.targetObject != env)
            {
                environmentObject?.Dispose();
                environmentObject = new SerializedObject(env);
            }
            environmentObject.Update();
            foreach (var (field, tooltip) in EnvironmentFields)
                EditorGUILayout.PropertyField(environmentObject.FindProperty(field), new GUIContent(ObjectNames.NicifyVariableName(field), tooltip));
            if (environmentObject.ApplyModifiedProperties()) RefreshScene();
        }

        void DrawPaletteList(LowPolyEnvironment env)
        {
            EditorGUILayout.LabelField("Palettes", EditorStyles.boldLabel);
            if (palettes.Count == 0)
            {
                EditorGUILayout.HelpBox("No palettes found. Create one with Assets > Create > Low Poly Toolkit > Palette.", MessageType.Info);
                return;
            }
            foreach (var palette in palettes)
                if (palette != null) DrawPaletteRow(palette, env != null && env.palette == palette);
        }

        void DrawPaletteRow(LowPolyPalette palette, bool applied)
        {
            var row = EditorGUILayout.BeginHorizontal();
            if (applied) EditorGUI.DrawRect(row, AppliedTint);

            var nameStyle = palette == selected ? EditorStyles.boldLabel : EditorStyles.label;
            if (GUILayout.Button(new GUIContent(DisplayName(palette), "Click to edit this palette below."), nameStyle, GUILayout.Width(NameWidth)))
                selected = palette;

            var strip = GUILayoutUtility.GetRect(LowPolyPalette.ColorCount, EditorGUIUtility.singleLineHeight, GUILayout.ExpandWidth(true));
            DrawSwatchStrip(strip, palette);
            GUI.Label(strip, new GUIContent("", $"{DisplayName(palette)}. Click Apply to use in the scene"));

            using (new EditorGUI.DisabledScope(applied))
            {
                var label = new GUIContent(applied ? "Applied" : "Apply", "Recolor the whole scene with this palette (creates an environment if needed). Undoable.");
                if (GUILayout.Button(label, GUILayout.Width(64)))
                {
                    ApplyPalette(FindOrCreateEnvironment(), palette);
                    selected = palette;
                    RefreshScene();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        static string DisplayName(LowPolyPalette p) => p.name.StartsWith(AssetPrefix) ? p.name.Substring(AssetPrefix.Length) : p.name;

        static void DrawSwatchStrip(Rect rect, LowPolyPalette palette)
        {
            float w = rect.width / LowPolyPalette.ColorCount;
            for (int i = 0; i < LowPolyPalette.ColorCount; i++)
                EditorGUI.DrawRect(new Rect(rect.x + i * w, rect.y + 1, Mathf.Ceil(w), rect.height - 2), palette.GetColor(i));
        }

        void DrawSelectedPalette(LowPolyEnvironment env)
        {
            if (selected == null && env != null) selected = env.palette;
            if (selected == null)
            {
                EditorGUILayout.HelpBox("Click a palette name above to edit its colors.", MessageType.None);
                return;
            }

            EditorGUILayout.LabelField(new GUIContent($"Edit {DisplayName(selected)}","Row 7 is drawn at the top, as in the palette texture. Each row runs dark to light."), EditorStyles.boldLabel);
            if (paletteObject == null || paletteObject.targetObject != selected)
            {
                paletteObject?.Dispose();
                paletteObject = new SerializedObject(selected);
            }
            paletteObject.Update();
            var colors = paletteObject.FindProperty("colors");
            for (int row = LowPolyPalette.GridSize - 1; row >= 0; row--) DrawGridRow(colors, row);
            if (paletteObject.ApplyModifiedProperties()) RefreshScene();

            DrawPaletteButtons();
        }

        static void DrawGridRow(SerializedProperty colors, int row)
        {
            var rect = EditorGUILayout.GetControlRect();
            int first = row * LowPolyPalette.GridSize;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, RowLabelWidth, rect.height),
                new GUIContent($"{row}  {RowNames[row]}", $"Cells {first}-{first + LowPolyPalette.GridSize - 1}, dark to light."));

            float w = (rect.width - RowLabelWidth) / LowPolyPalette.GridSize;
            for (int col = 0; col < LowPolyPalette.GridSize; col++)
            {
                var prop = colors.GetArrayElementAtIndex(first + col);
                var cell = new Rect(rect.x + RowLabelWidth + col * w, rect.y, w - 2, rect.height);
                EditorGUI.BeginChangeCheck();
                var color = EditorGUI.ColorField(cell, GUIContent.none, prop.colorValue, false, false, false);
                if (EditorGUI.EndChangeCheck()) prop.colorValue = color;
                GUI.Label(cell, new GUIContent("", $"Cell {first + col}: {RowNames[row]}, step {col}")); // tooltip-only overlay
            }
        }

        void DrawPaletteButtons()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Duplicate", "Copy this palette to a new asset next to it, so you can edit without changing the preset.")))
                Duplicate();
            if (GUILayout.Button(new GUIContent("Export PNG...", "Save a 256x256 atlas (32 px cells) to use as a material's Palette Map.")))
                ExportWithDialog();
            EditorGUILayout.EndHorizontal();
        }

        void Duplicate()
        {
            var path = AssetDatabase.GetAssetPath(selected);
            var copyPath = AssetDatabase.GenerateUniqueAssetPath(path);
            if (!AssetDatabase.CopyAsset(path, copyPath)) return;
            RefreshPalettes();
            selected = AssetDatabase.LoadAssetAtPath<LowPolyPalette>(copyPath);
            EditorGUIUtility.PingObject(selected);
        }

        void ExportWithDialog()
        {
            var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(selected));
            var path = EditorUtility.SaveFilePanel("Export Palette PNG", dir, selected.name, "png");
            if (!string.IsNullOrEmpty(path)) ExportPng(selected, path);
            GUIUtility.ExitGUI(); // the modal dialog broke this frame's layout
        }
    }
}
