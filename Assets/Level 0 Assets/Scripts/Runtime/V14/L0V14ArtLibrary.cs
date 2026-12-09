using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    [CreateAssetMenu(menuName = "Level 0/V14 Art Library")]
    public class L0V14ArtLibrary : ScriptableObject
    {
        public L0V14SpriteEntry[] entries = Array.Empty<L0V14SpriteEntry>();
        private Dictionary<string, Sprite> _map;

        public Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_map == null)
            {
                _map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.key) && e.sprite != null)
                        _map[e.key] = e.sprite;
            }
            return _map.TryGetValue(key, out var sprite) ? sprite : null;
        }
    }
}
