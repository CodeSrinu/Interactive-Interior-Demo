using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>
    /// One ceiling point that swaps between the kit's three-arm light and the downloaded fans, and
    /// powers whichever fitting is mounted. Fans spin; the light style drives the three downlights.
    /// Everything starts switched off.
    /// </summary>
    [AddComponentMenu("Interior Demo/Ceiling Fixture")]
    public class CeilingFixtureAction : DemoAction
    {
        [Header("Fittings")]
        public PrefabChoice[] styles = Array.Empty<PrefabChoice>();
        [Tooltip("Parallel to styles: true for fans that spin, false for the light fitting.")]
        public bool[] fanStyles = Array.Empty<bool>();
        public int current;

        [Header("Devices")]
        [Tooltip("Downlights used by the light fitting; they live as children of this object.")]
        public Light[] lights = Array.Empty<Light>();
        public bool on;
        public string onName = "On";
        public string offName = "Off";
        public float spinSpeed = 200f;

        readonly List<DemoGroup> groups = new List<DemoGroup>();
        DemoGroup styleGroup, powerGroup;
        GameObject spawned;
        Transform spin;

        void Awake()
        {
            styleGroup = new DemoGroup { label = "Fitting", current = Mathf.Clamp(current, 0, Mathf.Max(0, styles.Length - 1)), pick = SetStyle };
            for (int i = 0; i < styles.Length; i++)
            {
                if (styles[i] == null) continue;
                styleGroup.options.Add(new DemoOption
                {
                    name = string.IsNullOrEmpty(styles[i].label) ? styles[i].prefab != null ? styles[i].prefab.name : "Fitting " + (i + 1) : styles[i].label,
                    icon = styles[i].icon != null ? MakeSprite(styles[i].icon) : null,
                });
            }

            powerGroup = new DemoGroup { label = "Power", current = on ? 0 : 1, pick = i => SetPower(i == 0) };
            powerGroup.options.Add(new DemoOption { name = onName });
            powerGroup.options.Add(new DemoOption { name = offName });

            groups.Add(styleGroup);
            groups.Add(powerGroup);

            Adopt();
            Sync();
        }

        public override List<DemoGroup> Groups => groups;

        public bool IsFan(int style) => fanStyles != null && style >= 0 && style < fanStyles.Length && fanStyles[style];

        void SetStyle(int index)
        {
            if (styles.Length == 0) return;
            current = Mathf.Clamp(index, 0, styles.Length - 1);
            styleGroup.current = current;
            Spawn(current);
            Sync();
        }

        void SetPower(bool value)
        {
            on = value;
            powerGroup.current = value ? 0 : 1;
            Sync();
        }

        /// <summary>Adopts the fitting already placed in the scene so the editor preview matches play mode.</summary>
        void Adopt()
        {
            if (styles.Length == 0) return;
            current = Mathf.Clamp(current, 0, styles.Length - 1);
            var prefab = styles[current].prefab;
            if (prefab != null)
            {
                var existing = transform.Find(prefab.name);
                if (existing != null) spawned = existing.gameObject;
            }
            if (spawned == null) Spawn(current);
        }

        void Spawn(int index)
        {
            if (spawned != null)
            {
                spawned.SetActive(false);
                Destroy(spawned);
                spawned = null;
            }

            spin = null;
            var prefab = styles[index].prefab;
            if (prefab == null) return;

            spawned = Instantiate(prefab, transform);
            spawned.transform.localPosition = styles[index].offset;
            spawned.transform.localRotation = Quaternion.Euler(0f, styles[index].yaw, 0f);
            spawned.transform.localScale = Vector3.one;
            spawned.name = prefab.name;

            // The imported fans carry no light sources. The light fitting's authored emitters are
            // replaced by the three downlights, so silence anything inside the fitting itself.
            foreach (var l in spawned.GetComponentsInChildren<Light>(true)) l.enabled = false;

            if (IsFan(index)) spin = spawned.transform;
        }

        void Sync()
        {
            bool fan = IsFan(current);
            foreach (var l in lights) if (l != null) l.enabled = on && !fan;
            if (!fan) spin = null;
            else if (spawned != null) spin = spawned.transform;
        }

        void Update()
        {
            if (!on || spin == null) return;
            spin.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
