using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyInteriors
{
    /// <summary>Every placeable item, sorted by id, plus the renamed ids that old layouts may still use.</summary>
    public class CozyCatalog : ScriptableObject
    {
        /// <summary>An id that was renamed: layouts saved with oldId load as newId.</summary>
        [Serializable]
        public struct Alias
        {
            /// <summary>The id in old layouts, and the id it loads as.</summary>
            public string oldId, newId;
        }

        /// <summary>Every placeable item, sorted by id. Call Rebuild after changing it at runtime.</summary>
        public List<CatalogEntry> entries = new List<CatalogEntry>();
        /// <summary>Renamed ids that old layouts may still use.</summary>
        public List<Alias> aliases = new List<Alias>();

        Dictionary<string, CatalogEntry> byId;
        int builtFrom; // entries.Count when byId was built; null entries and duplicate ids make the table smaller than the list

        /// <summary>Finds an entry by id, or by an old id through the alias table.</summary>
        public bool TryGet(string id, out CatalogEntry entry)
        {
            entry = null;
            if (id == null) return false;
            if (byId == null || builtFrom != entries.Count) Rebuild();
            if (byId.TryGetValue(id, out entry)) return true;
            foreach (var a in aliases)
                if (a.oldId == id) return a.newId != null && byId.TryGetValue(a.newId, out entry);
            return false;
        }

        /// <summary>Builds the id lookup again. Adding or removing entries does this by itself; call it after replacing or renaming one at runtime.</summary>
        public void Rebuild()
        {
            byId = new Dictionary<string, CatalogEntry>(entries.Count, StringComparer.Ordinal);
            foreach (var e in entries) if (e != null && e.id != null) byId[e.id] = e;
            builtFrom = entries.Count;
        }

        void OnValidate() => byId = null;

        void OnEnable() => byId = null;
    }
}
