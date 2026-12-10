using System;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>How the builder places an item.</summary>
    public enum PlacementType { Floor, Rug, Wall, Surface, Ceiling, Shell }

    /// <summary>A box other items can stand on, in item space: rect on the x/z plane at height above the pivot.</summary>
    [Serializable]
    public struct SurfaceInfo
    {
        /// <summary>Surface rectangle on the x/z plane in item space, in metres.</summary>
        public Rect rect;
        /// <summary>Height of the surface above the pivot in metres.</summary>
        public float height;
    }

    /// <summary>One catalogue item, generated from its model record.</summary>
    [Serializable]
    public class CatalogEntry
    {
        /// <summary>Stable id, the model name (CI_Room_Name). Saved layouts refer to it.</summary>
        public string id;
        /// <summary>Name shown in the builder UI.</summary>
        public string displayName;
        /// <summary>Room tag (Shell, Bedroom, Kitchen, Living, Bakery, Cafe, Office, Bathroom, Kids, Decor).</summary>
        public string room;
        /// <summary>Function tag, for example "bed" or "wall clock".</summary>
        public string function;
        /// <summary>How the builder places the item.</summary>
        public PlacementType placement;
        /// <summary>Floor item that sits flush against a wall.</summary>
        public bool wallBacked;
        /// <summary>Width (x) and depth (z) in metres.</summary>
        public Vector2 footprint;
        /// <summary>Height in metres.</summary>
        public float height;
        /// <summary>Surfaces other items can stand on; empty when there are none.</summary>
        public SurfaceInfo[] surfaces;
        /// <summary>Catalogue icon, 128 x 128.</summary>
        public Texture2D icon;
        /// <summary>The prefab the builder places.</summary>
        public GameObject prefab;
    }
}
