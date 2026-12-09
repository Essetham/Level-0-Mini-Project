using System;
using UnityEngine;

namespace L0Demo.V14
{
    [Serializable]
    public class L0PopupModuleLayout
    {
        public float preferredWidth = 380f;
        public float preferredHeight = 120f;
    }

    [Serializable]
    public class L0PairingLayout : L0PopupModuleLayout
    {
        public float rowHeight = 72f;
        public float rowSpacing = 10f;
        public float leftColumnWidth = 92f;
        public float rightColumnWidth = 234f;
        public float lineChannelWidth = 39f;
    }

    [Serializable]
    public class L0PopupModuleSettings
    {
        public virtual L0PopupModuleSettings Clone() => new L0PopupModuleSettings();
    }

    [Serializable]
    public class L0PopupTemplateLayout
    {
        public float moduleSpacing = 14f;
        public float horizontalPadding = 28f;
        public float topContentPadding = 16f;
        public float bottomPadding = 24f;
        public float headerHeight = 56f;
        public float waveHeight = 10f;
        public float headerInset = 3f;
        public float bodyShadowPad = 24f;
        public float minWidth = 320f;
        public float maxWidth = 760f;
    }

    [Serializable]
    public class L0PopupTemplateSettings
    {
        public string title = "互动练习";
        public bool enablePassCondition = true;
        public float passDismissDelay = 1f;
        public float dismissSlideDuration = 0.42f;
        public bool enableEnterAnimation = true;
        public float enterSlideDistance = 680f;

        public L0PopupTemplateSettings Clone() => (L0PopupTemplateSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0ImageOptionConfig
    {
        public Sprite sprite;
        public bool useSpriteSheetAnimation;
        [Min(1)] public int columns = 2;
        [Min(1)] public int rows = 2;
        [Min(0.5f)] public float fps = 4f;
        public Sprite[] customFrames = Array.Empty<Sprite>();

        public L0ImageOptionConfig Clone()
        {
            var c = (L0ImageOptionConfig)MemberwiseClone();
            c.customFrames = customFrames != null ? (Sprite[])customFrames.Clone() : null;
            return c;
        }
    }

    [Serializable]
    public class L0PickImageSettings : L0PopupModuleSettings
    {
        public L0ImageOptionConfig leftOption = new L0ImageOptionConfig();
        public L0ImageOptionConfig rightOption = new L0ImageOptionConfig();
        [Range(0, 1)] public int correctIndex;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0PickImageSettings)MemberwiseClone();
            c.leftOption = leftOption?.Clone();
            c.rightOption = rightOption?.Clone();
            return c;
        }
    }

    [Serializable]
    public class L0PickWordSettings : L0PopupModuleSettings
    {
        public string leftWord = "bear";
        public string rightWord = "sun";
        [Range(0, 1)] public int correctIndex;

        public override L0PopupModuleSettings Clone() => (L0PickWordSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0ViewWordSettings : L0PopupModuleSettings
    {
        public string word = "bear";
        public AudioClip replayAudio;
        public bool showReplayButton = true;

        public override L0PopupModuleSettings Clone() => (L0ViewWordSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0ViewImageSettings : L0PopupModuleSettings
    {
        public Sprite sprite;
        public bool useSpriteSheetAnimation;
        [Min(1)] public int columns = 2;
        [Min(1)] public int rows = 2;
        [Min(0.5f)] public float fps = 4f;
        public Sprite[] customFrames = Array.Empty<Sprite>();
        public AudioClip replayAudio;
        public bool showReplayButton = true;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0ViewImageSettings)MemberwiseClone();
            c.customFrames = customFrames != null ? (Sprite[])customFrames.Clone() : null;
            return c;
        }
    }

    [Serializable]
    public class L0HelpContinueSettings : L0PopupModuleSettings
    {
        public string helpLabel = "帮我一下";

        public override L0PopupModuleSettings Clone() => (L0HelpContinueSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0VoiceInputSettings : L0PopupModuleSettings
    {
        public string targetWord = "bear";
        public bool enableAsrEvaluation = true;
        public string evalApiUrl = "https://llm-dev.valavala.com/eval-api/evaluate";
        public string authKey = "";
        [Min(0.5f)] public float maxRecordSeconds = 2f;
        [Min(8000)] public int sampleRate = 16000;
        [Min(3f)] public float requestTimeoutSeconds = 15f;

        public override L0PopupModuleSettings Clone() => (L0VoiceInputSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0PairingSettings : L0PopupModuleSettings
    {
        public Sprite[] sprites = new Sprite[3];
        public string[] words = new string[3];
        public SpriteStringSerializedDictionary pairs = new SpriteStringSerializedDictionary();
        public bool useSpriteSheetAnimation = true;
        [Min(1)] public int columns = 2;
        [Min(1)] public int rows = 2;
        [Min(0.5f)] public float fps = 4f;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0PairingSettings)MemberwiseClone();
            c.sprites = sprites != null ? (Sprite[])sprites.Clone() : null;
            c.words = words != null ? (string[])words.Clone() : null;
            c.pairs = new SpriteStringSerializedDictionary();
            if (pairs != null)
                foreach (var e in pairs.Entries)
                    c.pairs.Set(e.key, e.value);
            return c;
        }
    }
}
