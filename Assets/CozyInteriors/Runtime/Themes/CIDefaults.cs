using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Shader globals used when no ThemeController is in the scene. Loaded from Resources/CI_Defaults.</summary>
    public class CIDefaults : ScriptableObject
    {
        /// <summary>Honey palette texture, bound when no ThemeController is in the scene.</summary>
        public Texture2D honey;
        /// <summary>The 16 pattern slices.</summary>
        public Texture2DArray patterns;
        /// <summary>Tile period in metres of each pattern slice.</summary>
        public float[] periods = new float[CIGlobals.Slots];
        /// <summary>Wall finish rows, two per finish: upper zone, then lower zone.</summary>
        public Vector4[] finishes = new Vector4[CIGlobals.Slots];
    }
}
