using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Result of a placement check; reason is one plain line when ok is false.</summary>
    public struct ValidityResult
    {
        /// <summary>True when the placement is allowed.</summary>
        public bool ok;
        /// <summary>Why it is not, one of the Validity reason constants; null when ok.</summary>
        public string reason;
        /// <summary>An allowed placement.</summary>
        public static readonly ValidityResult Ok = new ValidityResult { ok = true };
        /// <summary>A refused placement with its reason.</summary>
        public static ValidityResult Blocked(string reason) => new ValidityResult { ok = false, reason = reason };
    }

    /// <summary>Placement rules against the baked shell (spec "Builder" rule 4). Exact footprint rectangles, 1 mm tolerance, no allocation.</summary>
    public static class Validity
    {
        /// <summary>Floor or rug footprint leaves the floor cells.</summary>
        public const string OutsideRoom = "Outside the room.";
        /// <summary>Footprint reaches into a wall.</summary>
        public const string InWall = "Into a wall.";
        /// <summary>Footprint is in a door swing.</summary>
        public const string InSwing = "In a door swing.";
        /// <summary>Overlaps an item of the same layer (floor or ceiling).</summary>
        public const string Overlap = "Overlaps another item.";
        /// <summary>Rug overlaps another rug.</summary>
        public const string OverlapRug = "Overlaps another rug.";
        /// <summary>Wall item without a valid wall segment.</summary>
        public const string NoWall = "Not on a wall.";
        /// <summary>Wall item runs past its wall, above the ceiling or off its face.</summary>
        public const string OffWall = "Off the wall.";
        /// <summary>Wall item is in a window or door opening or its 0.05 m margin.</summary>
        public const string InOpening = "In a window or door opening.";
        /// <summary>Wall item overlaps another wall item on the same segment.</summary>
        public const string OverlapWall = "Overlaps another wall item.";
        /// <summary>Surface item without a valid parent surface.</summary>
        public const string NoSurface = "Not on a surface.";
        /// <summary>Surface item overhangs its surface or overlaps an item on it.</summary>
        public const string OffSurface = "Does not fit on the surface.";
        /// <summary>Ceiling item leaves the ceiling cells.</summary>
        public const string OutsideCeiling = "Outside the ceiling.";
        /// <summary>Shell pieces are not builder items.</summary>
        public const string NotPlaceable = "Shell pieces are placed in the editor.";

        static readonly List<Rect> used = new List<Rect>(32);

        /// <summary>True when the rectangles overlap by more than 1 mm on both axes.</summary>
        public static bool Overlaps(Rect a, Rect b)
        {
            const float t = BuilderSettings.Tolerance;
            return a.xMin < b.xMax - t && b.xMin < a.xMax - t && a.yMin < b.yMax - t && b.yMin < a.yMax - t;
        }

        /// <summary>Room x/z rectangle a wall occupies behind its room face.</summary>
        public static Rect WallBand(WallSegment s)
        {
            var back = -s.innerNormal * (2f * s.halfThickness);
            var a = s.start; var b = s.end; var c = a + back; var d = b + back;
            float x0 = Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)), x1 = Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x));
            float z0 = Mathf.Min(Mathf.Min(a.z, b.z), Mathf.Min(c.z, d.z)), z1 = Mathf.Max(Mathf.Max(a.z, b.z), Mathf.Max(c.z, d.z));
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }

        /// <summary>Checks a candidate against the shell and the placed items (the candidate itself is skipped if it is in the list).</summary>
        public static ValidityResult Check(PlacedItem c, RoomShell s, IReadOnlyList<PlacedItem> placed)
        {
            switch (c.entry.placement)
            {
                case PlacementType.Floor:
                case PlacementType.Rug:
                {
                    var r = Placement.Footprint(c);
                    if (!s.FloorCells.ContainsRect(r)) return ValidityResult.Blocked(OutsideRoom);
                    for (int k = 0; k < s.Segments.Count; k++)
                    {
                        var seg = s.Segments[k];
                        if (Overlaps(r, WallBand(seg))) return ValidityResult.Blocked(InWall);
                        for (int o = 0; o < seg.openings.Length; o++)
                            if (seg.openings[o].HasSwing && Overlaps(r, seg.openings[o].swing)) return ValidityResult.Blocked(InSwing);
                    }
                    for (int i = 0; i < placed.Count; i++)
                    {
                        var p = placed[i];
                        if (p == c || p.parent != null || p.entry.placement != c.entry.placement) continue;
                        if (Overlaps(r, Placement.Footprint(p))) return ValidityResult.Blocked(c.entry.placement == PlacementType.Rug ? OverlapRug : Overlap);
                    }
                    return ValidityResult.Ok;
                }
                case PlacementType.Wall:
                {
                    if (c.wall < 0 || c.wall >= s.Segments.Count) return ValidityResult.Blocked(NoWall);
                    var seg = s.Segments[c.wall];
                    var r = WallRect(c, seg);
                    const float t = BuilderSettings.Tolerance;
                    if (Mathf.Abs(seg.Distance(c.position)) > 0.01f || r.xMin < -t || r.xMax > seg.Length + t || r.yMin < -t || r.yMax > Mathf.Min(seg.height, s.CeilingHeight) + t)
                        return ValidityResult.Blocked(OffWall);
                    for (int o = 0; o < seg.openings.Length && !HangsOverOpenings(c.entry); o++)
                    {
                        var h = seg.openings[o].wallRect;
                        var m = Rect.MinMaxRect(h.xMin - BuilderSettings.OpeningMargin, h.yMin - BuilderSettings.OpeningMargin,
                                                h.xMax + BuilderSettings.OpeningMargin, h.yMax + BuilderSettings.OpeningMargin);
                        if (Overlaps(r, m)) return ValidityResult.Blocked(InOpening);
                    }
                    for (int i = 0; i < placed.Count; i++)
                    {
                        var p = placed[i];
                        if (p == c || p.entry.placement != PlacementType.Wall || p.wall != c.wall) continue;
                        if (Overlaps(r, WallRect(p, seg))) return ValidityResult.Blocked(OverlapWall);
                    }
                    return ValidityResult.Ok;
                }
                case PlacementType.Surface:
                {
                    var par = c.parent;
                    if (par == null || par.entry.surfaces == null || c.surface < 0 || c.surface >= par.entry.surfaces.Length) return ValidityResult.Blocked(NoSurface);
                    used.Clear();
                    for (int i = 0; i < placed.Count; i++)
                    {
                        var p = placed[i];
                        if (p != c && p.parent == par && p.surface == c.surface) used.Add(Placement.Footprint(p));
                    }
                    return SurfacePacking.Fits(par.entry.surfaces[c.surface].rect, used, Placement.Footprint(c)) ? ValidityResult.Ok : ValidityResult.Blocked(OffSurface);
                }
                case PlacementType.Ceiling:
                {
                    var r = Placement.Footprint(c);
                    if (!s.CeilingCells.ContainsRect(r)) return ValidityResult.Blocked(OutsideCeiling);
                    for (int i = 0; i < placed.Count; i++)
                    {
                        var p = placed[i];
                        if (p == c || p.entry.placement != PlacementType.Ceiling) continue;
                        if (Overlaps(r, Placement.Footprint(p))) return ValidityResult.Blocked(Overlap);
                    }
                    return ValidityResult.Ok;
                }
                default:
                    return ValidityResult.Blocked(NotPlaceable);
            }
        }

        /// <summary>True for wall items that hang over windows and doors (function curtain or blind): they may overlap an opening, never
        /// another wall item.</summary>
        public static bool HangsOverOpenings(CatalogEntry e) =>
            e != null && e.function != null && (e.function.Contains("curtain") || e.function.Contains("blind"));

        /// <summary>Wall item rectangle on its segment: x along the room face, y up; the pivot is the back centre.</summary>
        public static Rect WallRect(PlacedItem it, WallSegment seg)
        {
            float u = seg.Along(it.position), w = it.entry.footprint.x, h = it.entry.height;
            return new Rect(u - w / 2f, it.position.y - h / 2f, w, h);
        }
    }
}
