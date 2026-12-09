using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo
{
    [Serializable]
    public class L0VectorEntry
    {
        public string key;
        public Sprite sprite;
    }

    [CreateAssetMenu(fileName = "L0VectorMap", menuName = "Level 0/Vector Map")]
    public class L0VectorMap : ScriptableObject
    {
        public List<L0VectorEntry> entries = new List<L0VectorEntry>();
        private Dictionary<string, Sprite> _lookup;

        public static L0VectorMap Active { get; set; }

        public Sprite Resolve(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, Sprite>();
                foreach (var e in entries)
                    if (!string.IsNullOrEmpty(e.key)) _lookup[e.key] = e.sprite;
            }
            return _lookup.TryGetValue(key, out var sprite) ? sprite : null;
        }

        public void Set(string key, Sprite sprite)
        {
            var e = entries.Find(x => x.key == key);
            if (e == null)
            {
                e = new L0VectorEntry { key = key };
                entries.Add(e);
            }
            e.sprite = sprite;
            _lookup = null;
        }
    }
}
