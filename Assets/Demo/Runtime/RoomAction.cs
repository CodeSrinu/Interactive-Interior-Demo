using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>Room surfaces: paint, wall texture, flooring, colour theme.</summary>
    public class RoomAction : DemoAction
    {
        public enum Kind { Walls, Floor }

        public Kind kind = Kind.Walls;
        public Renderer[] walls = Array.Empty<Renderer>();
        public Material[] paints = Array.Empty<Material>();
        public string[] paintNames = Array.Empty<string>();
        public Color[] paintSwatches = Array.Empty<Color>();

        public int[] wallFinishIds = Array.Empty<int>();
        public string[] wallFinishNames = Array.Empty<string>();

        public GameObject[] floorPieces = Array.Empty<GameObject>();
        public int[] floorPieceSizes = Array.Empty<int>();
        public GameObject[] floor2m = Array.Empty<GameObject>();
        public GameObject[] floor1m = Array.Empty<GameObject>();
        public string[] floorNames = Array.Empty<string>();
        public Texture2D[] floorIcons = Array.Empty<Texture2D>();

        public CozyInteriors.ThemeController themeController;
        public CozyInteriors.CozyTheme[] themes = Array.Empty<CozyInteriors.CozyTheme>();
        public CozyInteriors.ShellFinishes shellFinishes;

        readonly List<DemoGroup> groups = new List<DemoGroup>();
        readonly List<Sprite> sprites = new List<Sprite>();

        public override List<DemoGroup> Groups => groups;

        void Awake()
        {
            BuildGroups();
        }

        void BuildGroups()
        {
            groups.Clear();

            if (kind == Kind.Walls)
            {
                if (paints.Length > 0)
                {
                    var p = new DemoGroup { label = "Paint colour", current = 0, pick = ApplyPaint };
                    for (int i = 0; i < paints.Length; i++)
                        p.options.Add(new DemoOption { name = paintNames[i], color = paintSwatches[i], hasColor = true });
                    groups.Add(p);
                }
                if (wallFinishIds.Length > 0)
                {
                    var w = new DemoGroup { label = "Wall surface", current = 0, pick = ApplyFinish };
                    for (int i = 0; i < wallFinishIds.Length; i++)
                        w.options.Add(new DemoOption { name = wallFinishNames[i] });
                    groups.Add(w);
                }
            }
            else
            {
                sprites.Clear();
                for (int i = 0; i < floorNames.Length; i++)
                    sprites.Add(MakeSprite(i < floorIcons.Length ? floorIcons[i] : null));
                var f = new DemoGroup { label = "Flooring", current = 0, pick = ApplyFloor };
                for (int i = 0; i < floorNames.Length; i++)
                    f.options.Add(new DemoOption { name = floorNames[i], icon = sprites[i] });
                groups.Add(f);

                if (themes.Length > 0)
                {
                    var t = new DemoGroup { label = "Colour mood", current = 0, pick = ApplyTheme };
                    for (int i = 0; i < themes.Length; i++)
                    {
                        string n = themes[i] != null ? themes[i].name : "Theme";
                        int cut = n.IndexOf("CI_Theme_", StringComparison.Ordinal);
                        if (cut >= 0) n = n.Substring(cut + 9);
                        t.options.Add(new DemoOption { name = n, icon = MakeSprite(themes[i] != null ? themes[i].texture : null) });
                    }
                    groups.Add(t);
                }
            }
        }

        void ApplyPaint(int index)
        {
            var m = index < paints.Length ? paints[index] : null;
            if (m == null) return;
            foreach (var r in walls) if (r != null) r.sharedMaterial = m;
        }

        void ApplyFinish(int index)
        {
            uint id = (uint)wallFinishIds[index];
            foreach (var r in walls) if (r is MeshRenderer mr) mr.SetShaderUserValue(id);
            if (shellFinishes != null)
            {
                shellFinishes.wall = wallFinishNames[index];
                shellFinishes.Apply();
            }
        }

        void ApplyFloor(int index)
        {
            for (int i = 0; i < floorPieces.Length; i++)
            {
                var old = floorPieces[i];
                if (old == null) continue;
                var table = floorPieceSizes[i] == 2 ? floor2m : floor1m;
                if (index >= table.Length || table[index] == null) continue;
                var next = Instantiate(table[index], old.transform.parent);
                next.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
                next.name = old.name;
                next.AddComponent<ActionProxy>().action = this;
                old.SetActive(false);
                Destroy(old);
                floorPieces[i] = next;
            }
        }

        void ApplyTheme(int index)
        {
            if (themeController == null || index >= themes.Length || themes[index] == null) return;
            themeController.SetTheme(themes[index].palette, 0.6f);
        }

        /// <summary>Which wall or floor piece a renderer belongs to, so a highlight can follow it after a swap.</summary>
        public int IndexOf(Renderer r)
        {
            if (r == null) return -1;
            if (kind == Kind.Floor)
            {
                for (int i = 0; i < floorPieces.Length; i++)
                {
                    var go = floorPieces[i];
                    if (go != null && (r.gameObject == go || r.transform.IsChildOf(go.transform))) return i;
                }
            }
            else
            {
                for (int i = 0; i < walls.Length; i++)
                {
                    var w = walls[i];
                    if (w != null && (w == r || r.transform.IsChildOf(w.transform) || w.transform.IsChildOf(r.transform))) return i;
                }
            }
            return -1;
        }

        /// <summary>The current renderer for a piece index (floor pieces are re-instantiated on every pick).</summary>
        public Renderer PartAt(int index)
        {
            if (index < 0) return null;
            if (kind == Kind.Floor)
                return index < floorPieces.Length && floorPieces[index] != null
                    ? floorPieces[index].GetComponentInChildren<Renderer>()
                    : null;
            return index < walls.Length ? walls[index] : null;
        }
    }
}
