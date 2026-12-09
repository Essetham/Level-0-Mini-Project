using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo
{
    [Serializable]
    public class L0ArtEntry
    {
        public string key;
        public Sprite generated;
        public Sprite project;
    }

    [CreateAssetMenu(fileName = "L0ArtMap", menuName = "Level 0/Art Map")]
    public class L0ArtMap : ScriptableObject
    {
        public List<L0ArtEntry> entries = new List<L0ArtEntry>();

        private Dictionary<string, L0ArtEntry> _lookup;

        public static L0ArtMap Active { get; set; }

        public Sprite Resolve(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, L0ArtEntry>();
                foreach (var e in entries)
                    if (!string.IsNullOrEmpty(e.key)) _lookup[e.key] = e;
            }
            return _lookup.TryGetValue(key, out var entry) ? (entry.project ? entry.project : entry.generated) : null;
        }

        public Sprite Generated(string key)
        {
            if (_lookup == null) Resolve(string.Empty);
            return _lookup != null && _lookup.TryGetValue(key, out var e) ? e.generated : null;
        }

        public void RebuildLookup() => _lookup = null;

        public void Set(string key, Sprite generated, Sprite project = null)
        {
            var e = entries.Find(x => x.key == key);
            if (e == null)
            {
                e = new L0ArtEntry { key = key };
                entries.Add(e);
            }
            e.generated = generated;
            e.project = project;
            _lookup = null;
        }
    }
}
