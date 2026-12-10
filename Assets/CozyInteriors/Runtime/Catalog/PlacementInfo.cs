using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Placement data of a pack prefab, copied from its model record.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Placement Info")]
    public class PlacementInfo : MonoBehaviour
    {
        /// <summary>How the builder places the item.</summary>
        public PlacementType placement;
        /// <summary>Floor item that sits flush against a wall.</summary>
        public bool wallBacked;
        /// <summary>Width (x) and depth (z) in metres.</summary>
        public Vector2 footprint;
        /// <summary>Function tag, for example "bed" or "wall clock".</summary>
        public string function;
    }
}
