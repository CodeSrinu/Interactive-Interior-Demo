using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>
    /// The baked room on a shell root: floor and ceiling cells, wall segments with their openings and door swings, and the ceiling height.
    /// Bake reads the CI_Shell_ pieces under this object by name in world space and stores the result in room space: the frame of this
    /// object's position and turn about Y (its scale is baked into the metres). The builder and the cutaway read only the baked data.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Room Shell")]
    public sealed class RoomShell : MonoBehaviour
    {
        const float Join = 0.02f;   // ends closer than this meet

        [SerializeField] CellSet floorCells = new CellSet();
        [SerializeField] CellSet ceilingCells = new CellSet();
        [SerializeField] List<WallSegment> segments = new List<WallSegment>();
        [SerializeField] Renderer[] floorPieces = new Renderer[0];
        [SerializeField] Renderer[] ceilingPieces = new Renderer[0];
        [SerializeField] float ceilingHeight;
        [SerializeField] string bakeHash = "";

        /// <summary>Floor cells (0.25 m) under the floor pieces.</summary>
        public CellSet FloorCells => floorCells;
        /// <summary>Ceiling cells (0.25 m) under the ceiling pieces.</summary>
        public CellSet CeilingCells => ceilingCells;
        /// <summary>Wall segments in order round the room.</summary>
        public IReadOnlyList<WallSegment> Segments => segments;
        /// <summary>Floor piece renderers (the builder swaps their meshes for the floor finish).</summary>
        public IReadOnlyList<Renderer> FloorPieces => floorPieces;
        /// <summary>Ceiling piece renderers (the cutaway turns them to shadows only from above).</summary>
        public IReadOnlyList<Renderer> CeilingPieces => ceilingPieces;
        /// <summary>Height of the ceiling underside above the floor in metres, read from the ceiling pieces (2.65 m at scale 1: the slab sinks
        /// 5 cm into the wall tops); without ceiling pieces, the wall height less that sink.</summary>
        public float CeilingHeight => ceilingHeight;
        /// <summary>Hash of the pieces at the last bake; empty before the first bake.</summary>
        public string BakeHash => bakeHash;
        /// <summary>True once Bake has run.</summary>
        public bool IsBaked => !string.IsNullOrEmpty(bakeHash);

        /// <summary>Rotation of room space in the world.</summary>
        public Quaternion RoomRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        /// <summary>Room-space point to world space.</summary>
        public Vector3 RoomToWorld(Vector3 p) => transform.position + RoomRotation * p;
        /// <summary>World-space point to room space.</summary>
        public Vector3 WorldToRoom(Vector3 p) => Quaternion.Inverse(RoomRotation) * (p - transform.position);
        /// <summary>World-space ray to room space.</summary>
        public Ray WorldToRoom(Ray r) => new Ray(WorldToRoom(r.origin), Quaternion.Inverse(RoomRotation) * r.direction);

        /// <summary>Fills the baked data from the pieces under this object.</summary>
        public void Bake()
        {
            var a = Analyze();
            floorCells = a.floor;
            ceilingCells = a.ceiling;
            segments = a.segments;
            floorPieces = a.floorPieces.ToArray();
            ceilingPieces = a.ceilingPieces.ToArray();
            ceilingHeight = a.ceilingHeight;
            bakeHash = a.hash;
        }

        /// <summary>Problems a buyer should fix, one line each: gaps, corners without a corner piece, openings without a frame, unknown
        /// pieces, and a missing or stale bake. Empty when the shell is fine.</summary>
        public IReadOnlyList<string> Validate()
        {
            var a = Analyze();
            if (!IsBaked) a.problems.Add("The shell is not baked: run Tools > Cozy Interiors > Bake Room Shell.");
            else if (a.hash != bakeHash) a.problems.Add("The pieces changed since the last bake: run Tools > Cozy Interiors > Bake Room Shell.");
            return a.problems;
        }

        /// <summary>True when the shell was never baked or its pieces moved, scaled, appeared or went away since.</summary>
        public bool IsStale() => !IsBaked || Analyze(hashOnly: true).hash != bakeHash;

        // ---------------------------------------------------------------------------------------------------------------------------------

        struct Piece
        {
            public ShellPiece info;
            public string name;
            public Transform t;
            public Vector3 pos, ax, ay, az;   // room space; axes carry the scale
        }

        sealed class Run
        {
            public Vector3 a, b, dir, n;      // centre line ends, direction, inner normal
            public float half, height;
            public List<Piece> walls = new List<Piece>();
            public List<Renderer> pieces = new List<Renderer>();
            public List<Renderer> dado = new List<Renderer>();
            public List<Opening> openings = new List<Opening>();
            public List<bool> needsFill = new List<bool>();
            public WallSegment seg;
        }

        sealed class Analysis
        {
            public CellSet floor = new CellSet(), ceiling = new CellSet();
            public List<WallSegment> segments = new List<WallSegment>();
            public List<Renderer> floorPieces = new List<Renderer>(), ceilingPieces = new List<Renderer>();
            public float ceilingHeight;
            public string hash = "";
            public List<string> problems = new List<string>();
        }

        void Collect(Transform parent, List<Piece> into, List<string> unknown)
        {
            var rot = Quaternion.Inverse(RoomRotation);
            foreach (Transform t in parent)
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (ShellPieces.TryResolve(t.name, out var info))
                {
                    into.Add(new Piece
                    {
                        info = info, name = ShellPieces.ModelName(t.name), t = t, pos = WorldToRoom(t.position),
                        ax = rot * t.TransformVector(Vector3.right), ay = rot * t.TransformVector(Vector3.up), az = rot * t.TransformVector(Vector3.forward),
                    });
                    continue;
                }
                if (ShellPieces.IsShellName(t.name)) { unknown.Add(ShellPieces.ModelName(t.name)); continue; }
                Collect(t, into, unknown);
            }
        }

        static string Hash(List<Piece> pieces)
        {
            unchecked
            {
                ulong h = 14695981039346656037UL;
                void Add(int v) { h ^= (uint)v; h *= 1099511628211UL; }
                // about 3 mm steps; an odd scale keeps grid values (multiples of 0.5 mm) off the rounding edges
                int Q(float v) => Mathf.RoundToInt(v * 337f);
                foreach (var p in pieces)
                {
                    foreach (var c in p.name) Add(c);
                    Add(Q(p.pos.x)); Add(Q(p.pos.y)); Add(Q(p.pos.z));
                    Add(Q(p.ax.x)); Add(Q(p.ax.y)); Add(Q(p.ax.z));
                    Add(Q(p.ay.y)); Add(Q(p.az.x)); Add(Q(p.az.z));
                }
                Add(pieces.Count);
                return h.ToString("x16");
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Room x/z rectangle of a door swing: size.x along the wall centred on u, size.y into the room from the room face.</summary>
        static Rect Swing(WallSegment seg, float u, Vector2 size)
        {
            if (size.x <= 0f) return default;
            var q0 = seg.start + seg.Direction * (u - size.x / 2f);
            var q1 = seg.start + seg.Direction * (u + size.x / 2f) + seg.innerNormal * size.y;
            return Rect.MinMaxRect(Mathf.Min(q0.x, q1.x), Mathf.Min(q0.z, q1.z), Mathf.Max(q0.x, q1.x), Mathf.Max(q0.z, q1.z));
        }
        static string At(Vector3 p) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00})", p.x, p.z);

        static void AddCells(List<Vector2Int> cells, Piece p)
        {
            float s = p.info.length;
            var c0 = p.pos; var c1 = p.pos + p.ax * s; var c2 = p.pos + p.az * s; var c3 = c1 + p.az * s;
            float x0 = Mathf.Min(Mathf.Min(c0.x, c1.x), Mathf.Min(c2.x, c3.x)), x1 = Mathf.Max(Mathf.Max(c0.x, c1.x), Mathf.Max(c2.x, c3.x));
            float z0 = Mathf.Min(Mathf.Min(c0.z, c1.z), Mathf.Min(c2.z, c3.z)), z1 = Mathf.Max(Mathf.Max(c0.z, c1.z), Mathf.Max(c2.z, c3.z));
            for (int i = Mathf.RoundToInt(x0 / CellSet.Size); i < Mathf.RoundToInt(x1 / CellSet.Size); i++)
                for (int j = Mathf.RoundToInt(z0 / CellSet.Size); j < Mathf.RoundToInt(z1 / CellSet.Size); j++)
                    cells.Add(new Vector2Int(i, j));
        }

        Analysis Analyze(bool hashOnly = false)
        {
            var res = new Analysis();
            var pieces = new List<Piece>();
            var unknown = new List<string>();
            Collect(transform, pieces, unknown);
            res.hash = Hash(pieces);
            if (hashOnly) return res;
            foreach (var u in unknown) res.problems.Add($"Unknown shell piece {u}: rename it to a Cozy Interiors piece or move it out of the shell.");

            // floors and ceilings; a floor slab above 1 m is a ceiling (lets a floor slab stand in for a ceiling piece)
            var fc = new List<Vector2Int>(); var cc = new List<Vector2Int>();
            float ceilMin = float.MaxValue;
            foreach (var p in pieces)
            {
                bool ceil = p.info.kind == ShellPieceKind.Ceiling || (p.info.kind == ShellPieceKind.Floor && p.pos.y > 1f);
                if (p.info.kind != ShellPieceKind.Floor && p.info.kind != ShellPieceKind.Ceiling) continue;
                AddCells(ceil ? cc : fc, p);
                foreach (var r in p.t.GetComponentsInChildren<Renderer>())
                {
                    (ceil ? res.ceilingPieces : res.floorPieces).Add(r);
                    // slabs pivot on their top face (floors) or the wall-top plane (ceilings) and their underside is CeilingSink lower
                    if (ceil) ceilMin = Mathf.Min(ceilMin, p.pos.y - ShellPieces.CeilingSink * p.ay.magnitude);
                }
            }
            res.floor = CellSet.From(fc);
            res.ceiling = CellSet.From(cc);
            if (res.floor.Count == 0) res.problems.Add("The shell has no floor pieces.");

            // wall pieces grouped into straight runs: same inner normal, same line, ends touching
            var runs = new List<Run>();
            foreach (var p in pieces)
            {
                if (p.info.kind != ShellPieceKind.Wall) continue;
                var dir = Flat(p.ax).normalized; var n = -Flat(p.az).normalized;
                var a = Flat(p.pos); var b = a + dir * (p.info.length * p.ax.magnitude);
                var run = runs.Find(r => Vector3.Dot(r.n, n) > 0.999f && Mathf.Abs(Vector3.Dot(r.a - a, n)) < Join
                                         && (Vector3.Distance(r.b, a) < Join || Vector3.Distance(r.a, b) < Join));
                if (run == null) runs.Add(run = new Run { a = a, b = b, dir = dir, n = n, half = ShellPieces.HalfThickness * p.az.magnitude, height = ShellPieces.WallHeight * p.ay.magnitude });
                else if (Vector3.Distance(run.b, a) < Join) run.b = b;
                else run.a = a;
                run.walls.Add(p);
            }
            // runs that grew towards each other merge
            for (bool merged = true; merged;)
            {
                merged = false;
                for (int i = 0; i < runs.Count && !merged; i++)
                    for (int j = 0; j < runs.Count && !merged; j++)
                        if (i != j && Vector3.Dot(runs[i].n, runs[j].n) > 0.999f && Vector3.Distance(runs[i].b, runs[j].a) < Join)
                        {
                            runs[i].b = runs[j].b; runs[i].walls.AddRange(runs[j].walls); runs.RemoveAt(j); merged = true;
                        }
            }

            // order round the room: from the lowest start, follow end to start
            runs.Sort((x, y) => x.a.x != y.a.x ? x.a.x.CompareTo(y.a.x) : x.a.z.CompareTo(y.a.z));
            var ordered = new List<Run>();
            var left = new List<Run>(runs);
            while (left.Count > 0)
            {
                var cur = left[0];
                while (cur != null)
                {
                    ordered.Add(cur); left.Remove(cur);
                    var end = cur.b;
                    cur = left.Find(r => Vector3.Distance(r.a, end) < Join);
                }
            }

            // room face lines, openings, swings
            bool Inside(Vector3 p) => res.floor.ContainsPoint(p.x, p.z);
            foreach (var r in ordered)
            {
                float h = r.half;
                bool reflexA = Inside(r.a - r.dir * 0.125f + r.n * 0.125f), reflexB = Inside(r.b + r.dir * 0.125f + r.n * 0.125f);
                var seg = new WallSegment
                {
                    start = r.a + r.n * h + r.dir * (reflexA ? -h : h),
                    end = r.b + r.n * h - r.dir * (reflexB ? -h : h),
                    innerNormal = r.n, height = r.height, halfThickness = h,
                };
                r.seg = seg;
                foreach (var w in r.walls)
                {
                    r.pieces.AddRange(w.t.GetComponentsInChildren<Renderer>());
                    if (!w.info.hasOpening) continue;
                    float sx = w.ax.magnitude, sy = w.ay.magnitude;
                    var p0 = w.pos + w.ax * w.info.hole.xMin;
                    float u0 = Vector3.Dot(Flat(p0) - seg.start, r.dir), v0 = p0.y + w.info.hole.yMin * sy;
                    var o = new Opening { kind = w.info.openingKind, wallRect = new Rect(u0, v0, w.info.hole.width * sx, w.info.hole.height * sy) };
                    o.swing = Swing(seg, o.wallRect.center.x, w.info.swing * sx);
                    r.openings.Add(o);
                    r.needsFill.Add(w.info.needsFill);
                }
            }

            // corners, trims, windows and doors join the side they belong to
            foreach (var p in pieces)
            {
                var rends = p.t.GetComponentsInChildren<Renderer>();
                if (p.info.kind == ShellPieceKind.Corner)
                {
                    var j = Flat(p.pos + p.ax * ShellPieces.HalfThickness + p.az * ShellPieces.HalfThickness);
                    bool any = false;
                    foreach (var r in ordered)
                        if (Vector3.Distance(r.a, j) < 0.05f || Vector3.Distance(r.b, j) < 0.05f) { r.pieces.AddRange(rends); any = true; }
                    if (!any) res.problems.Add($"Corner piece {p.name} at {At(j)} joins no wall.");
                }
                else if (p.info.kind == ShellPieceKind.Trim)
                {
                    var r = ordered.Find(x => Mathf.Abs(x.seg.Distance(Flat(p.pos))) < 0.1f && x.seg.Along(p.pos) > -0.1f && x.seg.Along(p.pos) < x.seg.Length + 0.1f);
                    if (r == null) { res.problems.Add($"Trim {p.name} at {At(p.pos)} is not on a wall."); continue; }
                    r.pieces.AddRange(rends);
                    if (p.info.dado) r.dado.AddRange(rends);
                }
                else if (p.info.kind == ShellPieceKind.Window || p.info.kind == ShellPieceKind.Door)
                {
                    bool placed = false;
                    foreach (var r in ordered)
                    {
                        if (Mathf.Abs(r.seg.Distance(Flat(p.pos)) + r.half) > 0.05f) continue;
                        float u = r.seg.Along(p.pos);
                        int k = r.openings.FindIndex(o => u > o.wallRect.xMin - 0.05f && u < o.wallRect.xMax + 0.05f);
                        if (k < 0) continue;
                        r.openings[k].fill = p.info.id;
                        if (p.info.kind == ShellPieceKind.Door) r.openings[k].swing = Swing(r.seg, r.openings[k].wallRect.center.x, ShellPieces.FillSwing(p.info.id) * p.ax.magnitude);
                        r.pieces.AddRange(rends);
                        placed = true;
                        break;
                    }
                    if (!placed) res.problems.Add($"{p.name} at {At(p.pos)} is not in a wall opening.");
                }
            }

            // gaps and corners: every centre line end meets another, and every meeting has a corner piece unless the walls run straight on
            for (int i = 0; i < ordered.Count; i++)
            {
                var r = ordered[i];
                foreach (var end in new[] { r.a, r.b })
                {
                    var other = ordered.Find(x => x != r && (Vector3.Distance(x.a, end) < Join || Vector3.Distance(x.b, end) < Join));
                    if (other == null) { res.problems.Add($"Wall {i} ends at {At(end)} without meeting another wall: a gap."); continue; }
                    if (end != r.b) continue; // each meeting once
                    bool corner = pieces.Exists(p => p.info.kind == ShellPieceKind.Corner
                        && Vector3.Distance(Flat(p.pos + p.ax * ShellPieces.HalfThickness + p.az * ShellPieces.HalfThickness), end) < 0.05f);
                    if (!corner) res.problems.Add($"Corner at {At(end)} has no corner piece.");
                }
                for (int k = 0; k < r.openings.Count; k++)
                    if (r.needsFill[k] && string.IsNullOrEmpty(r.openings[k].fill))
                        res.problems.Add(string.Format(CultureInfo.InvariantCulture, "The {0} opening on wall {1} at {2:0.00} m has no {0} piece in it (no frame).",
                            r.openings[k].kind == Opening.Kind.Door ? "door" : "window", i, r.openings[k].wallRect.center.x));
            }

            foreach (var r in ordered)
            {
                r.openings.Sort((x, y) => x.wallRect.xMin.CompareTo(y.wallRect.xMin));
                r.seg.pieces = r.pieces.ToArray();
                r.seg.dado = r.dado.ToArray();
                r.seg.openings = r.openings.ToArray();
                res.segments.Add(r.seg);
            }
            // without ceiling pieces the ceiling would sit where the slab goes: sunk into the wall tops
            float wallTop = 0f;
            foreach (var s in res.segments) wallTop = Mathf.Max(wallTop, s.height * (1f - ShellPieces.CeilingSink / ShellPieces.WallHeight));
            res.ceilingHeight = res.ceilingPieces.Count > 0 ? ceilMin : wallTop;
            return res;
        }
    }
}
