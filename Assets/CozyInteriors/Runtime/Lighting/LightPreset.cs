using UnityEngine;
using UnityEngine.Rendering;

namespace CozyInteriors
{
    /// <summary>One time of day: sun or moon, ambient gradient, lamp level, sky colours and the post Volume profile. Colours are sRGB.</summary>
    [CreateAssetMenu(menuName = "Cozy Interiors/Light Preset", fileName = "CI_Light_Day")]
    public sealed class LightPreset : ScriptableObject
    {
        /// <summary>Sun or moon colour.</summary>
        public Color sunColor = Color.white;
        /// <summary>Sun or moon intensity.</summary>
        public float sunIntensity = 1f;
        /// <summary>Sun angle above the horizon in degrees.</summary>
        [Range(0, 90)] public float sunElevation = 38f;
        /// <summary>Sun direction round the vertical in degrees.</summary>
        [Range(0, 360)] public float sunAzimuth = 200f;
        /// <summary>Ambient gradient: sky, horizon and ground colours.</summary>
        public Color ambientSky = Color.gray, ambientEquator = Color.gray, ambientGround = Color.gray;
        /// <summary>Lamp brightness, 0 off to 1 full: sets _CI_LampLevel and scales the lamps.</summary>
        [Range(0, 1)] public float lampLevel;
        /// <summary>Sky colours at the top and at the horizon.</summary>
        public Color skyTop = Color.blue, skyHorizon = Color.white;
        /// <summary>Post profile the Volume gets.</summary>
        public VolumeProfile volumeProfile;
    }
}
