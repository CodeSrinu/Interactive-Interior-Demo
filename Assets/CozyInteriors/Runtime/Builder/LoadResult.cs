using System.Collections.Generic;

namespace CozyInteriors
{
    /// <summary>What a load did. Load never throws: a file it cannot read gives error and no layout; otherwise every problem is one line in
    /// skipped (not loaded), clamped (loaded with a changed value) or invalid (loaded where it breaks a placement rule, outlined red).</summary>
    public sealed class LoadResult
    {
        /// <summary>The layout as read, or null when error is set.</summary>
        public RoomLayout layout;
        /// <summary>Items and entries that were not loaded, one line each.</summary>
        public List<string> skipped = new List<string>();
        /// <summary>Values that were changed to load (clamped positions, rounded turns, unknown finishes kept), one line each.</summary>
        public List<string> clamped = new List<string>();
        /// <summary>Items loaded where they break a placement rule, one line each; they show a red outline until moved.</summary>
        public List<string> invalid = new List<string>();
        /// <summary>Why nothing was loaded, or null.</summary>
        public string error;

        /// <summary>True when the layout was read.</summary>
        public bool Ok => error == null;

        /// <summary>One plain line for the UI.</summary>
        public string Summary()
        {
            if (!Ok) return error;
            int n = layout != null ? layout.items.Count : 0;
            var s = $"Loaded {n} item{(n == 1 ? "" : "s")}.";
            if (skipped.Count > 0) s += $" Skipped {skipped.Count}.";
            if (clamped.Count > 0) s += $" Corrected {clamped.Count} value{(clamped.Count == 1 ? "" : "s")}.";
            if (invalid.Count > 0) s += $" {invalid.Count} outlined red: move them to a free spot.";
            return s;
        }
    }
}
