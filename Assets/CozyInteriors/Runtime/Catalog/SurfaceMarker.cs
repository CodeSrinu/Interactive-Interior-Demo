using UnityEngine;

namespace CozyInteriors
{
    /// <summary>A surface other items stand on: index into the record's surface list, rect on the x/z plane in item space and height above
    /// the pivot. Shares its object with a thin trigger box collider at the same place.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Surface Marker")]
    public class SurfaceMarker : MonoBehaviour
    {
        /// <summary>Index into the model record's surface list.</summary>
        public int index;
        /// <summary>Surface rectangle on the x/z plane in item space, in metres.</summary>
        public Rect rect;
        /// <summary>Height of the surface above the pivot in metres.</summary>
        public float height;
    }
}
