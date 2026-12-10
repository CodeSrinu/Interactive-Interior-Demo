using System;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>A hole in a wall segment, baked from the wall piece that has it.</summary>
    [Serializable]
    public sealed class Opening
    {
        /// <summary>What fills a hole: a window, or a door (arches count as doors).</summary>
        public enum Kind { Window, Door }

        /// <summary>Window or door (an arch counts as a door without a swing).</summary>
        public Kind kind;

        /// <summary>The hole on the wall plane: x is metres along the segment from its start, y metres above the floor.</summary>
        public Rect wallRect;

        /// <summary>Floor area the door leaf sweeps, x and z in room space; zero size when the door does not swing (windows, arches, the barn door).</summary>
        public Rect swing;

        /// <summary>Name of the window or door piece in the hole, empty when the hole has no frame.</summary>
        public string fill = "";

        /// <summary>True when swing has an area.</summary>
        public bool HasSwing => swing.width > 0f && swing.height > 0f;
    }
}
