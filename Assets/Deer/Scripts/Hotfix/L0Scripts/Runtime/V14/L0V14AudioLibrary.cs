using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    [CreateAssetMenu(menuName = "Level 0/V14 Audio Library")]
    public class L0V14AudioLibrary : ScriptableObject
    {
        public L0V14ClipEntry[] entries = Array.Empty<L0V14ClipEntry>();
        private Dictionary<string, AudioClip> _map;

        public AudioClip Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_map == null)
            {
                _map = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.key) && e.clip != null)
                        _map[e.key] = e.clip;
            }
            return _map.TryGetValue(key, out var clip) ? clip : null;
        }
    }
}
