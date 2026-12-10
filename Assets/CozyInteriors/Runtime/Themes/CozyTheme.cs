using LowPolyToolkit;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>One colour theme: a toolkit palette (64 cells, alpha is smoothness) and its 8 x 8 texture, bound to _CI_ThemePalette.
    /// LowPolyPalette is sealed, so the theme wraps it; both live as sub-assets of the theme asset.</summary>
    [CreateAssetMenu(menuName = "Cozy Interiors/Theme", fileName = "CI_Theme")]
    public class CozyTheme : ScriptableObject
    {
        /// <summary>Theme name shown in the UI and written to layouts (Honey, Sage, Walnut, Linen).</summary>
        public string displayName;

        /// <summary>The 64 colours (sRGB, alpha is smoothness).</summary>
        public LowPolyPalette palette;

        /// <summary>8 x 8 texture, point filtered, no mipmaps, cell = row * 8 + column with row 0 at the bottom.</summary>
        public Texture2D texture;
    }
}
