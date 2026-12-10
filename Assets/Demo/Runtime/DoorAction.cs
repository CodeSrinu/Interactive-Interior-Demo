using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>A hinged door leaf: style swapping plus a smooth open and close.</summary>
    public class DoorAction : DemoAction
    {
        public PrefabChoice[] choices = Array.Empty<PrefabChoice>();
        public int current;
        public float openAngle = 98f;
        public bool open;

        readonly List<DemoGroup> groups = new List<DemoGroup>();
        readonly List<Sprite> sprites = new List<Sprite>();
        Transform hinge;
        float angle;

        void Awake()
        {
            sprites.Clear();
            for (int i = 0; i < choices.Length; i++)
                sprites.Add(choices[i] != null ? MakeSprite(choices[i].icon) : null);

            var style = new DemoGroup { label = "Door style", current = current, pick = Replace };
            for (int i = 0; i < choices.Length; i++)
                style.options.Add(new DemoOption { name = choices[i].label, icon = sprites[i] });
            groups.Add(style);

            var state = new DemoGroup { label = "Position", current = open ? 1 : 0, pick = SetOpen };
            state.options.Add(new DemoOption { name = "Closed" });
            state.options.Add(new DemoOption { name = "Open" });
            groups.Add(state);

            hinge = transform.Find("Hinge");
            angle = open ? openAngle : 0f;
            if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        public override List<DemoGroup> Groups => groups;

        void Replace(int index)
        {
            current = index;
            if (hinge == null)
            {
                hinge = new GameObject("Hinge").transform;
                hinge.SetParent(transform, false);
                hinge.localPosition = new Vector3(-0.512f, 0f, 0f);
            }
            for (int i = hinge.childCount - 1; i >= 0; i--)
            {
                var c = hinge.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            var prefab = choices[index].prefab;
            if (prefab == null) return;
            var leaf = Instantiate(prefab, hinge);
            leaf.transform.localPosition = new Vector3(0.512f, 0f, 0f);
            leaf.transform.localRotation = Quaternion.identity;
            leaf.name = prefab.name;
        }

        void SetOpen(int index)
        {
            open = index == 1;
        }

        void Update()
        {
            if (hinge == null) return;
            float target = open ? openAngle : 0f;
            angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (Mathf.Abs(angle - target) < 0.05f) angle = target;
            hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
