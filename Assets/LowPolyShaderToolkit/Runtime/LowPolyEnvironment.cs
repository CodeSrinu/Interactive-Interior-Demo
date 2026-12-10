using System.Collections.Generic;
using UnityEngine;

namespace LowPolyToolkit
{
    /// <summary>Pushes scene-wide palette, snow, wetness and wind shader globals. The most recently enabled instance wins.</summary>
    [ExecuteAlways, DisallowMultipleComponent, AddComponentMenu("Low Poly Toolkit/Low Poly Environment")]
    public sealed class LowPolyEnvironment : MonoBehaviour
    {
        static readonly int PaletteId = Shader.PropertyToID("_LPT_GlobalPalette");
        static readonly int PaletteSetId = Shader.PropertyToID("_LPT_GlobalPaletteSet");
        static readonly int SnowAmountId = Shader.PropertyToID("_LPT_SnowAmount");
        static readonly int SnowColorId = Shader.PropertyToID("_LPT_SnowColor");
        static readonly int WetnessId = Shader.PropertyToID("_LPT_Wetness");
        static readonly int WindId = Shader.PropertyToID("_LPT_WindParams");

        static readonly List<LowPolyEnvironment> Enabled = new List<LowPolyEnvironment>();

        public LowPolyPalette palette;
        public LowPolyPalette blendTarget;
        [Range(0, 1)] public float blend;
        [Range(0, 1)] public float snowAmount;
        public Color snowColor = new Color(0.92f, 0.95f, 1f);
        [Range(0, 1)] public float wetness;
        public Vector2 windDirection = new Vector2(1, 0);
        [Range(0, 2)] public float windStrength = 0.3f;
        [Range(0, 5)] public float windSpeed = 1f;

        Texture2D blendTexture;
        LowPolyPalette lastPalette, lastTarget;
        float lastBlend;
        int lastPaletteVersion, lastTargetVersion;
        bool blendDirty = true;

        public static LowPolyEnvironment Active => Enabled.Count > 0 ? Enabled[Enabled.Count - 1] : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Enabled.RemoveAll(e => e == null); // keeps live instances when Enter Play Mode skips the scene reload

        void OnEnable()
        {
            Enabled.Remove(this);
            Enabled.Add(this);
            blendDirty = true;
            Apply();
        }

        void OnDisable()
        {
            Enabled.Remove(this);
            DestroyBlendTexture();
            var active = Active;
            if (active != null) active.Apply();
            else
            {
                Shader.SetGlobalFloat(PaletteSetId, 0);
                Shader.SetGlobalFloat(SnowAmountId, 0);
                Shader.SetGlobalFloat(WetnessId, 0);
                Shader.SetGlobalVector(WindId, Vector4.zero);
            }
        }

        void OnDestroy() => DestroyBlendTexture();

        void OnValidate()
        {
            blendDirty = true; // palette colors may have been edited
            Apply();
        }

        void Update() => Apply();

        public void Apply()
        {
            if (this != Active) return;

            Texture tex = null;
            if (palette != null)
            {
                tex = palette.Texture; // never cached: the palette may rebuild it
                if (blendTarget != null && blend > 0f)
                {
                    bool created = blendTexture == null;
                    if (created) blendTexture = NewBlendTexture();
                    if (created || blendDirty || palette != lastPalette || blendTarget != lastTarget || blend != lastBlend
                        || palette.Version != lastPaletteVersion || blendTarget.Version != lastTargetVersion)
                    {
                        LowPolyPalette.BlendInto(palette, blendTarget, blend, blendTexture);
                        lastPalette = palette; lastTarget = blendTarget; lastBlend = blend; blendDirty = false;
                        lastPaletteVersion = palette.Version; lastTargetVersion = blendTarget.Version;
                    }
                    tex = blendTexture;
                }
            }
            // palette == null: texture global left as-is because shaders gate on _LPT_GlobalPaletteSet.
            if (tex != null) Shader.SetGlobalTexture(PaletteId, tex);
            Shader.SetGlobalFloat(PaletteSetId, tex != null ? 1f : 0f);

            Shader.SetGlobalFloat(SnowAmountId, snowAmount);
            Shader.SetGlobalColor(SnowColorId, snowColor);
            Shader.SetGlobalFloat(WetnessId, wetness);
            Vector2 dir = windDirection.sqrMagnitude > 1e-8f ? windDirection.normalized : Vector2.zero;
            Shader.SetGlobalVector(WindId, new Vector4(dir.x, dir.y, windStrength, windSpeed));
        }

        static Texture2D NewBlendTexture() =>
            new Texture2D(LowPolyPalette.GridSize, LowPolyPalette.GridSize, TextureFormat.RGBA32, false, false)
            {
                name = "LPT_BlendRuntime",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

        void DestroyBlendTexture()
        {
            if (blendTexture == null) return;
            if (Application.isPlaying) Destroy(blendTexture); else DestroyImmediate(blendTexture);
            blendTexture = null;
        }
    }
}
