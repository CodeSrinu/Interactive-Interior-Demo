using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyInteriors
{
    /// <summary>
    /// Lifts the sides of a baked RoomShell that face the camera: their wall pieces, corners, trims, windows and doors render shadows only,
    /// and the wall items on them are hidden. From above the ceiling height the ceiling pieces render shadows only; ceiling items stay.
    /// Works with a RoomBuilder (its wall items) or alone (wall items found by their PlacementInfo, nearest wall). Renderers go back to the
    /// shadow mode and enabled state they had before the cutaway touched them.
    /// </summary>
    [AddComponentMenu("Cozy Interiors/Cutaway")]
    public sealed class Cutaway : MonoBehaviour
    {
        /// <summary>The baked room whose sides lift.</summary>
        public RoomShell shell;
        /// <summary>The camera the sides are judged against.</summary>
        public Camera cam;
        /// <summary>A side lifts when the dot of its outward normal and the direction to the camera is above this.</summary>
        public float threshold = 0.2f;
        /// <summary>Optional: wall items come from here and refresh on its Changed event.</summary>
        public RoomBuilder builder;

        struct Mode { public Renderer r; public ShadowCastingMode mode; }
        struct Shown { public Renderer r; public bool enabled; }

        readonly List<List<Mode>> sides = new List<List<Mode>>();
        readonly List<Mode> ceiling = new List<Mode>();
        readonly List<List<Shown>> wallItems = new List<List<Shown>>();
        bool dirty = true, wasAbove, applied; // applied: lastNear holds what the renderers show
        bool[] near = new bool[0], lastNear = new bool[0];
        string collectedBake;
        RoomBuilder subscribed;

        /// <summary>Re-reads the shell and the wall items before the next Apply.</summary>
        public void MarkDirty() => dirty = true;

        void OnEnable() { dirty = true; applied = false; }

        void OnDisable()
        {
            if (subscribed != null) { subscribed.Changed -= MarkDirty; subscribed = null; }
            RestoreAll();
            applied = false;
        }

        void LateUpdate()
        {
            if (cam != null && shell != null) Apply();
        }

        /// <summary>True when segment i faces the camera at its position now.</summary>
        public bool IsNear(int i)
        {
            var s = shell.Segments[i];
            var mid = shell.RoomToWorld((s.start + s.end) / 2f + Vector3.up * (s.height / 2f));
            var outward = shell.RoomRotation * -s.innerNormal;
            return Vector3.Dot(outward, (cam.transform.position - mid).normalized) > threshold;
        }

        /// <summary>Sets the renderers for the camera position now. Cheap when nothing changed.</summary>
        public void Apply()
        {
            if (builder != subscribed)
            {
                if (subscribed != null) subscribed.Changed -= MarkDirty;
                subscribed = builder;
                if (builder != null) builder.Changed += MarkDirty;
                dirty = true;
            }
            int n = shell.Segments.Count;
            if (collectedBake != shell.BakeHash || sides.Count != n) dirty = true;
            if (dirty) Collect(n);
            bool changed = !applied;
            for (int i = 0; i < n; i++) { near[i] = IsNear(i); changed |= near[i] != lastNear[i]; }
            bool above = shell.WorldToRoom(cam.transform.position).y > shell.CeilingHeight + 0.01f;
            if (!changed && above == wasAbove && !dirty) return;
            dirty = false;
            System.Array.Copy(near, lastNear, n); applied = true; wasAbove = above;
            // corner posts belong to two sides: put every side back first, then lift the near ones
            for (int i = 0; i < n; i++) foreach (var m in sides[i]) if (m.r != null) m.r.shadowCastingMode = m.mode;
            for (int i = 0; i < n; i++)
            {
                if (near[i]) foreach (var m in sides[i]) if (m.r != null && m.mode != ShadowCastingMode.Off) m.r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                foreach (var w in wallItems[i]) if (w.r != null) w.r.enabled = !near[i] && w.enabled;
            }
            foreach (var m in ceiling)
                if (m.r != null) m.r.shadowCastingMode = above && m.mode != ShadowCastingMode.Off ? ShadowCastingMode.ShadowsOnly : m.mode;
        }

        void RestoreAll()
        {
            foreach (var side in sides) foreach (var m in side) if (m.r != null) m.r.shadowCastingMode = m.mode;
            foreach (var m in ceiling) if (m.r != null) m.r.shadowCastingMode = m.mode;
            // only items the cutaway hid go back, so a renderer the buyer switched since stays as they left it
            if (!applied) return;
            for (int i = 0; i < wallItems.Count && i < lastNear.Length; i++)
                if (lastNear[i]) foreach (var w in wallItems[i]) if (w.r != null) w.r.enabled = w.enabled;
        }

        void Collect(int n)
        {
            RestoreAll();
            sides.Clear(); ceiling.Clear(); wallItems.Clear();
            collectedBake = shell.BakeHash;
            applied = false;
            if (near.Length != n) { near = new bool[n]; lastNear = new bool[n]; }
            for (int i = 0; i < n; i++)
            {
                var side = new List<Mode>();
                foreach (var r in shell.Segments[i].pieces) if (r != null) side.Add(new Mode { r = r, mode = r.shadowCastingMode });
                sides.Add(side);
                wallItems.Add(new List<Shown>());
            }
            foreach (var r in shell.CeilingPieces) if (r != null) ceiling.Add(new Mode { r = r, mode = r.shadowCastingMode });
            if (builder != null)
            {
                foreach (var it in builder.Items)
                    if (it.entry.placement == PlacementType.Wall && it.wall >= 0 && it.wall < n && it.instance != null)
                        AddItem(it.wall, it.instance);
                return;
            }
            foreach (var p in FindObjectsByType<PlacementInfo>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (p.placement != PlacementType.Wall) continue;
                var local = shell.WorldToRoom(p.transform.position);
                int best = -1; float bestD = 0.3f;
                for (int i = 0; i < n; i++)
                {
                    var s = shell.Segments[i];
                    float u = s.Along(local), d = Mathf.Abs(s.Distance(local));
                    if (u >= -0.05f && u <= s.Length + 0.05f && d < bestD) { bestD = d; best = i; }
                }
                if (best >= 0) AddItem(best, p.gameObject);
            }
        }

        void AddItem(int side, GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) wallItems[side].Add(new Shown { r = r, enabled = r.enabled });
        }
    }
}
