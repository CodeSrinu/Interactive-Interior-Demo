using System;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>One straight side of a baked room. Points are in room space on the floor; start and end are the ends of the room face of the
    /// wall (inner corners), so a wall-backed item touches the wall when its back lies on the line between them.</summary>
    [Serializable]
    public sealed class WallSegment
    {
        /// <summary>Start of the room face line, at floor height.</summary>
        public Vector3 start;
        /// <summary>End of the room face line, at floor height.</summary>
        public Vector3 end;
        /// <summary>Unit normal of the room face, pointing into the room.</summary>
        public Vector3 innerNormal;
        /// <summary>Wall height in metres.</summary>
        public float height;
        /// <summary>Half the wall thickness: the centre line lies this far behind the room face.</summary>
        public float halfThickness;
        /// <summary>Everything that belongs to this side: wall pieces, corner posts (shared with the next side), trims, windows and doors.</summary>
        public Renderer[] pieces = new Renderer[0];
        /// <summary>Dado rail trims on this side; the builder shows them only with a finish that has the rail.</summary>
        public Renderer[] dado = new Renderer[0];
        /// <summary>Holes in this side, sorted along the segment.</summary>
        public Opening[] openings = new Opening[0];

        /// <summary>Unit direction from start to end.</summary>
        public Vector3 Direction => (end - start).normalized;

        /// <summary>Length of the room face in metres.</summary>
        public float Length => Vector3.Distance(start, end);

        /// <summary>Metres along the room face from start to the projection of a room-space point.</summary>
        public float Along(Vector3 p) => Vector3.Dot(p - start, Direction);

        /// <summary>Signed distance of a room-space point in front of the room face (positive inside the room).</summary>
        public float Distance(Vector3 p) => Vector3.Dot(p - start, innerNormal);

        /// <summary>Room-space point on the room face, u metres along it and v metres up.</summary>
        public Vector3 Point(float u, float v) => start + Direction * u + Vector3.up * v;

        /// <summary>Yaw in degrees that turns an item's back (+Z) to this wall.</summary>
        public int FacingYaw => ((Mathf.RoundToInt(Mathf.Atan2(-innerNormal.x, -innerNormal.z) * Mathf.Rad2Deg / 90f) * 90) % 360 + 360) % 360;
    }
}
