using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>All dialogue lines of one story. Sole source of story text at runtime.</summary>
    [CreateAssetMenu(fileName = "StoryLines", menuName = "L0 Demo/V14/Story Lines")]
    public class L0V14StoryLinesConfig : ScriptableObject
    {
        public string storyId;
        public string headerTitleEn;
        public string headerTitleZh;
        public string titleEn;
        public string titleZh;
        public string endingEn;
        public string endingZh;
        public L0V14StoryLine[] lines = Array.Empty<L0V14StoryLine>();

        private Dictionary<string, L0V14StoryLine> _byId;

        public L0V14StoryLine Get(string beatId)
        {
            if (string.IsNullOrEmpty(beatId)) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, L0V14StoryLine>();
                if (lines != null)
                    foreach (var line in lines)
                        if (line != null && !string.IsNullOrEmpty(line.beatId)) _byId[line.beatId] = line;
            }
            L0V14StoryLine found;
            return _byId.TryGetValue(beatId, out found) ? found : null;
        }

        private void OnValidate()
        {
            _byId = null;
        }
    }
}
