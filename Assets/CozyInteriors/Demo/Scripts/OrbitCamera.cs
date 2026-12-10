using UnityEngine;

namespace CozyInteriors.Demo
{
    /// <summary>Demo camera: orbits a target point at a yaw, pitch and distance. Starts on the cutaway view of a room.</summary>
    [AddComponentMenu("Cozy Interiors/Demo/Orbit Camera")]
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCamera : MonoBehaviour
    {
        /// <summary>World point the camera looks at.</summary>
        public Vector3 target;
        /// <summary>Turn round the target in degrees (-45 looks at the far corner of a demo room).</summary>
        public float yaw = -45f;
        /// <summary>Angle down to the target in degrees.</summary>
        public float pitch = 35f;
        /// <summary>Distance to the target in metres.</summary>
        public float distance = 12f;
        /// <summary>Closest and farthest zoom.</summary>
        public float minDistance = 2f, maxDistance = 40f;
        /// <summary>Share of the frame width the room box takes in the cutaway view.</summary>
        public const float CutawayFill = 0.92f;
        /// <summary>Most of the frame height the room box may take in the cutaway view.</summary>
        public const float CutawayHeight = 0.95f;
        /// <summary>Degrees per pixel of mouse drag.</summary>
        public float dragSpeed = 0.25f;

        /// <summary>Turns the camera by a mouse drag in pixels.</summary>
        public void Orbit(Vector2 pixels)
        {
            yaw += pixels.x * dragSpeed;
            pitch = Mathf.Clamp(pitch - pixels.y * dragSpeed, 5f, 85f);
            Apply();
        }

        /// <summary>Zooms in for positive steps, out for negative ones.</summary>
        public void Zoom(float steps)
        {
            distance = Mathf.Clamp(distance * Mathf.Pow(0.88f, steps), minDistance, maxDistance);
            Apply();
        }

        /// <summary>Spec cutaway view of a room: yaw 45 degrees to its far corner, pitch 35, vertical FOV 32, the room box at fill of the frame
        /// width.</summary>
        public void Frame(RoomShell shell, float fill = CutawayFill)
        {
            var cam = GetComponent<Camera>();
            var b = shell.FloorCells.Bounds;
            float w = b.xMax, d = b.yMax;
            cam.fieldOfView = 32f;
            yaw = shell.RoomRotation.eulerAngles.y - 45f;
            pitch = 35f;
            target = shell.RoomToWorld(new Vector3(w / 2f, 1.2f, d / 2f));
            var corners = new Vector3[8];
            int n = 0;
            foreach (var x in new[] { 0f, w }) foreach (var y in new[] { 0f, ShellPieces.WallHeight }) foreach (var z in new[] { 0f, d })
                corners[n++] = shell.RoomToWorld(new Vector3(x, y, z));
            for (int pass = 0; pass < 3; pass++)
            {
                float lo = 1f, hi = 80f;
                for (int i = 0; i < 40; i++)
                {
                    distance = (lo + hi) / 2f;
                    Apply();
                    Extent(cam, corners, out var x0, out var x1, out var y0, out var y1);
                    if (x1 - x0 > fill || y1 - y0 > CutawayHeight) lo = distance; else hi = distance;
                }
                distance = lo;
                Apply();
                Extent(cam, corners, out var a0, out var a1, out var b0, out var b1);
                target += cam.ViewportToWorldPoint(new Vector3((a0 + a1) / 2f, (b0 + b1) / 2f, distance)) - cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, distance));
            }
            Apply();
        }

        static void Extent(Camera cam, Vector3[] pts, out float x0, out float x1, out float y0, out float y1)
        {
            x0 = y0 = float.MaxValue; x1 = y1 = float.MinValue;
            foreach (var p in pts)
            {
                var v = cam.WorldToViewportPoint(p);
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
        }

        /// <summary>Puts the camera where yaw, pitch, distance and target say.</summary>
        public void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target - rot * Vector3.forward * distance, rot);
        }

        void LateUpdate() => Apply();
    }
}
