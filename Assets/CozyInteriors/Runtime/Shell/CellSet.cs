using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>A set of 0.25 m cells on the room's x/z plane. Cell (i, j) covers x from i * 0.25 to (i + 1) * 0.25 and z likewise, in room space.</summary>
    [Serializable]
    public sealed class CellSet
    {
        /// <summary>Cell edge length in metres.</summary>
        public const float Size = 0.25f;
        /// <summary>Tolerance of rectangle tests in metres.</summary>
        public const float Tolerance = 0.001f;

        [SerializeField] int minX, minZ, sizeX, sizeZ;
        [SerializeField] bool[] cells = new bool[0];
        [SerializeField] int count;

        /// <summary>Number of cells in the set.</summary>
        public int Count => count;

        /// <summary>Builds a set from cell indices; duplicates count once.</summary>
        public static CellSet From(IReadOnlyList<Vector2Int> list)
        {
            var s = new CellSet();
            if (list.Count == 0) return s;
            int x0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, z1 = int.MinValue;
            foreach (var c in list) { x0 = Mathf.Min(x0, c.x); z0 = Mathf.Min(z0, c.y); x1 = Mathf.Max(x1, c.x); z1 = Mathf.Max(z1, c.y); }
            s.minX = x0; s.minZ = z0; s.sizeX = x1 - x0 + 1; s.sizeZ = z1 - z0 + 1;
            s.cells = new bool[s.sizeX * s.sizeZ];
            foreach (var c in list)
            {
                int k = (c.y - z0) * s.sizeX + (c.x - x0);
                if (!s.cells[k]) { s.cells[k] = true; s.count++; }
            }
            return s;
        }

        /// <summary>True when cell (i, j) is in the set.</summary>
        public bool Contains(int i, int j)
        {
            i -= minX; j -= minZ;
            return i >= 0 && j >= 0 && i < sizeX && j < sizeZ && cells[j * sizeX + i];
        }

        /// <summary>True when the point (x, z) in room space lies in a cell of the set.</summary>
        public bool ContainsPoint(float x, float z) => Contains(Mathf.FloorToInt(x / Size), Mathf.FloorToInt(z / Size));

        /// <summary>True when every cell the rectangle (x, z in room space) touches by more than 1 mm is in the set.</summary>
        public bool ContainsRect(Rect r)
        {
            if (count == 0) return false;
            int i0 = Mathf.FloorToInt((r.xMin + Tolerance) / Size), i1 = Mathf.FloorToInt((r.xMax - Tolerance) / Size);
            int j0 = Mathf.FloorToInt((r.yMin + Tolerance) / Size), j1 = Mathf.FloorToInt((r.yMax - Tolerance) / Size);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    if (!Contains(i, j)) return false;
            return true;
        }

        /// <summary>Room-space rectangle around every cell, or an empty rect for an empty set.</summary>
        public Rect Bounds => count == 0 ? default : new Rect(minX * Size, minZ * Size, sizeX * Size, sizeZ * Size);
    }
}
