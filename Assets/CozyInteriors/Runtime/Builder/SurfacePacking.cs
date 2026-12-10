using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Space on a surface: a 2D rectangle set in the parent surface frame. Items snap to the 0.05 m lattice before this test, so
    /// rectangles are compared as they are, with the 1 mm tolerance.</summary>
    public static class SurfacePacking
    {
        /// <summary>True when item lies on surface and overlaps none of the used rectangles.</summary>
        public static bool Fits(Rect surface, IReadOnlyList<Rect> used, Rect item)
        {
            const float t = BuilderSettings.Tolerance;
            if (item.xMin < surface.xMin - t || item.xMax > surface.xMax + t || item.yMin < surface.yMin - t || item.yMax > surface.yMax + t) return false;
            for (int i = 0; i < used.Count; i++)
                if (Validity.Overlaps(used[i], item)) return false;
            return true;
        }
    }
}
