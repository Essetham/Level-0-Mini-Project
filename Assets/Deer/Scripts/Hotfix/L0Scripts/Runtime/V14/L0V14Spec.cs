using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>
    /// Resolved 1.4 lesson/popup metrics (CSS at a 1024x768 container, logical px).
    /// Source of truth: the 1.4 HTML style block; see tools/l0_v14/bake_ui14_sprites.py.
    /// </summary>
    public static class L0V14Spec
    {
        public const float W = 1024f;
        public const float H = 768f;

        // palette
        public static readonly Color Ink = Hex("#35473b");
        public static readonly Color BookInk = Hex("#3c5141");
        public static readonly Color Muted = Hex("#69765a");
        public static readonly Color Rust = Hex("#b76c50");
        public static readonly Color Purple = Hex("#7545a3");
        public static readonly Color Edge = Hex("#d7c39d");
        public static readonly Color Footer = Hex("#969b89");
        public static readonly Color Paper = Hex("#fffaf0");
        public static readonly Color ToolbarText = Hex("#305247");
        public static readonly Color Gold = Hex("#b28736");
        public static readonly Color GreenButton = Hex("#789362");
        public static readonly Color GreenDeep = Hex("#4b694f");
        public static readonly Color PurpleSoft = Hex("#efe5f4");
        // Storybook × Vala Hybrid palette
        public static readonly Color ValaPurple = Hex("#7A5ADB");
        public static readonly Color ValaYellow = Hex("#FED938");
        public static readonly Color ValaYellowText = Hex("#B35F0F");
        public static readonly Color ValaCyan = Hex("#6FD3FA");
        public static readonly Color ValaCyanText = Hex("#0E6D94");
        public static readonly Color ValaGreen = Hex("#4EC789");
        public static readonly Color ValaGreenText = Hex("#175837");
        public static readonly Color ValaCloseRed = Hex("#F5553B");
        public static readonly Color ValaCloseIcon = Hex("#5A140D");
        public static readonly Color WarmPaper = Hex("#FFFDF7");
        public static readonly Color WarmWell = Hex("#F5F1E6");
        public static readonly Color WarmInk = Hex("#332B47");
        public static readonly Color ValaSelectedBg = Hex("#BBE8FC");
        public static readonly Color ValaCorrectBg = Hex("#E1F9EB");
        public static readonly Color ValaPassGreen = Hex("#17D076");
        public static readonly Color ValaWrongBg = Hex("#FFE5E0");
        public static readonly Color ValaHintBg = Hex("#FFF3C4");
        public static readonly Color ValaPairDoneB = Hex("#EFE9FF");

        // sprites (Art/UI14)
        public const string SPanelNarration = "panel_narration";
        public const string SPanelStrip = "panel_strip";
        public const string SPanelGloss = "panel_gloss";
        public const string SPanelEnding = "panel_ending";
        public const string SPanelSpeech = "panel_speech";
        public const string SPanelChoice = "panel_choice";
        public const string SBtnToolbar = "btn_toolbar";
        public const string SBtnPillLanguage = "btn_pill_language";
        public const string SBtnPillMusic = "btn_pill_music";
        public const string SBtnPillZoom = "btn_pill_zoom";
        public const string SBtnResume = "btn_resume";
        public const string SCardChoice = "card_choice";
        public const string SCardEndingArt = "card_ending_art";
        public const string SBtnEndingHome = "btn_ending_home";
        public const string SBtnEndingReplay = "btn_ending_replay";
        public const string SBtnPrimary = "btn_primary";
        public const string SBtnSecondary = "btn_secondary";
        public const string SLabelHover = "label_hover";
        public const string SItemStripActive = "item_strip_active";
        public const string SBadgeCount = "badge_count";
        public const string SCardSpeechInner = "card_speech_inner";
        public const string SBtnSpeechReplay = "btn_speech_replay";
        public const string SBtnSpeechMic = "btn_speech_mic";
        public const string SCardChoiceHeader = "card_choice_header";
        public const string SBtnCloseRed = "btn_close_red";
        public const string SBtnGreenGo = "btn_green_go";
        public const string SPanelTemplateBody = "panel_template_body";
        public const string SPanelTemplateHeaderWave = "panel_template_header_wave";
        public const string SPanelTemplateWaveTile = "panel_template_wave_tile";
        public const string SBtnVoiceReplayPill = "btn_voice_replay_pill";
        public const string SBadgeCorrectCheck = "badge_correct_check";
        public const string SBtnMicPass = "btn_mic_pass";
        public const string SPanelInteractWide = "panel_interact_wide";
        public const string SPanelWordPair = "panel_word_pair";
        public const string SCardPairItem = "card_pair_item";

        // lesson chrome
        public const float HeaderTop = 22f;
        public const float HeaderSide = 30f;
        public const float ToolbarButton = 42f;
        public const float ToolbarGap = 5f;
        public const float LanguageWidth = 86f;
        public const float MusicWidth = 64f;
        public const float TitleLeft = 32f;
        public const float TitleTop = 98f;
        public const float TitleSize = 24f;
        public const float ZoomTop = 98f;
        public const float ZoomRight = 32f;
        public const float NarrationBottom = 76f;
        public const float NarrationMaxWidth = 770f;
        public const float NarrationHeight = 66f;
        public const float NarrationRadius = 20f;
        public const float CaptionPrimary = 27f;
        public const float CaptionSecondary = 11f;
        public const float ReplayButton = 49f;
        public const float StripBottom = 16f;
        public const float StripWidth = 600f;
        public const float StripHeight = 46f;
        public const float StripItemHeight = 36f;
        public const float StripWordSize = 14f;
        public const float FooterBottom = 17f;
        public const float FooterSize = 9f;

        // popups
        public const float SpeechW = 394f;
        public const float SpeechH = 356f;
        public const float ChoiceW = 470f;
        public const float ChoiceH = 316f;
        public const float ChoiceCardW = 205f;
        public const float ChoiceCardH = 196f;
        public const float PauseResume = 92f;
        public const float EndingW = 410f;
        public const float EndingH = 326f;
        public const float EndingArtW = 146f;
        public const float EndingArtH = 100f;
        public const float EndingBtnH = 76f;
        public const float GlossW = 350f;
        public const float GlossH = 500f;
        public const float GlossPictureW = 180f;
        public const float GlossPictureH = 140f;
        public const float GlossWordSize = 48f;

        public static Color Hex(string hex)
        {
            if (hex.StartsWith("#")) hex = hex.Substring(1);
            byte r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
            byte g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
            byte b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
