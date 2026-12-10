using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>A saved room (JSON schema version 1): shell, theme, finishes and items.</summary>
    [Serializable]
    public sealed class RoomLayout
    {
        /// <summary>Value of the "format" key.</summary>
        public const string Format = "CozyRoom";
        /// <summary>Schema version this builder writes and the newest it reads.</summary>
        public const int Version = 1;

        /// <summary>Name of the shell the layout was made in.</summary>
        public string shell = "";
        /// <summary>Theme name (Honey, Sage, Walnut, Linen).</summary>
        public string theme = "";
        /// <summary>Floor finish (Planks, Herringbone, SquareTile, HexTile, Terrazzo, Carpet).</summary>
        public string floor = "";
        /// <summary>Finish of every wall segment.</summary>
        public string wall = "";
        /// <summary>Per-segment finishes that differ from wall, sorted by segment.</summary>
        public List<WallFinish> walls = new List<WallFinish>();
        /// <summary>Items; a Surface item comes after the item it stands on.</summary>
        public List<LayoutItem> items = new List<LayoutItem>();
    }

    /// <summary>A finish on one wall segment.</summary>
    [Serializable]
    public struct WallFinish
    {
        /// <summary>Wall segment index.</summary>
        public int segment;
        /// <summary>Wall finish name.</summary>
        public string finish;
    }

    /// <summary>One item of a layout.</summary>
    [Serializable]
    public sealed class LayoutItem
    {
        /// <summary>Catalogue id.</summary>
        public string id;
        /// <summary>Position in metres: room space, or the parent surface frame for a Surface item.</summary>
        public Vector3 p;
        /// <summary>Turn about Y in degrees.</summary>
        public int r;
        /// <summary>Index of the item this one stands on, or -1.</summary>
        public int on = -1;
        /// <summary>Index into the parent's surface list.</summary>
        public int s;
        /// <summary>Wall segment of a Wall item, or -1.</summary>
        public int w = -1;
        /// <summary>Position in the file it was read from (for messages), or -1; never written.</summary>
        [NonSerialized] public int source = -1;
    }
}
