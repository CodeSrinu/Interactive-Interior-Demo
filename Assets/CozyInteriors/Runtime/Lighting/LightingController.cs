using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyInteriors
{
    /// <summary>The three lighting presets.</summary>
    public enum TimeOfDay { Day, Evening, Night }

    /// <summary>A lamp the controller can pick for a shadow. Spot is null on lamps that never cast (fireplace, night lamp, unshaded).</summary>
    public interface ILampShade
    {
        Vector3 Position { get; }
        Light Point { get; }
        Light Spot { get; }
    }

    /// <summary>Applies a LightPreset to the sun, ambient gradient, sky, Volume and _CI_LampLevel, and picks the shadow lamps.</summary>
    [AddComponentMenu("Cozy Interiors/Lighting Controller")]
    public sealed class LightingController : MonoBehaviour
    {
        /// <summary>Most lamps per room that get their shadow spot on at Evening and Night.</summary>
        public const int MaxShadowLamps = 2;
        /// <summary>Factor on a shadow lamp's point light, so the room stays as bright with the spot on.</summary>
        public const float PointDim = 0.6f;

        /// <summary>The directional light; the preset sets its colour, intensity and angle.</summary>
        public Light sun;
        /// <summary>The three presets: Day, Evening and Night.</summary>
        public LightPreset day, evening, night;
        /// <summary>The post Volume; it gets the preset's profile.</summary>
        public Volume volume;
        /// <summary>The sky material; the scene gets a copy, the asset is never written.</summary>
        public Material sky;

        /// <summary>The preset in use.</summary>
        public TimeOfDay Current { get; private set; } = TimeOfDay.Day;

        // each light as it was when the controller first saw it (lamp level 1); OnDisable puts it back
        readonly Dictionary<Light, (float intensity, bool enabled)> authored = new();
        readonly List<Light> gone = new();
        Material skyInstance, savedSkybox;
        AmbientMode savedMode;
        Color savedSky, savedEquator, savedGround, savedSunColor;
        Light savedSun;
        float savedSunIntensity, savedLampLevel;
        Quaternion savedSunRotation;
        Volume savedVolume;
        VolumeProfile savedProfile;
        bool saved;
        IReadOnlyList<ILampShade> lamps;
        Vector3 centre;

        /// <summary>The preset asset for a time of day, or null when it is not assigned.</summary>
        public LightPreset PresetFor(TimeOfDay t) => t == TimeOfDay.Day ? day : t == TimeOfDay.Evening ? evening : night;

        void OnEnable() => SetTimeOfDay(Current);

        void OnDisable()
        {
            if (saved)
            {
                RenderSettings.ambientMode = savedMode;
                RenderSettings.ambientSkyColor = savedSky; RenderSettings.ambientEquatorColor = savedEquator; RenderSettings.ambientGroundColor = savedGround;
                RenderSettings.skybox = savedSkybox;
                if (savedSun != null)
                {
                    savedSun.color = savedSunColor; savedSun.intensity = savedSunIntensity;
                    savedSun.transform.rotation = savedSunRotation;
                }
                if (savedVolume != null) savedVolume.sharedProfile = savedProfile;
                Shader.SetGlobalFloat(CIGlobals.LampLevel, savedLampLevel);
                saved = false;
            }
            foreach (var kv in authored)
                if (kv.Key != null) { SetIntensity(kv.Key, kv.Value.intensity); kv.Key.enabled = kv.Value.enabled; }
            if (skyInstance != null) { Destroy(skyInstance); skyInstance = null; } // Destroy waits for the frame end; a re-enable makes a new one
        }

        void SaveRenderSettings()
        {
            if (saved) return;
            saved = true;
            savedMode = RenderSettings.ambientMode; savedSky = RenderSettings.ambientSkyColor;
            savedEquator = RenderSettings.ambientEquatorColor; savedGround = RenderSettings.ambientGroundColor;
            savedSkybox = RenderSettings.skybox;
            savedSun = sun;
            if (sun != null) { savedSunColor = sun.color; savedSunIntensity = sun.intensity; savedSunRotation = sun.transform.rotation; }
            savedVolume = volume;
            if (volume != null) savedProfile = volume.sharedProfile;
            savedLampLevel = Shader.GetGlobalFloat(CIGlobals.LampLevel);
        }

        /// <summary>Applies a preset to the sun, ambient, sky, Volume and lamp level, and picks the shadow lamps again.</summary>
        public void SetTimeOfDay(TimeOfDay t)
        {
            Current = t;
            var p = PresetFor(t);
            SaveRenderSettings();
            if (p != null)
            {
                if (sun != null)
                {
                    sun.color = p.sunColor; sun.intensity = p.sunIntensity;
                    sun.transform.rotation = Quaternion.Euler(p.sunElevation, p.sunAzimuth, 0);
                }
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = p.ambientSky;
                RenderSettings.ambientEquatorColor = p.ambientEquator;
                RenderSettings.ambientGroundColor = p.ambientGround;
                if (sky != null) // the shared asset is never written; the scene gets a runtime copy
                {
                    if (skyInstance == null) skyInstance = new Material(sky) { hideFlags = HideFlags.HideAndDontSave };
                    skyInstance.SetColor("_TopColor", p.skyTop); skyInstance.SetColor("_HorizonColor", p.skyHorizon);
                    RenderSettings.skybox = skyInstance;
                }
                if (volume != null) volume.sharedProfile = p.volumeProfile;
                Shader.SetGlobalFloat(CIGlobals.LampLevel, p.lampLevel);
            }
            if (lamps != null) ApplyShadowLamps();
        }

        /// <summary>The 2 shaded lamps nearest the room centre (horizontal distance) get their spot on and the point light at 0.6; none by Day.</summary>
        public void PickShadowLamps(IReadOnlyList<ILampShade> lampList, Vector3 roomCentre)
        {
            lamps = lampList; centre = roomCentre;
            ApplyShadowLamps();
        }

        void ApplyShadowLamps()
        {
            float level = PresetFor(Current) != null ? PresetFor(Current).lampLevel : 1f;
            gone.Clear();
            foreach (var l in authored.Keys) if (l == null) gone.Add(l);
            foreach (var l in gone) authored.Remove(l);
            var shaded = new List<(ILampShade lamp, int index)>();
            for (int i = 0; i < lamps.Count; i++)
            {
                var l = lamps[i];
                if (l == null) continue;
                if (l.Point != null)
                {
                    l.Point.shadows = LightShadows.None; // point lamps never cast
                    SetIntensity(l.Point, Authored(l.Point) * level); // lamps come on with the preset
                    l.Point.enabled = level > 0f;
                }
                if (l.Spot != null) { shaded.Add((l, i)); SetIntensity(l.Spot, Authored(l.Spot) * level); l.Spot.enabled = false; }
            }
            if (Current == TimeOfDay.Day || level <= 0f) return;
            // equal distances fall back to list order, so a symmetric room picks the same lamps every run
            shaded.Sort((a, b) => { int c = Flat(a.lamp.Position).CompareTo(Flat(b.lamp.Position)); return c != 0 ? c : a.index.CompareTo(b.index); });
            for (int i = 0; i < shaded.Count && i < MaxShadowLamps; i++)
            {
                var spot = shaded[i].lamp.Spot;
                spot.spotAngle = 120f; spot.shadows = LightShadows.Soft; spot.enabled = true;
                var pt = shaded[i].lamp.Point;
                if (pt != null) SetIntensity(pt, Authored(pt) * level * PointDim);
            }
        }

        /// <summary>Intensity a light had when the controller first saw it (lamp level 1); a flame's comes from its flicker base.</summary>
        float Authored(Light l)
        {
            if (!authored.TryGetValue(l, out var v))
            {
                var f = FlickerOf(l);
                authored[l] = v = (f != null ? f.BaseIntensity : l.intensity, l.enabled);
            }
            return v.intensity;
        }

        /// <summary>The flicker driving a light: it rewrites the intensity every frame, so the level goes into its base.</summary>
        static LightFlicker FlickerOf(Light l)
        {
            var f = l.GetComponentInParent<LightFlicker>(true);
            return f != null && f.target == l ? f : null;
        }

        static void SetIntensity(Light l, float v)
        {
            var f = FlickerOf(l);
            if (f != null) f.BaseIntensity = v; else l.intensity = v;
        }

        float Flat(Vector3 p) { p -= centre; return p.x * p.x + p.z * p.z; }
    }
}
