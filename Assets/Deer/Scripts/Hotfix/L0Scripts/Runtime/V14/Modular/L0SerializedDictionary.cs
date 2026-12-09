using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    [Serializable]
    public class L0SerializedDictionary<TKey, TValue> : ISerializationCallbackReceiver
    {
        [Serializable]
        public struct Entry
        {
            public TKey key;
            public TValue value;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();
        private Dictionary<TKey, TValue> _map;

        public int Count => entries.Count;
        public IReadOnlyList<Entry> Entries => entries;

        private Dictionary<TKey, TValue> Map
        {
            get
            {
                if (_map == null) RebuildMap();
                return _map;
            }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (key == null)
            {
                value = default;
                return false;
            }
            return Map.TryGetValue(key, out value);
        }

        public void Set(TKey key, TValue value)
        {
            if (key == null) return;
            for (int i = entries.Count - 1; i >= 0; i--)
                if (EqualityComparer<TKey>.Default.Equals(entries[i].key, key)) entries.RemoveAt(i);
            entries.Add(new Entry { key = key, value = value });
            Map[key] = value;
        }

        public bool Remove(TKey key)
        {
            bool removed = false;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (!EqualityComparer<TKey>.Default.Equals(entries[i].key, key)) continue;
                entries.RemoveAt(i);
                removed = true;
            }
            if (_map != null) _map.Remove(key);
            return removed;
        }

        public void Clear()
        {
            entries.Clear();
            if (_map != null) _map.Clear();
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            RebuildMap();
        }

        private void RebuildMap()
        {
            _map = new Dictionary<TKey, TValue>();
            for (int i = 0; i < entries.Count; i++)
            {
                var key = entries[i].key;
                if (key == null) continue;
                _map[key] = entries[i].value;
            }
        }
    }

    [Serializable]
    public class SpriteStringSerializedDictionary : L0SerializedDictionary<Sprite, string>
    {
    }
}
