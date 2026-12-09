using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>All popup text of one story. Sole source of popup copy at runtime.</summary>
    [CreateAssetMenu(fileName = "StoryPopups", menuName = "L0 Demo/V14/Story Popups")]
    public class L0V14StoryPopupsConfig : ScriptableObject
    {
        public string storyId;

        [Header("Choice popup")]
        public string instructionEn = "Choose the right one";
        public string instructionZh = "选一张图";
        public string audioToTextInstructionEn = "Choose the right word";
        public string audioToTextInstructionZh = "选出对应的词";
        public string matchInstructionEn = "Tap the matching picture";
        public string matchInstructionZh = "点出对应的图";

        [Header("Speech popup")]
        public string speechGoalEn = "Say it";
        public string speechGoalZh = "说出来";

        [Header("Ending popup")]
        public string endingHomeEn = "Back to lessons";
        public string endingHomeZh = "返回书架";
        public string endingReplayEn = "Play again";
        public string endingReplayZh = "再玩一次";

        public L0V14StoryPopup[] popups = Array.Empty<L0V14StoryPopup>();

        private Dictionary<string, L0V14StoryPopup> _byId;

        public L0V14StoryPopup Get(string beatId)
        {
            if (string.IsNullOrEmpty(beatId)) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, L0V14StoryPopup>();
                if (popups != null)
                    foreach (var popup in popups)
                        if (popup != null && !string.IsNullOrEmpty(popup.beatId)) _byId[popup.beatId] = popup;
            }
            L0V14StoryPopup found;
            return _byId.TryGetValue(beatId, out found) ? found : null;
        }

        private void OnValidate()
        {
            _byId = null;
        }
    }
}
