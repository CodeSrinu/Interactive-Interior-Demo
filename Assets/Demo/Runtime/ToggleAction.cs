using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>An on/off device: lamp, ceiling light through a wall switch, oscillating fan.</summary>
    public class ToggleAction : DemoAction
    {
        public string onName = "On";
        public string offName = "Off";
        public bool on = false;

        [Header("Devices")]
        public Light[] lights = Array.Empty<Light>();
        public Renderer[] glow = Array.Empty<Renderer>();
        public Material litMaterial;
        public Material unlitMaterial;
        public Transform[] spin = Array.Empty<Transform>();
        public float spinSpeed = 260f;
        public Vector3 spinAxis = Vector3.up;
        public bool oscillate;
        public float oscillateAngle = 26f;
        public float oscillateSpeed = 1.6f;
        public float yawBase;

        [Header("Pack lamp")]
        public CozyInteriors.LampLight lamp;
        public DemoLighting lighting;
        [Tooltip("Set to add a time of day row to this panel (used by the light switch).")]
        public DemoLighting timeOfDay;

        readonly List<DemoGroup> groups = new List<DemoGroup>();
        float t;

        void Awake()
        {
            BuildGroups();
            Apply(on, false);
        }

        void BuildGroups()
        {
            groups.Clear();
            var g = new DemoGroup { label = "Power", current = on ? 0 : 1, pick = i => Apply(i == 0, true) };
            g.options.Add(new DemoOption { name = onName });
            g.options.Add(new DemoOption { name = offName });
            groups.Add(g);

            if (timeOfDay != null)
            {
                var tod = new DemoGroup
                {
                    label = "Time of day",
                    current = (int)timeOfDay.Current,
                    pick = i => timeOfDay.SetTimeOfDay((CozyInteriors.TimeOfDay)i)
                };
                tod.options.Add(new DemoOption { name = "Day" });
                tod.options.Add(new DemoOption { name = "Evening" });
                tod.options.Add(new DemoOption { name = "Night" });
                groups.Add(tod);
            }
        }

        public override List<DemoGroup> Groups => groups;

        void Apply(bool value, bool feedback)
        {
            on = value;
            groups[0].current = value ? 0 : 1;
            foreach (var l in lights) if (l != null) l.enabled = value;
            if (litMaterial != null && unlitMaterial != null)
                foreach (var r in glow)
                    if (r != null) r.sharedMaterial = value ? litMaterial : unlitMaterial;
            if (lamp != null)
            {
                if (lighting != null) lighting.SetLampOn(lamp, value);
                else if (lamp.Point != null) lamp.Point.enabled = value;
            }
            if (feedback) Say(title + " " + (value ? "on" : "off"));
        }

        void Update()
        {
            if (!on) return;
            float dt = Time.deltaTime;
            if (spin != null && spin.Length > 0)
            {
                float step = spinSpeed * dt;
                foreach (var t2 in spin)
                    if (t2 != null) t2.Rotate(spinAxis, step, Space.Self);
            }
            if (oscillate && spin != null && spin.Length > 0 && spin[0] != null)
            {
                t += dt * oscillateSpeed;
                spin[0].localRotation = Quaternion.Euler(0f, yawBase + Mathf.Sin(t) * oscillateAngle, 0f);
            }
        }
    }
}
