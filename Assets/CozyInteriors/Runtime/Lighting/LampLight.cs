using UnityEngine;

namespace CozyInteriors
{
    /// <summary>A lamp: a point light that never casts shadows and, on shaded lamps, a downward shadowed spot that is off by default.
    /// Holds references only and never changes the lights itself; the lighting controller turns the spot on and scales the point.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Cozy Interiors/Lamp Light")]
    public class LampLight : MonoBehaviour, ILampShade
    {
        /// <summary>Share of the authored intensity the spot carries (the point keeps the rest while the spot is on).</summary>
        public const float SpotShare = 0.4f;

        [SerializeField] Light point;
        [SerializeField] Light spot;
        /// <summary>Authored point intensity at lamp level 1.</summary>
        public float intensity = 1f;

        /// <summary>The main light, never shadowed: a point, or on pendants a downward spot.</summary>
        public Light Point { get => point; set => point = value; }

        /// <summary>Downward spot with shadows, disabled by default; null on the fireplace, the night lamp and lamps without a shade.</summary>
        public Light Spot { get => spot; set => spot = value; }

        /// <summary>World position of the lamp's light.</summary>
        public Vector3 Position => point != null ? point.transform.position : transform.position;
    }
}
