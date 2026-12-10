using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CozyInteriors
{
    /// <summary>
    /// Furnishes a baked RoomShell from a CozyCatalog: ghost preview, snapping, placement rules, pick up and move, delete, finishes, theme,
    /// undo and redo (200 steps, one per user action), and JSON save and load. Takes rays, not input: the demo's BuilderInput turns mouse and
    /// keys into these calls, and any other input works the same way. Without a baked, current shell every action refuses with LastMessage.
    /// </summary>
    [AddComponentMenu("Cozy Interiors/Room Builder")]
    public sealed class RoomBuilder : MonoBehaviour
    {
        /// <summary>The room to furnish.</summary>
        public RoomShell shell;
        /// <summary>Items that can be placed.</summary>
        public CozyCatalog catalog;
        /// <summary>CI_M_Ghost: the preview material.</summary>
        public Material ghostMaterial;
        /// <summary>CI_M_Grid: the grid quad under a floor ghost (optional).</summary>
        public Material gridMaterial;
        /// <summary>Fades themes when set; without it SetTheme switches the palette at once.</summary>
        public ThemeController themeController;
        /// <summary>Picks the two shadow lamps nearest the room centre after each change when set.</summary>
        public LightingController lighting;
        /// <summary>Themes a layout may name.</summary>
        public CozyTheme[] themes = new CozyTheme[0];

        /// <summary>An item entered the room: place, load, and undo or redo of any step that brings items back. Load and Clear first raise
        /// Removed for every old item, then Placed for every new one.</summary>
        public event Action<PlacedItem> Placed;
        /// <summary>An item left the room: delete, clear, load, and undo or redo of any step that takes items away.</summary>
        public event Action<PlacedItem> Removed;
        /// <summary>Anything changed: items, finishes, theme.</summary>
        public event Action Changed;

        /// <summary>The last refusal or warning as one plain line; empty after an action that went through quietly.</summary>
        public string LastMessage { get; private set; } = "";
        /// <summary>Items in the room in layout order.</summary>
        public IReadOnlyList<PlacedItem> Items => items;
        /// <summary>The catalogue entry being placed or moved, or null.</summary>
        public CatalogEntry Selected => cur;
        /// <summary>The placed item being moved, or null.</summary>
        public PlacedItem Held => held;
        /// <summary>True when the ghost is over a free spot.</summary>
        public bool GhostValid => ghostOk;
        /// <summary>The ghost object while an item is selected, or null.</summary>
        public GameObject Ghost => ghost;
        /// <summary>Steps that Undo can take.</summary>
        public int UndoCount => stack.UndoCount;
        /// <summary>Steps that Redo can take.</summary>
        public int RedoCount => stack.RedoCount;
        /// <summary>Current floor finish name.</summary>
        public string FloorFinish => CurrentLook.floor;
        /// <summary>Wall finish name of a segment (the room-wide finish unless the segment has its own).</summary>
        public string WallFinishOf(int segment)
        {
            var l = CurrentLook;
            return segment >= 0 && segment < l.walls.Length && l.walls[segment] != null ? l.walls[segment] : l.wall;
        }
        /// <summary>Current theme name.</summary>
        public string ThemeName => CurrentLook.theme;

        /// <summary>LastMessage when the shell was never baked.</summary>
        public const string NotBaked = "The room shell is not baked: run Tools > Cozy Interiors > Bake Room Shell.";
        /// <summary>LastMessage when the shell pieces changed since the bake.</summary>
        public const string Stale = "The room shell changed since its bake: run Tools > Cozy Interiors > Bake Room Shell.";

        internal sealed class Look
        {
            public string floor = "", wall = "Paint", theme = "";
            public string[] walls = new string[0];
            public Look Copy() => new Look { floor = floor, wall = wall, theme = theme, walls = (string[])walls.Clone() };
            public bool Same(Look o)
            {
                if (floor != o.floor || wall != o.wall || theme != o.theme || walls.Length != o.walls.Length) return false;
                for (int i = 0; i < walls.Length; i++) if (walls[i] != o.walls[i]) return false;
                return true;
            }
        }

        static readonly int GhostTint = Shader.PropertyToID("_GhostTint"), Alpha = Shader.PropertyToID("_Alpha");
        static readonly Regex SizeToken = new Regex(@"_(\d+(?:p\d+)?m)$");

        readonly List<PlacedItem> items = new List<PlacedItem>();
        readonly CommandStack stack = new CommandStack();
        readonly List<PlacedItem> others = new List<PlacedItem>();
        readonly Dictionary<string, CozyTheme> knownThemes = new Dictionary<string, CozyTheme>();
        readonly Dictionary<string, Mesh> floorMeshes = new Dictionary<string, Mesh>();
        Look look = new Look();
        string appliedFloor, appliedTheme;
        RoomShell initShell;
        Transform itemRoot;

        CatalogEntry cur;
        int curRot;
        GameObject ghost, grid;
        Renderer[] ghostRenderers = new Renderer[0];
        MaterialPropertyBlock mpb;
        readonly PlacedItem cand = new PlacedItem();
        bool hasHit, ghostOk;
        int ghostColour = -1;
        string ghostReason = "";
        PlacedItem held;

        IReadOnlyList<PlacedItem> Others => held == null ? (IReadOnlyList<PlacedItem>)items : others;

        bool Fail(string message) { LastMessage = message; return false; }

        bool Ready(bool checkStale, bool init = true)
        {
            if (shell == null) return Fail("No room shell is set on the builder.");
            if (catalog == null) return Fail("No catalogue is set on the builder.");
            if (!shell.IsBaked) return Fail(NotBaked);
            if (checkStale && shell.IsStale()) return Fail(Stale);
            if (init) EnsureInit();
            return true;
        }

        bool Initialized => initShell == shell && itemRoot != null;

        /// <summary>The look as it is, without applying anything: before the first action it is read from the shell and the theme controller.</summary>
        Look CurrentLook => Initialized || shell == null ? look : InitialLook();

        Look InitialLook()
        {
            var l = new Look { walls = new string[shell.Segments.Count], floor = "Planks", theme = "Honey" };
            if (shell.FloorPieces.Count > 0 && shell.FloorPieces[0] != null && shell.FloorPieces[0].TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                foreach (var f in BuilderSettings.FloorFinishes)
                    if (mf.sharedMesh.name.StartsWith("CI_Shell_Floor_" + f + "_", StringComparison.Ordinal)) l.floor = f;
            if (themeController != null && themeController.Current != null)
                foreach (var t in themes) if (t != null && t.palette == themeController.Current) l.theme = t.displayName;
            return l;
        }

        void EnsureInit()
        {
            if (Initialized) return;
            initShell = shell;
            if (itemRoot == null)
            {
                itemRoot = new GameObject("CI_Items").transform;
                itemRoot.SetParent(transform, false);
            }
            foreach (var t in themes) if (t != null && !string.IsNullOrEmpty(t.displayName)) knownThemes[t.displayName] = t;
            var l = InitialLook();
            appliedFloor = l.floor;
            appliedTheme = l.theme;
            look = l;
            ApplyLook(l);
        }

        /// <summary>Selects a catalogue item for placing and shows its ghost. False (with LastMessage) for an unknown id, a shell piece or an
        /// unbaked shell.</summary>
        public bool Begin(string id)
        {
            if (!Ready(true)) return false;
            if (!catalog.TryGet(id, out var e)) return Fail($"Unknown item {id}.");
            if (e.placement == PlacementType.Shell) return Fail(Validity.NotPlaceable);
            Cancel();
            cur = e;
            curRot = 0;
            BuildGhost();
            LastMessage = "";
            return true;
        }

        /// <summary>Drops the selection; an item being moved goes back where it was.</summary>
        public void Cancel()
        {
            if (held != null)
            {
                SetActiveTree(held, true);
                held = null;
                others.Clear();
            }
            cur = null;
            Kill(ghost); Kill(grid);
            ghost = grid = null;
            ghostRenderers = new Renderer[0];
            hasHit = ghostOk = false;
        }

        /// <summary>Hides the ghost until the next UpdateGhost finds a room hit, so a stale position (pointer over a panel) never shows.</summary>
        public void HideGhost()
        {
            if (ghost != null) ghost.SetActive(false);
            if (grid != null) grid.SetActive(false);
            hasHit = ghostOk = false;
        }

        /// <summary>Turns the ghost: 90 degrees per step, 15 on a surface. Wall-backed items near a wall and wall items always face the room.</summary>
        public void Rotate(int steps)
        {
            if (cur == null) return;
            curRot = Placement.Wrap(curRot + steps * (cur.placement == PlacementType.Surface ? BuilderSettings.SurfaceTurn : BuilderSettings.Turn));
        }

        /// <summary>Moves the ghost to where the world-space ray points, snapped, and colours it green or red. Returns false when the ray misses
        /// every place the item can go. No allocation.</summary>
        public bool UpdateGhost(Ray worldRay)
        {
            if (cur == null || ghost == null || shell == null) return false;
            var ray = shell.WorldToRoom(worldRay);
            cand.entry = cur; cand.parent = null; cand.surface = 0; cand.wall = -1;
            Pose pose = default;
            hasHit = false;
            switch (cur.placement)
            {
                case PlacementType.Floor:
                case PlacementType.Rug:
                    if (RayY(ray, 0f, out var pf)) { pose = Placement.SnapFloor(pf, cur, curRot, shell, Others); hasHit = true; }
                    break;
                case PlacementType.Ceiling:
                    if (RayY(ray, shell.CeilingHeight, out var pc)) { pose = Placement.SnapCeiling(pc, cur, curRot, shell); hasHit = true; }
                    break;
                case PlacementType.Wall:
                    if (RayWall(ray, out var pw)) { pose = Placement.SnapWall(pw, cur, shell, out int seg); cand.wall = seg; hasHit = seg >= 0; }
                    break;
                case PlacementType.Surface:
                    if (RaySurface(ray, Others, out var par, out var si, out var local))
                    {
                        pose = Placement.SnapSurface(local, cur, curRot);
                        cand.parent = par; cand.surface = si; hasHit = true;
                    }
                    break;
            }
            ghost.SetActive(hasHit);
            if (grid != null) grid.SetActive(hasHit);
            if (!hasHit) { ghostOk = false; ghostReason = "Point at a free spot in the room."; return false; }
            cand.position = pose.position;
            cand.rotation = Placement.Yaw(pose);
            var v = Validity.Check(cand, shell, Others);
            ghostOk = v.ok;
            ghostReason = v.reason;
            var rp = Placement.RoomPose(cand);
            var rr = shell.RoomRotation;
            ghost.transform.SetPositionAndRotation(shell.RoomToWorld(rp.position), rr * rp.rotation);
            if (grid != null) grid.transform.SetPositionAndRotation(shell.RoomToWorld(new Vector3(rp.position.x, 0.003f, rp.position.z)), rr * Quaternion.Euler(90f, 0f, 0f));
            int colour = ghostOk ? 1 : 0;
            if (colour != ghostColour)
            {
                ghostColour = colour;
                var c = ghostOk ? BuilderSettings.GhostValid : BuilderSettings.GhostBlocked;
                mpb.SetColor(GhostTint, new Color(c.r, c.g, c.b, 1f));
                mpb.SetFloat(Alpha, c.a);
                for (int i = 0; i < ghostRenderers.Length; i++) ghostRenderers[i].SetPropertyBlock(mpb);
            }
            return true;
        }

        static bool RayY(Ray r, float y, out Vector3 p)
        {
            p = default;
            if (Mathf.Abs(r.direction.y) < 1e-6f) return false;
            float t = (y - r.origin.y) / r.direction.y;
            if (t < 0f) return false;
            p = r.origin + r.direction * t;
            return true;
        }

        bool RayWall(Ray r, out Vector3 p)
        {
            p = default;
            float best = float.MaxValue;
            for (int k = 0; k < shell.Segments.Count; k++)
            {
                var s = shell.Segments[k];
                float den = Vector3.Dot(r.direction, s.innerNormal);
                if (den > -1e-6f) continue; // only the room side
                float t = Vector3.Dot(s.start - r.origin, s.innerNormal) / den;
                if (t < 0f || t >= best) continue;
                var q = r.origin + r.direction * t;
                float u = s.Along(q);
                if (u < 0f || u > s.Length || q.y < 0f || q.y > s.height) continue;
                best = t; p = q;
            }
            return best < float.MaxValue;
        }

        /// <summary>Nearest surface under the ray, from the surface rectangles of the placed items (no physics, so inner shelves are reachable).</summary>
        static bool RaySurface(Ray r, IReadOnlyList<PlacedItem> list, out PlacedItem parent, out int surface, out Vector3 local)
        {
            parent = null; surface = -1; local = default;
            float best = float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                var sf = it.entry.surfaces;
                if (sf == null || sf.Length == 0) continue;
                var pose = Placement.RoomPose(it);
                var inv = Quaternion.Inverse(pose.rotation);
                var o = inv * (r.origin - pose.position);
                var d = inv * r.direction;
                if (Mathf.Abs(d.y) < 1e-6f) continue;
                for (int k = 0; k < sf.Length; k++)
                {
                    float t = (sf[k].height - o.y) / d.y;
                    if (t <= 0f || t >= best) continue;
                    var q = o + d * t;
                    var rect = sf[k].rect;
                    if (q.x < rect.xMin - 0.02f || q.x > rect.xMax + 0.02f || q.z < rect.yMin - 0.02f || q.z > rect.yMax + 0.02f) continue;
                    best = t; parent = it; surface = k; local = new Vector3(q.x, 0f, q.z);
                }
            }
            return parent != null;
        }

        void BuildGhost()
        {
            ghost = cur.prefab != null ? Instantiate(cur.prefab, itemRoot) : new GameObject();
            ghost.transform.SetParent(itemRoot, false);
            ghost.name = "CI_Ghost";
            ghostRenderers = Ghostify(ghost, ghostMaterial);
            mpb ??= new MaterialPropertyBlock();
            ghostColour = -1;
            ghost.SetActive(false);
            if (gridMaterial != null && (cur.placement == PlacementType.Floor || cur.placement == PlacementType.Rug))
            {
                grid = GameObject.CreatePrimitive(PrimitiveType.Quad);
                grid.name = "CI_Grid";
                Kill(grid.GetComponent<Collider>());
                grid.transform.SetParent(itemRoot, false);
                grid.transform.localScale = new Vector3(3f, 3f, 1f);
                var gr = grid.GetComponent<Renderer>();
                gr.sharedMaterial = gridMaterial;
                gr.shadowCastingMode = ShadowCastingMode.Off;
                grid.SetActive(false);
            }
        }

        /// <summary>Turns an instance into a preview: every slot uses mat, no shadows, colliders, lights and scripts off.</summary>
        static Renderer[] Ghostify(GameObject g, Material mat)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
            var rs = g.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rs)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return rs;
        }

        /// <summary>Places the ghost (or drops the item being moved) where it is. False, with the reason in LastMessage, when the spot is blocked.</summary>
        public bool TryPlace()
        {
            if (cur == null) return Fail("Pick an item first.");
            if (!hasHit || !ghostOk) return Fail(hasHit ? ghostReason : "Point at a free spot in the room.");
            if (held != null)
            {
                var it = held;
                var from = new PlacedItem(); from.CopyPose(it);
                var to = new PlacedItem(); to.CopyPose(cand);
                bool wasInvalid = it.invalid;
                held = null;
                others.Clear();
                stack.Run(this, new MoveCommand(it, from, to, wasInvalid));
                Cancel();
                LastMessage = "";
                Raise();
                return true;
            }
            if (items.Count >= BuilderSettings.MaxItems) return Fail($"The room holds at most {BuilderSettings.MaxItems} items.");
            var p = new PlacedItem { entry = cur };
            p.CopyPose(cand);
            stack.Run(this, new PlaceCommand(p, items.Count));
            LastMessage = items.Count >= BuilderSettings.WarnItems ? CountWarning() : "";
            Raise();
            return true;
        }

        static string CountWarning() => $"Nearly full: a room holds at most {BuilderSettings.MaxItems} items.";

        /// <summary>Picks up the item under the ray to move it; it hides with everything on it until TryPlace or Cancel.</summary>
        public bool PickUp(Ray worldRay)
        {
            if (!Ready(true)) return false;
            Cancel();
            var it = HitItem(worldRay, items);
            if (it == null) return Fail("Nothing to pick up there.");
            held = it;
            others.Clear();
            foreach (var o in items) if (!InTree(o, it)) others.Add(o);
            SetActiveTree(it, false);
            cur = it.entry;
            curRot = it.rotation;
            BuildGhost();
            LastMessage = "";
            return true;
        }

        /// <summary>Deletes the item under the ray and everything standing on it, as one step.</summary>
        public bool Delete(Ray worldRay)
        {
            if (!Ready(true)) return false;
            if (held != null) Cancel();
            var it = HitItem(worldRay, items);
            if (it == null) return Fail("Nothing to delete there.");
            var tree = new List<PlacedItem>(); var idx = new List<int>();
            for (int i = 0; i < items.Count; i++) if (InTree(items[i], it)) { tree.Add(items[i]); idx.Add(i); }
            stack.Run(this, new DeleteCommand(tree, idx));
            LastMessage = "";
            Raise();
            return true;
        }

        /// <summary>Undoes the last step; an item being moved goes back first.</summary>
        public bool Undo()
        {
            if (!Ready(false)) return false;
            if (held != null) Cancel();
            hasHit = ghostOk = false; // the room changed under the ghost: TryPlace waits for the next UpdateGhost
            if (!stack.Undo(this)) return Fail("Nothing to undo.");
            LastMessage = "";
            Raise();
            return true;
        }

        /// <summary>Redoes the last undone step.</summary>
        public bool Redo()
        {
            if (!Ready(false)) return false;
            if (held != null) Cancel();
            hasHit = ghostOk = false;
            if (!stack.Redo(this)) return Fail("Nothing to redo.");
            LastMessage = "";
            Raise();
            return true;
        }

        /// <summary>Swaps every floor piece to a floor finish (Planks, Herringbone, SquareTile, HexTile, Terrazzo, Carpet), as one step.</summary>
        public bool SetFloorFinish(string id)
        {
            if (!Ready(false)) return false;
            if (Array.IndexOf(BuilderSettings.FloorFinishes, id) < 0) return Fail($"Unknown floor finish {id}.");
            foreach (var r in shell.FloorPieces)
                if (FloorMesh(r, id) == null) return Fail($"No floor mesh for {id} in the catalogue.");
            var l = NextLook(); l.floor = id;
            return Step(l);
        }

        /// <summary>Sets the wall finish (Paint, PaintDado, Stripes, Dots, TileLower, Brick) of one segment, or of every wall with -1, as one step.</summary>
        public bool SetWallFinish(string id, int segment = -1)
        {
            if (!Ready(false)) return false;
            if (Array.IndexOf(BuilderSettings.WallFinishes, id) < 0) return Fail($"Unknown wall finish {id}.");
            if (segment >= shell.Segments.Count || segment < -1) return Fail($"The room has no wall {segment}.");
            var l = NextLook();
            if (segment < 0) { l.wall = id; for (int i = 0; i < l.walls.Length; i++) l.walls[i] = null; }
            else l.walls[segment] = id == l.wall ? null : id;
            return Step(l);
        }

        /// <summary>Switches the theme (fading through the ThemeController when one is set), as one step.</summary>
        public bool SetTheme(CozyTheme theme)
        {
            if (theme == null) return Fail("No theme given.");
            if (!Ready(false)) return false;
            knownThemes[theme.displayName] = theme;
            var l = NextLook(); l.theme = theme.displayName;
            return Step(l);
        }

        /// <summary>A copy of the look to change, with one wall entry per segment of the shell as baked now.</summary>
        Look NextLook()
        {
            var l = look.Copy();
            if (shell != null && l.walls.Length != shell.Segments.Count) Array.Resize(ref l.walls, shell.Segments.Count);
            return l;
        }

        bool Step(Look l)
        {
            LastMessage = "";
            if (l.Same(look)) return true;
            stack.Run(this, new LookCommand(look, l));
            Raise();
            return true;
        }

        /// <summary>Removes every item, as one step.</summary>
        public bool Clear()
        {
            if (!Ready(false)) return false;
            Cancel();
            LastMessage = "";
            if (items.Count == 0) return true;
            var before = new List<PlacedItem>(items);
            Restore(new List<PlacedItem>(), look);
            stack.Push(new SnapshotCommand(before, look, new List<PlacedItem>(), look));
            Raise();
            return true;
        }

        /// <summary>The room as layout JSON (schema version 1). Changes nothing.</summary>
        public string Save() => LayoutJson.Write(ToLayout());

        /// <summary>The room as a layout object. Changes nothing.</summary>
        public RoomLayout ToLayout()
        {
            var look = CurrentLook;
            var l = new RoomLayout { shell = shell != null ? shell.name : "", theme = look.theme, floor = look.floor, wall = look.wall };
            for (int i = 0; i < look.walls.Length; i++) if (look.walls[i] != null) l.walls.Add(new WallFinish { segment = i, finish = look.walls[i] });
            // parents first: an item moved onto a later parent is written after it
            var order = new List<PlacedItem>(items.Count);
            var index = new Dictionary<PlacedItem, int>(items.Count);
            var pending = new List<PlacedItem>();
            foreach (var it in items)
            {
                if (it.parent != null && !index.ContainsKey(it.parent)) { pending.Add(it); continue; }
                Emit(it);
                for (bool more = true; more;)
                {
                    more = false;
                    for (int k = 0; k < pending.Count; k++)
                        if (index.ContainsKey(pending[k].parent)) { Emit(pending[k]); pending.RemoveAt(k); more = true; break; }
                }
            }
            void Emit(PlacedItem it) { index[it] = order.Count; order.Add(it); }
            foreach (var it in order)
                l.items.Add(new LayoutItem
                {
                    id = it.entry.id, p = it.position, r = it.rotation,
                    on = it.parent != null ? index[it.parent] : -1, s = it.parent != null ? it.surface : 0,
                    w = it.entry.placement == PlacementType.Wall ? it.wall : -1,
                });
            return l;
        }

        /// <summary>Replaces the room with a layout, as one step. Never throws: see LoadResult for what was skipped, corrected or outlined red.</summary>
        public LoadResult Load(string json)
        {
            if (!Ready(true)) return new LoadResult { error = LastMessage };
            Cancel();
            var list = new List<PlacedItem>();
            var res = Resolve(json, catalog, shell, list);
            if (!res.Ok) { LastMessage = res.error; return res; }
            var l = LookOf(res.layout, res);
            var before = new List<PlacedItem>(items);
            var lookBefore = look;
            Restore(list, l);
            stack.Push(new SnapshotCommand(before, lookBefore, new List<PlacedItem>(list), l));
            LastMessage = $"Loaded {list.Count} item{(list.Count == 1 ? "" : "s")}."
                          + (res.skipped.Count > 0 ? $" Skipped {res.skipped.Count}." : "")
                          + (res.skipped.Exists(x => x.StartsWith(LayoutJson.LimitPrefix, StringComparison.Ordinal)) ? $" Only the first {BuilderSettings.MaxItems} items were loaded: a room holds at most {BuilderSettings.MaxItems}." : "")
                          + (res.clamped.Count > 0 ? $" Corrected {res.clamped.Count}." : "")
                          + (res.invalid.Count > 0 ? $" {res.invalid.Count} outlined red: move them to a free spot." : "")
                          + (list.Count >= BuilderSettings.WarnItems ? " " + CountWarning() : "");
            Raise();
            return res;
        }

        /// <summary>Reads and checks a layout against this room without changing anything (no objects are made).</summary>
        public LoadResult ValidateLayout(string json)
        {
            if (!Ready(false, false)) return new LoadResult { error = LastMessage };
            var res = Resolve(json, catalog, shell, new List<PlacedItem>());
            if (res.Ok) LookOf(res.layout, res);
            return res;
        }

        Look LookOf(RoomLayout layout, LoadResult res)
        {
            var l = Initialized ? NextLook() : CurrentLook.Copy();
            if (layout.floor.Length > 0)
            {
                if (Array.IndexOf(BuilderSettings.FloorFinishes, layout.floor) >= 0 && Array.TrueForAll(ToArray(shell.FloorPieces), r => FloorMesh(r, layout.floor) != null)) l.floor = layout.floor;
                else res.clamped.Add($"Floor finish {layout.floor} is not available; kept {l.floor}.");
            }
            if (layout.wall.Length > 0)
            {
                if (Array.IndexOf(BuilderSettings.WallFinishes, layout.wall) >= 0) l.wall = layout.wall;
                else res.clamped.Add($"Wall finish {layout.wall} is unknown; kept {l.wall}.");
            }
            for (int i = 0; i < l.walls.Length; i++) l.walls[i] = null;
            foreach (var w in layout.walls)
            {
                if (w.segment < 0 || w.segment >= l.walls.Length) { res.skipped.Add($"Wall finish for wall {w.segment}: the room has {l.walls.Length} walls."); continue; }
                if (Array.IndexOf(BuilderSettings.WallFinishes, w.finish) < 0) { res.clamped.Add($"Wall finish {w.finish} on wall {w.segment} is unknown; kept {l.wall}."); continue; }
                l.walls[w.segment] = w.finish == l.wall ? null : w.finish;
            }
            if (layout.theme.Length > 0)
            {
                bool anyThemes = knownThemes.Count > 0 || Array.Exists(themes, t => t != null);
                if (!anyThemes || knownThemes.ContainsKey(layout.theme) || Array.Exists(themes, t => t != null && t.displayName == layout.theme)) l.theme = layout.theme;
                else res.clamped.Add($"Theme {layout.theme} is unknown; kept {l.theme}.");
            }
            return l;
        }

        static Renderer[] ToArray(IReadOnlyList<Renderer> list) { var a = new Renderer[list.Count]; for (int i = 0; i < a.Length; i++) a[i] = list[i]; return a; }

        /// <summary>Reads a layout into placed items (no objects made): resolves ids through the catalogue aliases, skips and lists unknown ids
        /// and bad surface or wall references, rounds turns, and lists items that break a placement rule as invalid (they stay in the list).</summary>
        internal static LoadResult Resolve(string json, CozyCatalog catalog, RoomShell shell, List<PlacedItem> into)
        {
            var res = LayoutJson.Read(json);
            if (!res.Ok) return res;
            try
            {
                var l = res.layout;
                var map = new PlacedItem[l.items.Count];
                var source = new List<int>();
                for (int i = 0; i < l.items.Count; i++)
                {
                    var li = l.items[i];
                    string who = $"Item {(li.source >= 0 ? li.source : i)} ({li.id})";
                    if (!catalog.TryGet(li.id, out var e)) { res.skipped.Add($"{who}: unknown id."); continue; }
                    if (e.placement == PlacementType.Shell) { res.skipped.Add($"{who}: shell pieces are not layout items."); continue; }
                    PlacedItem parent = null;
                    if (li.on >= 0)
                    {
                        parent = map[li.on];
                        if (parent == null) { res.skipped.Add($"{who}: the item it stands on was skipped."); continue; }
                        if (e.placement != PlacementType.Surface) { res.clamped.Add($"{who}: only Surface items stand on others; put it in the room."); parent = null; }
                        else if (parent.entry.surfaces == null || li.s >= parent.entry.surfaces.Length) { res.skipped.Add($"{who}: s {li.s} is past the surface list of {parent.entry.id}."); continue; }
                    }
                    if (e.placement == PlacementType.Wall && (li.w < 0 || li.w >= shell.Segments.Count)) { res.skipped.Add($"{who}: w {li.w} is past the wall list."); continue; }
                    int step = e.placement == PlacementType.Surface && parent != null ? BuilderSettings.SurfaceTurn : BuilderSettings.Turn;
                    int r = Placement.Wrap(Mathf.RoundToInt(li.r / (float)step) * step);
                    if (r != li.r) res.clamped.Add($"{who}: turn {li.r} rounded to {r}.");
                    var it = new PlacedItem
                    {
                        entry = e, position = li.p, rotation = r, parent = parent, surface = parent != null ? li.s : 0,
                        wall = e.placement == PlacementType.Wall ? li.w : -1,
                    };
                    map[i] = it;
                    into.Add(it);
                    source.Add(li.source >= 0 ? li.source : i);
                }
                var prefix = new Prefix(into);
                for (int i = 0; i < into.Count; i++)
                {
                    prefix.count = i;
                    var v = Validity.Check(into[i], shell, prefix);
                    if (v.ok) continue;
                    into[i].invalid = true;
                    res.invalid.Add($"Item {source[i]} ({into[i].entry.id}): {v.reason}");
                }
            }
            catch (Exception ex) { res.error = "Could not read the layout: " + ex.Message; res.layout = null; into.Clear(); }
            return res;
        }

        /// <summary>The first count items of a list, so each loaded item is checked only against those before it.</summary>
        sealed class Prefix : IReadOnlyList<PlacedItem>
        {
            readonly List<PlacedItem> list; public int count;
            public Prefix(List<PlacedItem> l) { list = l; }
            public PlacedItem this[int i] => list[i];
            public int Count => count;
            public IEnumerator<PlacedItem> GetEnumerator() { for (int i = 0; i < count; i++) yield return list[i]; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        internal void Insert(PlacedItem it, int index)
        {
            items.Insert(Mathf.Clamp(index, 0, items.Count), it);
            Spawn(it);
            Placed?.Invoke(it);
        }

        internal void Take(PlacedItem it)
        {
            items.Remove(it);
            Despawn(it);
            Removed?.Invoke(it);
        }

        internal void SetPose(PlacedItem it, PlacedItem pose, bool invalid)
        {
            it.CopyPose(pose);
            it.invalid = invalid;
            foreach (var o in items)
                if (InTree(o, it)) { if (o.instance != null) { o.instance.SetActive(true); PoseInstance(o); } }
            Mark(it);
        }

        internal void ApplyLook(Look l)
        {
            look = l;
            if (shell == null) return;
            if (l.floor != appliedFloor)
            {
                foreach (var r in shell.FloorPieces)
                {
                    var m = FloorMesh(r, l.floor);
                    if (m != null && r.TryGetComponent(out MeshFilter mf)) mf.sharedMesh = m;
                }
                appliedFloor = l.floor;
            }
            for (int i = 0; i < shell.Segments.Count; i++)
            {
                var s = shell.Segments[i];
                ShellFinishes.ApplyTo(s, i < l.walls.Length && l.walls[i] != null ? l.walls[i] : l.wall);
            }
            if (l.theme != appliedTheme)
            {
                appliedTheme = l.theme;
                if (knownThemes.TryGetValue(l.theme, out var t) && t != null)
                {
                    if (themeController != null) themeController.SetTheme(t);
                    else if (t.palette != null) // the live palette texture, so an edit in the Palette Manager shows at once
                        CIGlobals.SetPalettes(t.palette.Texture, t.palette.Texture, 0f, t.palette, t.palette);
                    else if (t.texture != null)
                        CIGlobals.SetPalettes(t.texture, t.texture, 0f, t, t);
                }
            }
        }

        internal void Restore(List<PlacedItem> list, Look l)
        {
            var old = new List<PlacedItem>(items);
            foreach (var it in old) Despawn(it);
            items.Clear();
            items.AddRange(list);
            foreach (var it in items) Spawn(it);
            ApplyLook(l);
            if (Removed != null) foreach (var it in old) Removed(it);
            if (Placed != null) foreach (var it in items) Placed(it);
        }

        Mesh FloorMesh(Renderer r, string finish)
        {
            if (r == null) return null;
            var m = SizeToken.Match(r.gameObject.name.Split(' ')[0]);
            string id = "CI_Shell_Floor_" + finish + "_" + (m.Success ? m.Groups[1].Value : "2m");
            if (floorMeshes.TryGetValue(id, out var mesh)) return mesh;
            if (catalog != null && catalog.TryGet(id, out var e) && e.prefab != null)
            {
                var f = e.prefab.GetComponentInChildren<MeshFilter>(true);
                mesh = f != null ? f.sharedMesh : null;
            }
            if (mesh != null) floorMeshes[id] = mesh;
            return mesh;
        }

        void Spawn(PlacedItem it)
        {
            if (it.instance != null) return;
            if (itemRoot == null) EnsureInit();
            it.instance = it.entry.prefab != null ? Instantiate(it.entry.prefab, itemRoot) : new GameObject();
            it.instance.transform.SetParent(itemRoot, false);
            it.instance.name = it.entry.id;
            PoseInstance(it);
            Mark(it);
        }

        void Despawn(PlacedItem it)
        {
            Kill(it.marker); it.marker = null;
            Kill(it.instance); it.instance = null;
        }

        void PoseInstance(PlacedItem it)
        {
            if (it.instance == null) return;
            var rp = Placement.RoomPose(it);
            it.instance.transform.SetPositionAndRotation(shell.RoomToWorld(rp.position), shell.RoomRotation * rp.rotation);
        }

        /// <summary>Red ghost copy over an invalid item, gone once it is moved.</summary>
        void Mark(PlacedItem it)
        {
            if (!it.invalid || it.instance == null) { Kill(it.marker); it.marker = null; return; }
            if (it.marker != null || it.entry.prefab == null) return;
            it.marker = Instantiate(it.entry.prefab, it.instance.transform);
            it.marker.name = "CI_Invalid";
            it.marker.transform.localPosition = Vector3.zero;
            it.marker.transform.localRotation = Quaternion.identity;
            it.marker.transform.localScale = Vector3.one * 1.02f;
            var rs = Ghostify(it.marker, ghostMaterial);
            mpb ??= new MaterialPropertyBlock();
            var c = BuilderSettings.GhostBlocked;
            var block = new MaterialPropertyBlock();
            block.SetColor(GhostTint, new Color(c.r, c.g, c.b, 1f));
            block.SetFloat(Alpha, c.a);
            foreach (var r in rs) r.SetPropertyBlock(block);
        }

        static bool InTree(PlacedItem it, PlacedItem root)
        {
            for (var p = it; p != null; p = p.parent) if (p == root) return true;
            return false;
        }

        void SetActiveTree(PlacedItem root, bool on)
        {
            foreach (var o in items) if (InTree(o, root) && o.instance != null) o.instance.SetActive(on);
        }

        /// <summary>Nearest item whose footprint box the ray crosses.</summary>
        PlacedItem HitItem(Ray worldRay, IReadOnlyList<PlacedItem> list)
        {
            var ray = shell.WorldToRoom(worldRay);
            PlacedItem best = null; float bestT = float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                var it = list[i];
                var pose = Placement.RoomPose(it);
                var inv = Quaternion.Inverse(pose.rotation);
                var o = inv * (ray.origin - pose.position);
                var d = inv * ray.direction;
                float w = it.entry.footprint.x / 2f, dz = it.entry.footprint.y, h = Mathf.Max(it.entry.height, 0.02f);
                Vector3 min, max;
                switch (it.entry.placement)
                {
                    case PlacementType.Wall: min = new Vector3(-w, -h / 2f, -dz); max = new Vector3(w, h / 2f, 0f); break;
                    case PlacementType.Ceiling: min = new Vector3(-w, -h, -dz / 2f); max = new Vector3(w, 0f, dz / 2f); break;
                    default: min = new Vector3(-w, 0f, -dz / 2f); max = new Vector3(w, h, dz / 2f); break;
                }
                if (Slab(o, d, min, max, out float t) && t < bestT) { bestT = t; best = it; }
            }
            return best;
        }

        static bool Slab(Vector3 o, Vector3 d, Vector3 min, Vector3 max, out float tHit)
        {
            float t0 = 0f, t1 = float.MaxValue;
            tHit = 0f;
            for (int a = 0; a < 3; a++)
            {
                if (Mathf.Abs(d[a]) < 1e-8f) { if (o[a] < min[a] || o[a] > max[a]) return false; continue; }
                float ta = (min[a] - o[a]) / d[a], tb = (max[a] - o[a]) / d[a];
                if (ta > tb) (ta, tb) = (tb, ta);
                t0 = Mathf.Max(t0, ta); t1 = Mathf.Min(t1, tb);
                if (t0 > t1) return false;
            }
            tHit = t0;
            return true;
        }

        void Raise()
        {
            if (lighting != null && shell != null)
            {
                var lamps = new List<ILampShade>();
                foreach (var it in items) if (it.instance != null) lamps.AddRange(it.instance.GetComponentsInChildren<LampLight>());
                lighting.PickShadowLamps(lamps, shell.RoomToWorld(new Vector3(shell.FloorCells.Bounds.center.x, 0f, shell.FloorCells.Bounds.center.y)));
            }
            Changed?.Invoke();
        }

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        // the theme is one set of shader globals shared by every builder: a room shown again (a demo tab) puts its own look back
        void OnEnable()
        {
            if (!Initialized) return;
            appliedTheme = null;
            ApplyLook(look);
        }

        void OnDestroy()
        {
            Kill(ghost); Kill(grid);
        }
    }
}
