using System;
using LowPolyToolkit;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>
    /// Sets the pack theme globals and fades between palettes by driving _CI_ThemeBlend; the shader mixes the two textures.
    /// Takes any LowPolyPalette; a CozyTheme passes its palette sub-asset. Idle outside a fade.
    /// </summary>
    [AddComponentMenu("Cozy Interiors/Theme Controller")]
    public sealed class ThemeController : MonoBehaviour
    {
        /// <summary>The themes; the first one is shown on enable.</summary>
        public LowPolyPalette[] themes = new LowPolyPalette[0];

        /// <summary>The theme shown, or the one being faded to.</summary>
        public LowPolyPalette Current { get; private set; }

        /// <summary>Raised once per SetTheme call, with the new theme, when the fade starts.</summary>
        public event Action<LowPolyPalette> ThemeChanged;

        float elapsed, duration;
        bool fading, fromScratch;
        LowPolyPalette fromPal;
        Texture2D scratch; // holds the colour on screen when a fade is interrupted
        readonly Color[] fromBuf = new Color[LowPolyPalette.ColorCount];

        void OnEnable()
        {
            if (Current == null && themes != null && themes.Length > 0 && themes[0] != null) Show(themes[0]);
            enabled = fading;
        }

        /// <summary>Fades to a palette over the given seconds; 0 switches at once. A call during a fade continues from the colour on screen.</summary>
        public void SetTheme(LowPolyPalette t, float seconds = 0.6f)
        {
            if (t == null || t == Current) return;
            var from = Current;
            Texture fromTex = null;
            if (from != null && seconds > 0f)
            {
                if (fading) // continue from the colour on screen: bake the current blend into the scratch texture
                {
                    float k = elapsed / duration;
                    for (int i = 0; i < fromBuf.Length; i++)
                        fromBuf[i] = Color.Lerp(fromScratch ? fromBuf[i] : fromPal.GetColor(i), from.GetColor(i), k);
                    if (scratch == null)
                        scratch = new Texture2D(LowPolyPalette.GridSize, LowPolyPalette.GridSize, TextureFormat.RGBA32, false, false)
                        { name = "CI_ThemeScratch", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                    scratch.SetPixels(fromBuf); scratch.Apply(false);
                    fromScratch = true; fromTex = scratch;
                }
                else { fromScratch = false; fromPal = from; fromTex = from.Texture; }
            }
            Current = t;
            ThemeChanged?.Invoke(t);
            if (fromTex == null) { Show(t); return; }
            CIGlobals.SetPalettes(fromTex, t.Texture, 0f, fromScratch ? null : fromPal, t);
            elapsed = 0f; duration = seconds; fading = true;
            enabled = true;
        }

        /// <summary>Fades to a pack theme (its palette).</summary>
        public void SetTheme(CozyTheme t, float seconds = 0.6f)
        {
            if (t != null) SetTheme(t.palette, seconds);
        }

        void Show(LowPolyPalette t)
        {
            Current = t;
            CIGlobals.SetPalettes(t.Texture, t.Texture, 0f, t, t);
            fading = false;
        }

        // a fade cut short (scene load, destroy, disable) ends on the target, so no blend stays and the scratch texture is never left bound
        void OnDisable() { if (fading) Show(Current); }

        void OnDestroy() { if (scratch != null) Destroy(scratch); }

        void Update() => Tick(Time.deltaTime);

        /// <summary>One frame of the fade: a single float global, no allocation. Public so tests can time it.</summary>
        public void Tick(float dt)
        {
            if (!fading) return;
            elapsed += dt;
            if (elapsed >= duration) { Show(Current); enabled = false; return; }
            Shader.SetGlobalFloat(CIGlobals.ThemeBlend, elapsed / duration);
        }
    }
}
