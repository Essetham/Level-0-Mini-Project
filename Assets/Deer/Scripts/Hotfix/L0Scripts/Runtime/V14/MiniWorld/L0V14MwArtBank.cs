using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    [Serializable]
    public class L0V14MwArtEntry
    {
        public string key;
        public Sprite sprite;
    }

    /// <summary>Scene-serialized direct references to generated word-card sprites.</summary>
    public class L0V14MwArtBank : MonoBehaviour
    {
        public L0V14MwArtEntry[] entries = Array.Empty<L0V14MwArtEntry>();
        private readonly Dictionary<string, Sprite> _cropped = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        public Sprite Resolve(string key)
        {
            if (string.IsNullOrEmpty(key) || entries == null) return null;
            foreach (var e in entries)
            {
                if (e == null || !string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase)) continue;
                return NormalizeWordCard(key, e.sprite);
            }
            return null;
        }

        private Sprite NormalizeWordCard(string key, Sprite source)
        {
            if (source == null || source.texture == null) return source;
            if (!key.StartsWith("word.", StringComparison.OrdinalIgnoreCase)) return source;
            var tex = source.texture;
            if (tex.width < 256 || Mathf.Abs(tex.width - tex.height) > 2) return source;
            if (_cropped.TryGetValue(key, out var cached) && cached != null) return cached;
            var rect = new Rect(0f, tex.height * 0.5f, tex.width * 0.5f, tex.height * 0.5f);
            var sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f);
            sprite.name = key + ".frame0";
            _cropped[key] = sprite;
            return sprite;
        }
    }
}
