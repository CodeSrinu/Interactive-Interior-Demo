using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Flame flicker: the light's intensity moves between min and max times its base value, a few times a second, from smooth noise.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Light Flicker")]
    public class LightFlicker : MonoBehaviour
    {
        /// <summary>The light that flickers.</summary>
        public Light target;
        /// <summary>Lowest and highest factor on the base intensity, and how many times a second it moves.</summary>
        [Min(0f)] public float minFactor = 0.8f, maxFactor = 1.1f, rate = 6f;
        /// <summary>Noise offset, so two flames do not flicker together.</summary>
        public int seed;

        float baseIntensity;

        /// <summary>The intensity without flicker; set this instead of Light.intensity.</summary>
        public float BaseIntensity
        {
            get => baseIntensity;
            set { baseIntensity = value; if (!isActiveAndEnabled && target != null) target.intensity = value; }
        }

        void OnEnable() { if (target != null) baseIntensity = target.intensity; }

        void OnDisable() { if (target != null) target.intensity = baseIntensity; }

        void Update()
        {
            if (target == null) return;
            target.intensity = baseIntensity * Factor(Time.time, seed, minFactor, maxFactor, rate);
        }

        /// <summary>The flicker factor at a time. Perlin noise stays mostly between 0.25 and 0.75, so that span is stretched to the whole
        /// range: the flame reaches its lowest and highest factor, not only the middle.</summary>
        public static float Factor(float time, int seed, float min, float max, float rate)
        {
            float n = Mathf.Clamp01((Mathf.PerlinNoise(time * rate, seed * 17.31f) - 0.25f) * 2f);
            return Mathf.Lerp(min, max, n);
        }
    }
}
