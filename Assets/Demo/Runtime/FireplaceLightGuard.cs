using UnityEngine;

namespace InteriorDemo
{
    /// <summary>
    /// Keeps the fireplace glow inside the living room. The kit's fireplace carries an unshadowed
    /// point light that reaches straight through the divider wall into the bedroom, so every time the
    /// fireplace is spawned (including after a swap) its light is turned into a warm spot aimed at the
    /// living room floor instead.
    /// </summary>
    [AddComponentMenu("Interior Demo/Fireplace Light Guard")]
    public class FireplaceLightGuard : MonoBehaviour
    {
        public SwapAction swap;

        void Awake()
        {
            if (swap != null) swap.Changed += Configure;
            Configure();
        }

        void OnDestroy()
        {
            if (swap != null) swap.Changed -= Configure;
        }

        void Configure()
        {
            foreach (var light in GetComponentsInChildren<Light>(true))
            {
                if (light == null || !light.gameObject.activeInHierarchy) continue;

                light.type = LightType.Spot;
                light.shadows = LightShadows.None;
                light.color = new Color(1f, 0.5882353f, 0.3137255f);
                light.intensity = 2.2f;
                light.range = 4.2f;
                light.spotAngle = 100f;
                light.innerSpotAngle = 55f;
                // Point straight into the living room (-X) and slightly down; a spot cannot reach the
                // bedroom behind the divider because its cone never points east.
                light.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, -0.12f, 0f), Vector3.up);
                light.enabled = true;
            }
        }
    }
}
