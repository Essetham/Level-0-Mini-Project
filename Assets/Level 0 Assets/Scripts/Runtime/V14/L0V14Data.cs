using System;
using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    [Serializable]
    public class L0V14ChoiceOption
    {
        public string id;
        public string art;
        public string label;
        public string labelEn;
        public string labelZh;
        public string audioEn;
        public string audioZh;
    }

    [Serializable]
    public class L0V14Beat
    {
        public string id;
        public string en;
        public string zh;
        public string audioEn;
        public string audioZh;
        public string kind;
        public string scene;
        public string sceneTitle;
        public string act;
        public string actTitleEn;
        public string actTitleZh;
        public string sceneTitleZh;
        public string speaker;
        public string target;
        public string mode;
        public string answer;
        public string art;
        public string promptId;
        public string promptEn;
        public string promptZh;
        public string promptAudioEn;
        public string promptAudioZh;
        public string correctEn;
        public string correctZh;
        public string correctAudioEn;
        public string correctAudioZh;
        public L0V14ChoiceOption[] choices = Array.Empty<L0V14ChoiceOption>();
    }

    [Serializable]
    public class L0V14Story
    {
        public string id;
        public string titleEn;
        public string titleZh;
        public string endingEn;
        public string endingZh;
        public string endingArt;
        public string bgm;
        public L0V14Beat[] beats = Array.Empty<L0V14Beat>();
    }

    [Serializable]
    public class L0V14Line
    {
        public string id;
        public string en;
        public string zh;
        public string audioEn;
        public string audioZh;
    }

    [Serializable]
    public class L0V14Hotspot
    {
        public string word;
        public string en;
        public string zh;
        public string audioEn;
        public L0V14Line[] lines = Array.Empty<L0V14Line>();
    }

    [Serializable]
    public class L0V14MiniWorld
    {
        public string id;
        public string titleEn;
        public string titleZh;
        public L0V14Hotspot[] hotspots = Array.Empty<L0V14Hotspot>();
    }

    [Serializable]
    public class L0V14TheaterScene
    {
        public float start;
        public float end;
        public string caption;
        public string captionZh;
    }

    [Serializable]
    public class L0V14Theater
    {
        public string title;
        public float duration;
        public string art;
        public string audio;
        public L0V14TheaterScene[] scenes = Array.Empty<L0V14TheaterScene>();
    }

    [Serializable]
    public class L0V14Word
    {
        public string id;
        public string en;
        public string zh;
        public string audioEn;
        public string audioZh;
    }

    [Serializable]
    public class L0V14Content
    {
        public string version;
        public L0V14Story lesson1;
        public L0V14Story lesson2;
        public L0V14Story story3;
        public L0V14MiniWorld miniworld;
        public L0V14Theater theater;
        public L0V14Word[] words = Array.Empty<L0V14Word>();

        private static L0V14Content _cached;

        public static L0V14Content Load()
        {
            if (_cached != null) return _cached;
            var asset = Resources.Load<TextAsset>("L0V14/stories");
            _cached = asset != null ? JsonUtility.FromJson<L0V14Content>(asset.text) : new L0V14Content();
            if (_cached.lesson1 == null) _cached.lesson1 = new L0V14Story();
            if (_cached.lesson2 == null) _cached.lesson2 = new L0V14Story();
            if (_cached.story3 == null) _cached.story3 = new L0V14Story();
            if (_cached.miniworld == null) _cached.miniworld = new L0V14MiniWorld();
            if (_cached.theater == null) _cached.theater = new L0V14Theater();
            return _cached;
        }

        public L0V14Story Story(string id)
        {
            switch (id)
            {
                case "lesson1": return lesson1;
                case "lesson2": return lesson2;
                case "story3": return story3;
                default: return null;
            }
        }

        public int StoryIndex(string id) => id == "lesson1" ? 0 : id == "lesson2" ? 1 : id == "story3" ? 2 : -1;
    }

    [Serializable]
    public class L0V14ClipEntry
    {
        public string key;
        public AudioClip clip;
    }

    [Serializable]
    public class L0V14SpriteEntry
    {
        public string key;
        public Sprite sprite;
    }
}
