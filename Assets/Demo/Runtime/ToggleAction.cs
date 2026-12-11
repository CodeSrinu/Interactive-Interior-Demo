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
        public bool on = true;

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
        DemoLighting subscribed;
        float t;

        void Awake()
        {
            // Capture the authored lights before the first Apply switches anything off. Passing the
            // explicit light list lets one fixture drive several emitters (three downlights, pendant spot).
            if (lighting != null && lamp != null) lighting.Register(lamp, lights);
            BuildGroups();
            Apply(on, false);
        }

        void OnEnable()
        {
            if (lighting != null)
            {
                lighting.LampChanged += OnLampChanged;
                subscribed = lighting;
            }
        }

        void OnDisable()
        {
            if (subscribed != null) subscribed.LampChanged -= OnLampChanged;
            subscribed = null;
        }

        void Start()
        {
            // A preset can be applied before this component subscribes, so reconcile once more.
            if (lighting != null && lamp != null) SyncVisual(lighting.LampIsOn(lamp));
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
            SyncVisual(value);
            if (lamp != null)
            {
                if (lighting != null) lighting.SetLampOn(lamp, value);
                else if (lamp.Point != null) lamp.Point.enabled = value;
            }
            if (feedback) Say(title + " " + (value ? "on" : "off"));
        }

        /// <summary>Reflects the real device state without driving the lighting controller again.</summary>
        void SyncVisual(bool value)
        {
            on = value;
            if (groups.Count > 0) groups[0].current = value ? 0 : 1;
            foreach (var l in lights) if (l != null) l.enabled = value;
            if (litMaterial != null && unlitMaterial != null)
                foreach (var r in glow)
                    if (r != null) r.sharedMaterial = value ? litMaterial : unlitMaterial;
        }

        void OnLampChanged(CozyInteriors.LampLight changed, bool value)
        {
            if (changed != lamp) return;
            bool had = on;
            SyncVisual(value);
            if (had != value) NotifyChanged();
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
