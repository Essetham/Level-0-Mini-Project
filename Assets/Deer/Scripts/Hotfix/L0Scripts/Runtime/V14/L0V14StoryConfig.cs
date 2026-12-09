using System;
using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>One scripted line of a 1.4 story, keyed by the beat id from the story graph.</summary>
    [Serializable]
    public class L0V14StoryLine
    {
        public string beatId;
        public string en;
        public string zh;
        public string audioEn;
        public string audioZh;
        public string speaker;
    }

    [Serializable]
    public class L0V14StoryPopupChoice
    {
        public string id;
        public string labelEn;
        public string labelZh;
        public string audioEn;
        public string audioZh;
    }

    /// <summary>Popup content of one interactive beat (choice cards, correct feedback, speech prompt).</summary>
    [Serializable]
    public class L0V14StoryPopup
    {
        public string beatId;
        public string instructionEn;
        public string instructionZh;
        public string promptEn;
        public string promptZh;
        public string promptAudioEn;
        public string promptAudioZh;
        public string speechGoalEn;
        public string speechGoalZh;
        public string correctEn;
        public string correctZh;
        public string correctAudioEn;
        public string correctAudioZh;
        public L0V14StoryPopupChoice[] choices = Array.Empty<L0V14StoryPopupChoice>();
    }

    /// <summary>Loads the per-story scripted text assets from Resources/L0V14/StoryConfigs.</summary>
    public static class L0V14StoryConfigs
    {
        public const string Folder = "L0V14/StoryConfigs/";

        public static L0V14StoryLinesConfig LoadLines(string storyId)
        {
            return Resources.Load<L0V14StoryLinesConfig>(Folder + FilePrefix(storyId) + "Lines");
        }

        public static L0V14StoryPopupsConfig LoadPopups(string storyId)
        {
            return Resources.Load<L0V14StoryPopupsConfig>(Folder + FilePrefix(storyId) + "Popups");
        }

        private static string FilePrefix(string storyId)
        {
            switch (storyId)
            {
                case "lesson2": return "Lesson2";
                case "story3": return "Story3";
                case "lesson1": return "Lesson1";
                default: return storyId;
            }
        }
    }
}
