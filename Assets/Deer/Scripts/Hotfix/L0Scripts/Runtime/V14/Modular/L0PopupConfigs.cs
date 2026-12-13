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

    public enum L0ControllerTargetMode
    {
        [InspectorName("上方看图模组")] AboveViewImage = 0,
        [InspectorName("同模板所有看图模组")] AllViewImagesInTemplate = 1,
    }

    public enum L0ButtonAudioTiming
    {
        [InspectorName("按下时")] OnPressDown = 0,
        [InspectorName("点击松开时")] OnQuickTap = 1,
        [InspectorName("开始长按时")] OnHoldStart = 2,
        [InspectorName("长按满时长时")] OnHoldComplete = 3,
        [InspectorName("长按后松开时")] OnLongPressRelease = 4,
    }

    public enum L0ButtonPassTrigger
    {
        [InspectorName("不作为通过条件")] None = 0,
        [InspectorName("点击后通过")] OnQuickTap = 1,
        [InspectorName("长按满时长通过")] OnHoldComplete = 2,
        [InspectorName("长按后松开通过")] OnLongPressRelease = 3,
    }

    [Serializable]
    public abstract class L0PopupControllerSettingsBase : L0PopupModuleSettings
    {
        public L0ControllerTargetMode targetMode = L0ControllerTargetMode.AboveViewImage;
        public bool playAnimation = true;
        public bool playAudio = true;
        public AudioClip audioOverride;
    }

    [Serializable]
    public class L0SliderControllerSettings : L0PopupControllerSettingsBase
    {
        [Min(0f)] public float slideDamping = 0.1f;
        [Range(0.85f, 1f)] public float lockThreshold = 0.985f;
        [Range(0.01f, 0.3f)] public float unlockDragThreshold = 0.06f;
        [Min(0f)] public float passHoldSeconds = 1f;

        public override L0PopupModuleSettings Clone() => (L0SliderControllerSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0AudioControllerSettings : L0PopupControllerSettingsBase
    {
        public Vector2 attachBottomRightOffset = new Vector2(-32f, 32f);

        public override L0PopupModuleSettings Clone() => (L0AudioControllerSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0ButtonControllerSettings : L0PopupControllerSettingsBase
    {
        public string buttonLabel = "按住试试";
        [Min(0.05f)] public float quickTapMaxSeconds = 0.25f;
        [Min(0)] public int tapStartFrame = 0;
        [Min(0)] public int tapEndFrame = 3;
        [Min(0.01f)] public float tapPlayDuration = 0.4f;
        [Min(0.05f)] public float holdDurationSeconds = 1.5f;
        [Min(0)] public int holdStartFrame = 0;
        [Min(0)] public int holdEndFrame = 3;
        [Min(0f)] public float releaseAfterHoldSeconds = 1.5f;
        [Min(0)] public int releaseStartFrame = 3;
        [Min(0)] public int releaseEndFrame = 0;
        [Min(0.01f)] public float releasePlayDuration = 0.4f;
        public L0ButtonAudioTiming audioTiming = L0ButtonAudioTiming.OnQuickTap;
        public L0ButtonPassTrigger passTrigger = L0ButtonPassTrigger.None;
        public bool toggleOnQuickTap;

        public override L0PopupModuleSettings Clone() => (L0ButtonControllerSettings)MemberwiseClone();
    }

    public enum L0ScratchMode
    {
        [InspectorName("色卡选择·擦除上色")] ColorWithSwatch = 0,
        [InspectorName("直接擦除·改变状态")] WipeStateChange = 1,
    }

    [Serializable]
    public class L0ScratchControllerSettings : L0PopupControllerSettingsBase
    {
        public L0ScratchMode mode = L0ScratchMode.ColorWithSwatch;
        public string promptLabel = "选颜色涂一涂";
        public Color[] swatchColors =
        {
            new Color(0.93f, 0.27f, 0.25f, 1f),
            new Color(0.24f, 0.56f, 0.94f, 1f),
            new Color(0.97f, 0.78f, 0.19f, 1f),
        };
        [Min(0)] public int correctSwatchIndex = 0;
        [Range(0.2f, 0.95f)] public float clearThreshold = 0.5f;
        [Range(8f, 64f)] public float brushRadius = 22f;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0ScratchControllerSettings)MemberwiseClone();
            c.swatchColors = swatchColors != null ? (Color[])swatchColors.Clone() : Array.Empty<Color>();
            return c;
        }
    }

    [Serializable]
    public class L0CounterControllerSettings : L0PopupControllerSettingsBase
    {
        [Min(0)] public int initialCount = 0;
        [Min(1)] public int targetCount = 1;
        [Min(1)] public int maxCount = 6;
        [Min(0f)] public float passHoldSeconds = 0.75f;

        public override L0PopupModuleSettings Clone() => (L0CounterControllerSettings)MemberwiseClone();
    }

    [Serializable]
    public class L0MultiDragControllerSettings : L0PopupControllerSettingsBase
    {
        public L0MultiDragControllerSettings()
        {
            targetMode = L0ControllerTargetMode.AllViewImagesInTemplate;
        }

        public L0ImageOptionConfig[] options =
        {
            new L0ImageOptionConfig(),
            new L0ImageOptionConfig(),
        };
        public int[] targetIndices = { 0, 1 };

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0MultiDragControllerSettings)MemberwiseClone();
            if (options != null)
            {
                c.options = new L0ImageOptionConfig[options.Length];
                for (int i = 0; i < options.Length; i++)
                    c.options[i] = options[i]?.Clone();
            }
            c.targetIndices = targetIndices != null ? (int[])targetIndices.Clone() : Array.Empty<int>();
            return c;
        }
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
    public class L0ModuleTransformLayout
    {
        public bool useCustomLayout;
        public Vector2 anchorMin = new Vector2(0.5f, 0.5f);
        public Vector2 anchorMax = new Vector2(0.5f, 0.5f);
        public Vector2 pivot = new Vector2(0.5f, 0.5f);
        public Vector2 anchoredPosition = Vector2.zero;
        public Vector2 sizeDelta = new Vector2(360f, 156f);
        public Vector3 localScale = Vector3.one;

        public L0ModuleTransformLayout Clone() => (L0ModuleTransformLayout)MemberwiseClone();

        public void CaptureFrom(RectTransform rt, bool markCustom = true)
        {
            if (rt == null) return;
            anchorMin = rt.anchorMin;
            anchorMax = rt.anchorMax;
            pivot = rt.pivot;
            anchoredPosition = rt.anchoredPosition;
            sizeDelta = rt.sizeDelta;
            localScale = rt.localScale;
            useCustomLayout = markCustom;
        }

        public void ApplyTo(RectTransform rt)
        {
            if (rt == null || !useCustomLayout) return;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            rt.localScale = localScale;
        }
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
        public bool useCustomLayout;
        public Vector2 customPanelSize = new Vector2(416f, 340f);
        public Vector2 customContentSize = new Vector2(360f, 228f);
        public Vector2 customContentAnchoredPosition = new Vector2(0f, -85f);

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

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0ViewImageSettings)MemberwiseClone();
            c.customFrames = customFrames != null ? (Sprite[])customFrames.Clone() : null;
            return c;
        }
    }

    [Serializable]
    public class L0SliderAnimSettings : L0PopupModuleSettings
    {
        public Sprite sprite;
        public bool useSpriteSheetAnimation = true;
        [Min(1)] public int columns = 2;
        [Min(1)] public int rows = 2;
        public Sprite[] customFrames = Array.Empty<Sprite>();
        [Min(0f)] public float slideDamping = 0.1f;
        [Range(0.85f, 1f)] public float lockThreshold = 0.985f;
        [Range(0.01f, 0.3f)] public float unlockDragThreshold = 0.06f;
        public AudioClip completeAudio;
        [Min(0f)] public float passHoldSeconds = 1f;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0SliderAnimSettings)MemberwiseClone();
            c.customFrames = customFrames != null ? (Sprite[])customFrames.Clone() : null;
            return c;
        }
    }



    [Serializable]
    public class L0AnimatorModuleSettings : L0PopupModuleSettings
    {
        public RuntimeAnimatorController animatorController;
        public string stateName = "";
        [Min(0)] public int layerIndex = 0;
        [Min(1)] public int totalFrames = 30;
        [Min(0.1f)] public float playbackSpeed = 1f;
        public AudioClip replayAudio;

        public override L0PopupModuleSettings Clone() => (L0AnimatorModuleSettings)MemberwiseClone();
    }


    [Serializable]
    public class L0DragControllerSettings : L0PopupControllerSettingsBase
    {
        public L0DragControllerSettings()
        {
            targetMode = L0ControllerTargetMode.AllViewImagesInTemplate;
        }

        public L0ImageOptionConfig leftOption = new L0ImageOptionConfig();
        public L0ImageOptionConfig rightOption = new L0ImageOptionConfig();
        [Range(0, 1)] public int correctIndex;

        public override L0PopupModuleSettings Clone()
        {
            var c = (L0DragControllerSettings)MemberwiseClone();
            c.leftOption = leftOption?.Clone();
            c.rightOption = rightOption?.Clone();
            return c;
        }
    }

    [Serializable]
    public class L0WindowModuleSettings : L0PopupModuleSettings
    {
        [Min(0f)] public float cornerRadius = 24f;
        [Min(0.5f)] public float borderThickness = 6f;
        public Color borderColor = new Color(0.45f, 0.74f, 0.52f, 1f);
        public bool allowClicksThroughWindow = true;

        public override L0PopupModuleSettings Clone() => (L0WindowModuleSettings)MemberwiseClone();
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
