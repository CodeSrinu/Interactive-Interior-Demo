using System;
using System.Collections.Generic;
using CozyInteriors;
using UnityEngine;
using UnityEngine.Rendering;

namespace InteriorDemo
{
    /// <summary>Applies the pack's day / evening / night presets and owns per-lamp on and off state.</summary>
    [AddComponentMenu("Interior Demo/Demo Lighting")]
    public class DemoLighting : MonoBehaviour
    {
        public Light sun;
        public LightPreset day, evening, night;
        public Volume volume;
        public Material sky;
        public LampLight[] lamps = new LampLight[0];
        [Tooltip("The pack's emissive material; a dimmed copy is used for lamps that are off.")]
        public Material shadeMaterial;

        public TimeOfDay Current { get; private set; } = TimeOfDay.Day;

        /// <summary>Raised whenever a preset is applied, so panels can refresh their chips.</summary>
        public event Action<TimeOfDay> TimeChanged;

        /// <summary>Raised whenever one lamp is actually on or off (manual or preset driven).</summary>
        public event Action<LampLight, bool> LampChanged;

        class Unit
        {
            public LampLight lamp;
            public Light[] lights;
            public float[] baseIntensity;
            public Renderer[] shades;
            public Material[] authored;
            public bool on;
        }

        readonly List<Unit> units = new List<Unit>();
        Material skyInstance;
        Material offShade;

        void Awake()
        {
            var src = shadeMaterial != null ? shadeMaterial : LoadSoft("Assets/CozyInteriors/Materials/CI_M_Emissive.mat");
            if (src != null)
            {
                offShade = new Material(src) { name = "CI_Emissive_Off", hideFlags = HideFlags.HideAndDontSave };
                // Both the unlit floor and the lit value are the same pale tone, so a lamp shade reads as
                // unlit fabric at every time of day instead of turning into a black hole when lamps are off.
                if (offShade.HasProperty("_OffLevel")) offShade.SetFloat("_OffLevel", 0.42f);
                if (offShade.HasProperty("_Intensity")) offShade.SetFloat("_Intensity", 0.42f);
            }

            foreach (var l in lamps) Register(l, null);
            SetTimeOfDay(Current);
        }

        static Material LoadSoft(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
#else
            return null;
#endif
        }

        /// <summary>
        /// Captures a lamp before it is switched. <paramref name="extraLights"/> replaces the authored
        /// point when a fixture needs several emitters (three downlights, a pendant spot plus its point).
        /// </summary>
        public void Register(LampLight lamp, Light[] extraLights)
        {
            if (lamp == null) return;
            var existing = Find(lamp);
            if (existing != null)
            {
                if (extraLights != null && extraLights.Length > 0) SetLights(existing, extraLights);
                return;
            }

            var u = new Unit { lamp = lamp };
            SetLights(u, LightsFor(lamp, extraLights));

            var shades = new List<Renderer>();
            var mats = new List<Material>();
            foreach (var r in lamp.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.sharedMaterial == null || r.sharedMaterial.shader == null) continue;
                if (r.sharedMaterial.shader.name != "CozyInteriors/Emissive") continue;
                shades.Add(r);
                mats.Add(r.sharedMaterial);
            }
            u.shades = shades.ToArray();
            u.authored = mats.ToArray();
            u.on = false;
            units.Add(u);
        }

        static Light[] LightsFor(LampLight lamp, Light[] extra)
        {
            if (extra != null && extra.Length > 0) return extra;
            if (lamp.Point != null) return new[] { lamp.Point };
            var fallback = lamp.GetComponentInChildren<Light>(true);
            return fallback != null ? new[] { fallback } : Array.Empty<Light>();
        }

        static void SetLights(Unit u, Light[] lights)
        {
            u.lights = lights ?? Array.Empty<Light>();
            u.baseIntensity = new float[u.lights.Length];
            for (int i = 0; i < u.lights.Length; i++)
                u.baseIntensity[i] = u.lights[i] != null ? u.lights[i].intensity : 1f;
        }

        Unit Find(LampLight lamp) => units.Find(u => u.lamp == lamp);

        public void SetTimeOfDay(TimeOfDay t)
        {
            Current = t;
            var p = t == TimeOfDay.Day ? day : t == TimeOfDay.Evening ? evening : night;

            if (sun != null && p != null)
            {
                sun.color = p.sunColor;
                sun.intensity = p.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(p.sunElevation, p.sunAzimuth, 0f);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (p != null)
            {
                RenderSettings.ambientSkyColor = p.ambientSky;
                RenderSettings.ambientEquatorColor = p.ambientEquator;
                RenderSettings.ambientGroundColor = p.ambientGround;

                if (sky != null)
                {
                    if (skyInstance == null) skyInstance = new Material(sky) { hideFlags = HideFlags.HideAndDontSave };
                    if (skyInstance.HasProperty("_TopColor")) skyInstance.SetColor("_TopColor", p.skyTop);
                    if (skyInstance.HasProperty("_HorizonColor")) skyInstance.SetColor("_HorizonColor", p.skyHorizon);
                    RenderSettings.skybox = skyInstance;
                }
                if (volume != null && p.volumeProfile != null) volume.sharedProfile = p.volumeProfile;
            }

            // Global glow level tracks the preset; the off-shade material is pinned to the same tone, so
            // "off" lamps stay pale instead of going black. Day keeps a little glow so a lamp switched on
            // by hand is still visibly different from one that is off.
            Shader.SetGlobalFloat("_CI_LampLevel", GlowLevel(t));

            // Day: lamps off. Evening and night: lamps on automatically, brighter at night.
            bool auto = t != TimeOfDay.Day;
            float level = LampLevel(t);
            foreach (var u in units)
            {
                u.on = auto;
                Drive(u, level);
            }
            DynamicGI.UpdateEnvironment();

            TimeChanged?.Invoke(t);
            foreach (var u in units) LampChanged?.Invoke(u.lamp, u.on);
        }

        public void SetLampOn(LampLight lamp, bool on)
        {
            var u = Find(lamp) ?? AddUnit(lamp);
            if (u == null) return;
            u.on = on;
            Drive(u, LampLevel(Current));
            LampChanged?.Invoke(lamp, on);
        }

        Unit AddUnit(LampLight lamp)
        {
            Register(lamp, null);
            return Find(lamp);
        }

        public bool LampIsOn(LampLight lamp)
        {
            var u = Find(lamp);
            return u != null && u.on;
        }

        static float LampLevel(TimeOfDay t) =>
            t == TimeOfDay.Night ? 1.15f : t == TimeOfDay.Evening ? 0.85f : 0.65f;

        float GlowLevel(TimeOfDay t) =>
            t == TimeOfDay.Night ? 1.15f : t == TimeOfDay.Evening ? 0.85f : 0.35f;

        void Drive(Unit u, float level)
        {
            bool lit = u.on;
            if (u.lights != null)
            {
                for (int i = 0; i < u.lights.Length; i++)
                {
                    var l = u.lights[i];
                    if (l == null) continue;
                    l.enabled = lit;
                    l.intensity = lit ? Mathf.Max(0.05f, u.baseIntensity[i] * level) : 0f;
                    l.shadows = LightShadows.None;
                }
            }
            if (u.shades == null) return;
            for (int i = 0; i < u.shades.Length; i++)
            {
                var r = u.shades[i];
                if (r == null) continue;
                var want = lit ? u.authored[i] : offShade;
                if (want != null && r.sharedMaterial != want) r.sharedMaterial = want;
            }
        }
    }
}
