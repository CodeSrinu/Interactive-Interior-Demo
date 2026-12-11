using System;
using System.Collections.Generic;
using UnityEngine;

namespace InteriorDemo
{
    /// <summary>One selectable option in a swap panel row.</summary>
    public class DemoOption
    {
        public string name;
        public Sprite icon;
        public Color color;
        public bool hasColor;
    }

    /// <summary>One row of options under a small label.</summary>
    public class DemoGroup
    {
        public string label;
        public readonly List<DemoOption> options = new List<DemoOption>();
        public int current;
        public Action<int> pick;
    }

    /// <summary>A prefab plus the card art shown for it in a swap panel.</summary>
    [Serializable]
    public class PrefabChoice
    {
        public string label;
        public GameObject prefab;
        public Texture2D icon;
        [Tooltip("Local offset from the swap pivot, used to mount a wall shelf a little higher.")]
        public Vector3 offset;
        [Tooltip("Extra local yaw on top of the swap pivot.")]
        public float yaw;
    }

    /// <summary>Anything the player can look at and press E on.</summary>
    public abstract class DemoAction : MonoBehaviour
    {
        [Tooltip("Shown on the crosshair prompt and at the top of the panel.")]
        public string title = "Object";
        public float reach = 3.4f;

        public abstract List<DemoGroup> Groups { get; }

        public event Action Changed;

        /// <summary>Raise <see cref="Changed"/> from a subclass after it alters state outside a pick.</summary>
        protected void NotifyChanged() => Changed?.Invoke();

        public virtual void Pick(int group, int option)
        {
            var groups = Groups;
            if (group < 0 || group >= groups.Count) return;
            var g = groups[group];
            if (option < 0 || option >= g.options.Count) return;
            g.current = option;
            g.pick?.Invoke(option);
            Say(title + " \u2014 " + g.options[option].name);
            Changed?.Invoke();
        }

        public static event Action<string> Toast;
        public static void Say(string text) => Toast?.Invoke(text);

        protected static Sprite MakeSprite(Texture2D tex)
        {
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Turns CI_Living_Sofa_ThreeSeat into "Sofa Three Seat".</summary>
        public static string Pretty(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            int cut = id.IndexOf("CI_", StringComparison.Ordinal);
            if (cut == 0) id = id.Substring(3);
            else if (cut > 0) id = id.Substring(0, cut);
            string[] parts = id.Split('_');
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(char.ToUpperInvariant(parts[i][0]));
                sb.Append(parts[i], 1, parts[i].Length - 1);
            }
            return sb.ToString();
        }
    }
}
