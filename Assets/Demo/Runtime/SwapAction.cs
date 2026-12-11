using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>Swaps a child object for another prefab: sofas, beds, rugs, plants, window leaves.</summary>
    public class SwapAction : DemoAction
    {
        public PrefabChoice[] choices = Array.Empty<PrefabChoice>();
        public int current;

        readonly List<DemoGroup> groups = new List<DemoGroup>();
        readonly List<Sprite> sprites = new List<Sprite>();

        void Awake()
        {
            sprites.Clear();
            for (int i = 0; i < choices.Length; i++)
                sprites.Add(choices[i] != null ? MakeSprite(choices[i].icon) : null);

            var g = new DemoGroup { label = "Style", current = current, pick = Replace };
            for (int i = 0; i < choices.Length; i++)
                g.options.Add(new DemoOption { name = choices[i].label, icon = sprites[i] });
            groups.Add(g);
        }

        public override List<DemoGroup> Groups => groups;

        void Replace(int index)
        {
            current = index;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            var prefab = choices[index].prefab;
            if (prefab == null) return;
            var spawned = Instantiate(prefab, transform);
            spawned.transform.localPosition = choices[index].offset;
            spawned.transform.localRotation = Quaternion.Euler(0f, choices[index].yaw, 0f);
            spawned.transform.localScale = Vector3.one;
            spawned.name = prefab.name;
        }
    }
}
