using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>An item in the room. Floor, Rug, Wall and Ceiling items keep their pivot in room space; a Surface item keeps it in its parent
    /// surface frame (the parent's item space raised to the surface, so y is 0 on the surface), so it moves and turns with the parent.</summary>
    public sealed class PlacedItem
    {
        /// <summary>The catalogue entry of the item.</summary>
        public CatalogEntry entry { get; internal set; }
        /// <summary>Pivot: room space, or the parent surface frame for a Surface item.</summary>
        public Vector3 position { get; internal set; }
        /// <summary>Turn about Y in degrees (multiples of 90, or of 15 on a surface).</summary>
        public int rotation { get; internal set; }
        /// <summary>The item this one stands on, or null.</summary>
        public PlacedItem parent { get; internal set; }
        /// <summary>Index into the parent's surface list.</summary>
        public int surface { get; internal set; }
        /// <summary>Wall segment of a Wall item, else -1.</summary>
        public int wall { get; internal set; } = -1;
        /// <summary>True for an item loaded where it breaks a placement rule; it shows a red outline until it is moved.</summary>
        public bool invalid { get; internal set; }
        /// <summary>The scene object, or null while the item is not in the scene.</summary>
        public GameObject instance { get; internal set; }
        internal GameObject marker;

        /// <summary>How the item is placed (from its catalogue entry).</summary>
        public PlacementType Type => entry.placement;

        internal PlacedItem() { }

        /// <summary>A candidate for Validity.Check. The builder makes its own items; changes to placed items go through the builder so they can be undone.</summary>
        public PlacedItem(CatalogEntry entry, Vector3 position, int rotation = 0, PlacedItem parent = null, int surface = 0, int wall = -1)
        {
            this.entry = entry; this.position = position; this.rotation = rotation; this.parent = parent; this.surface = surface; this.wall = wall;
        }

        internal void CopyPose(PlacedItem o)
        {
            position = o.position; rotation = o.rotation; parent = o.parent; surface = o.surface; wall = o.wall;
        }
    }

    /// <summary>Snap rules (spec "Grid and scale"). Every input and output is in room space except SnapSurface, which works in the parent
    /// surface frame.</summary>
    public static class Placement
    {
        /// <summary>Rounds v to the nearest multiple of step.</summary>
        public static float Snap(float v, float step) => Mathf.Round(v / step) * step;

        /// <summary>Degrees in 0 to 359.</summary>
        public static int Wrap(int deg) => (deg % 360 + 360) % 360;

        /// <summary>Axis-aligned rectangle of a footprint (width x, depth z) turned by yaw degrees round its centre.</summary>
        public static Rect Footprint(Vector2 centre, Vector2 size, int yaw)
        {
            yaw = Wrap(yaw);
            float w, d;
            if (yaw % 90 == 0)
            {
                bool swap = yaw == 90 || yaw == 270;
                w = swap ? size.y : size.x; d = swap ? size.x : size.y;
            }
            else
            {
                float r = yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(r)), s = Mathf.Abs(Mathf.Sin(r));
                w = size.x * c + size.y * s; d = size.x * s + size.y * c;
            }
            return new Rect(centre.x - w / 2f, centre.y - d / 2f, w, d);
        }

        /// <summary>Footprint rectangle of an item in its own frame: room x/z, or the parent surface frame for a Surface item.</summary>
        public static Rect Footprint(PlacedItem it) => Footprint(new Vector2(it.position.x, it.position.z), it.entry.footprint, it.rotation);

        /// <summary>Pivot pose of an item in room space (Surface items through their parents).</summary>
        public static Pose RoomPose(PlacedItem it)
        {
            var rot = Quaternion.Euler(0f, it.rotation, 0f);
            if (it.parent == null) return new Pose(it.position, rot);
            var pp = RoomPose(it.parent);
            var surfaces = it.parent.entry.surfaces;
            float h = surfaces != null && it.surface >= 0 && it.surface < surfaces.Length ? surfaces[it.surface].height : 0f;
            return new Pose(pp.position + pp.rotation * (it.position + Vector3.up * h), pp.rotation * rot);
        }

        /// <summary>Floor and Rug snap: 0.25 m grid and 90 degree turns; a wall-backed item whose back comes within 0.3 m of a wall turns to it,
        /// sits flush, slides in 0.05 m steps and snaps its side edges to a corner or a wall-backed neighbour within 0.1 m.</summary>
        public static Pose SnapFloor(Vector3 hit, CatalogEntry e, int rot, RoomShell s, IReadOnlyList<PlacedItem> placed)
        {
            if (e.wallBacked && e.placement == PlacementType.Floor)
            {
                float w = e.footprint.x, d = e.footprint.y;
                int best = -1; float bestRank = float.MaxValue;
                for (int k = 0; k < s.Segments.Count; k++)
                {
                    var seg = s.Segments[k];
                    float u = seg.Along(hit), dist = seg.Distance(hit);
                    // the hit must be over the room face itself, so an extension of a wall past its corner never wins
                    if (u < 0f || u > seg.Length || seg.Length < w - BuilderSettings.Tolerance || dist < -seg.halfThickness * 2f || dist - d / 2f > BuilderSettings.FlushDistance) continue;
                    float rank = Mathf.Abs(dist) + (dist < 0f ? 1f : 0f); // in front of the face before behind it
                    if (rank < bestRank) { bestRank = rank; best = k; }
                }
                if (best >= 0)
                {
                    var seg = s.Segments[best];
                    float len = seg.Length;
                    int yaw = seg.FacingYaw;
                    float a = Snap(seg.Along(hit), BuilderSettings.WallStep) - w / 2f;
                    float shift = 0f, bestD = BuilderSettings.EdgeSnap + 1e-4f;
                    void Try(float edge) { float dd = Mathf.Abs(edge - a); if (dd < bestD) { bestD = dd; shift = edge - a; } }
                    Try(0f);
                    Try(len - w);
                    for (int i = 0; i < placed.Count; i++)
                    {
                        var o = placed[i];
                        if (o.parent != null || !o.entry.wallBacked || o.entry.placement != PlacementType.Floor || Wrap(o.rotation) != yaw) continue;
                        if (Mathf.Abs(seg.Distance(o.position) - o.entry.footprint.y / 2f) > BuilderSettings.Tolerance) continue;
                        float ow = o.entry.footprint.x, oa = seg.Along(o.position) - ow / 2f;
                        Try(oa + ow);
                        Try(oa - w);
                    }
                    float uc = Mathf.Clamp(a + shift, 0f, len - w) + w / 2f; // no overhang past the wall ends
                    var p = seg.start + seg.Direction * uc + seg.innerNormal * (d / 2f);
                    p.y = 0f;
                    return new Pose(p, Quaternion.Euler(0f, yaw, 0f));
                }
            }
            return new Pose(new Vector3(Snap(hit.x, BuilderSettings.Grid), 0f, Snap(hit.z, BuilderSettings.Grid)),
                            Quaternion.Euler(0f, Wrap(Mathf.RoundToInt(rot / 90f) * 90), 0f));
        }

        /// <summary>Wall snap: the nearest segment under the hit, 0.25 m grid along it (room grid) and up it, pivot height kept between 0.3 and
        /// 2.4 m, back on the room face. segment is -1 when no wall is near.</summary>
        public static Pose SnapWall(Vector3 hit, CatalogEntry e, RoomShell s, out int segment)
        {
            segment = -1;
            float bestAbs = 0.5f;
            for (int k = 0; k < s.Segments.Count; k++)
            {
                var seg = s.Segments[k];
                float u = seg.Along(hit), dist = Mathf.Abs(seg.Distance(hit));
                if (u < -0.01f || u > seg.Length + 0.01f || dist >= bestAbs) continue;
                bestAbs = dist; segment = k;
            }
            if (segment < 0) return new Pose(hit, Quaternion.identity);
            var sg = s.Segments[segment];
            float offset = Vector3.Dot(sg.start, sg.Direction);
            float along = Snap(sg.Along(hit) + offset, BuilderSettings.Grid) - offset;
            float v = Mathf.Clamp(Snap(hit.y, BuilderSettings.Grid), BuilderSettings.WallMin, BuilderSettings.WallMax);
            return new Pose(sg.Point(along, v), Quaternion.Euler(0f, sg.FacingYaw, 0f));
        }

        /// <summary>Surface snap in the parent surface frame: 0.05 m lattice, 15 degree turns, y 0 on the surface.</summary>
        public static Pose SnapSurface(Vector3 local, CatalogEntry e, int rot)
        {
            int yaw = Wrap(Mathf.RoundToInt(rot / (float)BuilderSettings.SurfaceTurn) * BuilderSettings.SurfaceTurn);
            return new Pose(new Vector3(Snap(local.x, BuilderSettings.SurfaceStep), 0f, Snap(local.z, BuilderSettings.SurfaceStep)), Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Ceiling snap: 0.25 m grid at the ceiling height, 90 degree turns.</summary>
        public static Pose SnapCeiling(Vector3 hit, CatalogEntry e, int rot, RoomShell s) =>
            new Pose(new Vector3(Snap(hit.x, BuilderSettings.Grid), s.CeilingHeight, Snap(hit.z, BuilderSettings.Grid)),
                     Quaternion.Euler(0f, Wrap(Mathf.RoundToInt(rot / 90f) * 90), 0f));

        /// <summary>Yaw of a snapped pose in whole degrees.</summary>
        public static int Yaw(Pose p) => Wrap(Mathf.RoundToInt(p.rotation.eulerAngles.y));
    }
}
