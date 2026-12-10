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

        class Unit
        {
            public LampLight lamp;
            public Light point;
            public float baseIntensity;
            public Renderer[] shades;
            public Material[] authored;
            public bool on;
        }

        readonly List<Unit> units = new List<Unit>();
        Material skyInstance;
        Material offShade;
        bool ready;

        void Awake()
        {
            ready = true;
            var src = shadeMaterial != null ? shadeMaterial : LoadSoft("Assets/CozyInteriors/Materials/CI_M_Emissive.mat");
            if (src != null)
            {
                offShade = new Material(src) { name = "CI_Emissive_Off", hideFlags = HideFlags.HideAndDontSave };
                if (offShade.HasProperty("_OffLevel")) offShade.SetFloat("_OffLevel", 0.42f);
                if (offShade.HasProperty("_Intensity")) offShade.SetFloat("_Intensity", 0f);
            }

            foreach (var l in lamps) AddUnit(l);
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

        Unit AddUnit(LampLight lamp)
        {
            if (lamp == null) return null;
            var u = new Unit { lamp = lamp, point = lamp.Point };
            if (u.point == null) u.point = lamp.GetComponentInChildren<Light>(true);
            u.baseIntensity = u.point != null ? u.point.intensity : 1f;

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
            u.on = true;
            units.Add(u);
            return u;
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

            Shader.SetGlobalFloat("_CI_LampLevel", 1f);

            // Day: lamps off. Evening and night: lamps on, brighter at night.
            float level = t == TimeOfDay.Night ? 1.15f : t == TimeOfDay.Evening ? 0.8f : 0f;
            foreach (var u in units)
            {
                u.on = level > 0f;
                Drive(u, level);
            }
            DynamicGI.UpdateEnvironment();
        }

        public void SetLampOn(LampLight lamp, bool on)
        {
            var u = Find(lamp) ?? AddUnit(lamp);
            if (u == null) return;
            u.on = on;
            Drive(u, LampLevel(Current));
        }

        public bool LampIsOn(LampLight lamp)
        {
            var u = Find(lamp);
            return u != null && u.on;
        }

        static float LampLevel(TimeOfDay t) =>
            t == TimeOfDay.Night ? 1.15f : t == TimeOfDay.Evening ? 0.8f : 0.7f;

        void Drive(Unit u, float level)
        {
            bool lit = u.on && level > 0f;
            if (u.point != null)
            {
                u.point.enabled = lit;
                u.point.intensity = lit ? Mathf.Max(0.25f, u.baseIntensity * level) : 0f;
                u.point.shadows = LightShadows.None;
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
