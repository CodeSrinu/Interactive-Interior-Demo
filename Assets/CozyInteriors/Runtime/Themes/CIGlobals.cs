using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Pack shader globals. Every Cozy Interiors shader reads these, never per material values.</summary>
    public static class CIGlobals
    {
        /// <summary>Length of the pattern period and finish arrays.</summary>
        public const int Slots = 16;

        /// <summary>Shader id of _CI_ThemePalette, the theme on screen.</summary>
        public static readonly int ThemePalette = Shader.PropertyToID("_CI_ThemePalette");
        /// <summary>Shader id of _CI_ThemePaletteNext, the theme being faded to.</summary>
        public static readonly int ThemePaletteNext = Shader.PropertyToID("_CI_ThemePaletteNext");
        /// <summary>Shader id of _CI_ThemeBlend, 0 to 1 between the two palettes.</summary>
        public static readonly int ThemeBlend = Shader.PropertyToID("_CI_ThemeBlend");
        /// <summary>Shader id of _CI_PatternArray, the pattern slices.</summary>
        public static readonly int PatternArray = Shader.PropertyToID("_CI_PatternArray");
        /// <summary>Shader id of _CI_PatternPeriods, metres per pattern slice.</summary>
        public static readonly int PatternPeriods = Shader.PropertyToID("_CI_PatternPeriods");
        /// <summary>Shader id of _CI_Finishes, the wall finish rows.</summary>
        public static readonly int Finishes = Shader.PropertyToID("_CI_Finishes");
        /// <summary>Shader id of _CI_LampLevel, the lamp brightness of the preset.</summary>
        public static readonly int LampLevel = Shader.PropertyToID("_CI_LampLevel");

        static readonly float[] periodBuffer = new float[Slots];
        static readonly Vector4[] finishBuffer = new Vector4[Slots];
        // A shader global does not keep its texture loaded: Resources.UnloadUnusedAssets, which every Single scene load runs, unloads a
        // palette or pattern array nothing else references. Static fields count as references, so these keep the bound textures alive.
        static Object heldPalette, heldPaletteNext, heldOwner, heldOwnerNext;
        static Texture2DArray heldPatterns;

        /// <summary>The one setter for the two theme palette globals and the blend. It holds both textures, and the objects that own them
        /// (a LowPolyPalette destroys its runtime texture when it is unloaded), so a scene load cannot unload what is bound.</summary>
        public static void SetPalettes(Texture current, Texture next, float blend, Object currentOwner = null, Object nextOwner = null)
        {
            heldPalette = current; heldPaletteNext = next; heldOwner = currentOwner; heldOwnerNext = nextOwner;
            Shader.SetGlobalTexture(ThemePalette, current);
            Shader.SetGlobalTexture(ThemePaletteNext, next);
            Shader.SetGlobalFloat(ThemeBlend, blend);
        }

        /// <summary>
        /// Honey palette on both theme slots, no blend, lamps at full level, pattern array, periods (metres per slice)
        /// and finishes (per finish: upper zone row then lower zone row of slice, cell A, cell B, strength).
        /// Arrays shorter than 16 are padded: periods with 0.5 m, finishes with zero rows.
        /// </summary>
        public static void SetDefaults(Texture2D honey, Texture2DArray patterns, float[] periods, Vector4[] finishes)
        {
            SetPalettes(honey, honey, 0);
            Shader.SetGlobalFloat(LampLevel, 1);
            if (patterns != null) { heldPatterns = patterns; Shader.SetGlobalTexture(PatternArray, patterns); }
            SetPeriods(periods);
            SetFinishes(finishes);
        }

        /// <summary>Pattern period per slice in metres; missing or non positive entries become 0.5 m.</summary>
        public static void SetPeriods(float[] periods)
        {
            for (int i = 0; i < Slots; i++)
                periodBuffer[i] = periods != null && i < periods.Length && periods[i] > 0 ? periods[i] : 0.5f;
            Shader.SetGlobalFloatArray(PatternPeriods, periodBuffer);
        }

        /// <summary>Wall finish rows; finish i uses rows 2i (upper zone) and 2i + 1 (lower zone).</summary>
        public static void SetFinishes(Vector4[] finishes)
        {
            for (int i = 0; i < Slots; i++)
                finishBuffer[i] = finishes != null && i < finishes.Length ? finishes[i] : Vector4.zero;
            Shader.SetGlobalVectorArray(Finishes, finishBuffer);
        }

        /// <summary>Loads Resources/CI_Defaults before the first scene and on editor load; does nothing when the asset is missing.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        public static void LoadDefaults()
        {
            var d = Resources.Load<CIDefaults>("CI_Defaults");
            if (d != null) SetDefaults(d.honey, d.patterns, d.periods, d.finishes);
        }
    }
}
