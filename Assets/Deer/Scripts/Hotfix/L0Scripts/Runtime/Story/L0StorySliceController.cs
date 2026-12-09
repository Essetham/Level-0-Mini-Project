using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StorySliceController : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private Button btnBack;
        [SerializeField] private TMP_Text brandLabel;
        [SerializeField] private Button btnSound;
        [SerializeField] private TMP_Text soundLabel;
        [SerializeField] private Image soundIcon;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundMutedSprite;
        [SerializeField] private Button btnPause;
        [SerializeField] private GameObject[] wordPillRoots = new GameObject[4];
        [SerializeField] private TMP_Text[] wordPillLabels = new TMP_Text[4];
        [SerializeField] private TMP_Text[] wordPillCounts = new TMP_Text[4];
        [SerializeField] private Image[] wordPillBgs = new Image[4];

        [Header("Stage Overlays")]
        [SerializeField] private GameObject hoverLabelRoot;
        [SerializeField] private TMP_Text hoverLabelText;
        [SerializeField] private GameObject hotspotsRoot;
        [SerializeField] private TMP_Text[] hotspotLabels = new TMP_Text[0];

        [Header("Bottom Narration & Navigation")]
        [SerializeField] private GameObject narrationRoot;
        [SerializeField] private Button btnReplay;
        [SerializeField] private GameObject speakerPortraitRoot;
        [SerializeField] private TMP_Text primaryCaption;
        [SerializeField] private GameObject captionTranslationRoot;
        [SerializeField] private TMP_Text captionTranslationHeading;
        [SerializeField] private TMP_Text captionTranslationText;
        [SerializeField] private Button btnHelp;
        [SerializeField] private GameObject bookNavRoot;
        [SerializeField] private Button btnPrev;
        [SerializeField] private Button btnPageReplay;
        [SerializeField] private Button btnNext;
        [SerializeField] private TMP_Text footerNote;

        [Header("Modal Mount")]
        [SerializeField] private RectTransform modalLayer;

        [Header("Test HUD")]
        [SerializeField] private GameObject testPanelBody;
        [SerializeField] private Button btnToggleTestPanel;
        [SerializeField] private Image toggleTestIcon;
        [SerializeField] private Sprite chevronDownSprite;
        [SerializeField] private Sprite chevronUpSprite;
        [SerializeField] private RectTransform popupButtonsRoot;

        private static readonly string[] WordsEn = { "sleep", "sun", "bear", "wake-up" };
        private static readonly string[] WordsZh = { "睡觉", "太阳", "小熊", "醒来" };
        private static readonly Color PillIdle = new Color(1f, 0.992f, 0.969f, 1f);
        private static readonly Color PillActive = new Color(1f, 0.82f, 0.42f, 1f);
        private static readonly Color SoundOn = new Color(1f, 0.992f, 0.969f, 1f);
        private static readonly Color SoundOff = new Color(0.78f, 0.73f, 0.66f, 1f);

        private readonly int[] wordCounts = new int[4];
        private string language = "zh";
        private bool lunaSpeaking;
        private bool translationVisible;
        private bool bookMode;
        private bool hotspotsVisible;
        private bool hoverVisible;
        private bool muted;
        private int activeWord = -1;

        public RectTransform ModalLayer => modalLayer;
        public RectTransform PopupButtonsRoot => popupButtonsRoot;
        public string Language => language;

        private void Awake()
        {
            Wire(btnBack, () => SetFooterStatus(L10n("返回故事书架", "Back to bookshelf")));
            Wire(btnSound, ToggleMute);
            Wire(btnPause, () => SetFooterStatus(L10n("暂停面板将在 Step 2 接入", "Pause panel arrives in Step 2")));
            Wire(btnReplay, () => SetFooterStatus(L10n("重播当前句子", "Replaying current sentence")));
            Wire(btnHelp, () => SetFooterStatus(L10n("帮助提示将在 Step 2 接入", "Help panel arrives in Step 2")));
            Wire(btnPrev, () => SetFooterStatus(L10n("上一页（示例页边界）", "Previous page (sample boundary)")));
            Wire(btnPageReplay, () => SetFooterStatus(L10n("重播本页", "Replay this page")));
            Wire(btnNext, () => SetFooterStatus(L10n("下一页（示例页边界）", "Next page (sample boundary)")));
            Wire(btnToggleTestPanel, ToggleTestPanel);

            if (primaryCaption != null)
            {
                var captionButton = primaryCaption.GetComponentInParent<Button>();
                Wire(captionButton, () => SetFooterStatus(L10n("点击句子：发音/翻译入口占位", "Caption tapped: audio/translation placeholder")));
            }

            if (hotspotsRoot != null)
            {
                var hotspotButtons = hotspotsRoot.GetComponentsInChildren<Button>(true);
                foreach (var hotspotButton in hotspotButtons)
                {
                    var captured = hotspotButton;
                    Wire(captured, () => SetFooterStatus(L10n(
                        "热点：" + PrettyHotspotName(captured.name),
                        "Hotspot: " + PrettyHotspotName(captured.name))));
                }
            }
        }

        private void Start()
        {
            ApplyAll();
            SetFooterStatus(L10n("Story Slice 已就绪 · 点击任意持久 UI 测试", "Story Slice ready · click any persistent UI control"));
        }

        public void ToggleLanguage()
        {
            language = language == "zh" ? "en" : "zh";
            ApplyLanguage();
            ApplySpeakerMode();
            ApplyMuteVisual();
            SetFooterStatus(language == "zh" ? "语言：中英双语" : "Language: English ABC");
        }

        public void ToggleSpeakerMode()
        {
            lunaSpeaking = !lunaSpeaking;
            ApplySpeakerMode();
            SetFooterStatus(lunaSpeaking
                ? L10n("说话人：Luna 对话", "Speaker: Luna dialogue")
                : L10n("说话人：旁白", "Speaker: Narrator"));
        }

        public void CycleWordHighlight()
        {
            activeWord = (activeWord + 1) % 4;
            wordCounts[activeWord]++;
            ApplyWordStrip();
            SetFooterStatus(L10n(
                "高亮单词：" + WordsEn[activeWord] + " ×" + wordCounts[activeWord],
                "Highlighted word: " + WordsEn[activeWord] + " ×" + wordCounts[activeWord]));
        }

        public void ToggleTranslationBubble()
        {
            translationVisible = !translationVisible;
            ApplyTranslationBubble();
            SetFooterStatus(translationVisible
                ? L10n("显示中文释义气泡", "Translation bubble shown")
                : L10n("隐藏中文释义气泡", "Translation bubble hidden"));
        }

        public void ToggleBookNav()
        {
            bookMode = !bookMode;
            ApplyBookMode();
            SetFooterStatus(bookMode
                ? L10n("页尾模式：显示翻页导航", "Page-end mode: book navigation shown")
                : L10n("阅读模式：显示旁白条", "Reading mode: narration bar shown"));
        }

        public void ToggleHotspots()
        {
            hotspotsVisible = !hotspotsVisible;
            ApplyHotspots();
            SetFooterStatus(hotspotsVisible
                ? L10n("显示场景热点", "Hotspots shown")
                : L10n("隐藏场景热点", "Hotspots hidden"));
        }

        public void ToggleHoverLabel()
        {
            hoverVisible = !hoverVisible;
            ApplyHoverLabel();
            SetFooterStatus(hoverVisible
                ? L10n("显示悬浮单词标签", "Hover label shown")
                : L10n("隐藏悬浮单词标签", "Hover label hidden"));
        }

        public void ToggleMute()
        {
            muted = !muted;
            ApplyMuteVisual();
            SetFooterStatus(muted
                ? L10n("声音：静音", "Sound: muted")
                : L10n("声音：开启", "Sound: on"));
        }

        public void ToggleTestPanel()
        {
            if (testPanelBody == null) return;
            testPanelBody.SetActive(!testPanelBody.activeSelf);
            if (toggleTestIcon != null)
                toggleTestIcon.sprite = testPanelBody.activeSelf ? chevronUpSprite : chevronDownSprite;
        }

        public void SetFooterStatus(string msg)
        {
            if (footerNote != null) footerNote.text = msg;
            Debug.Log("[L0StorySlice] " + msg, this);
        }

        private void ApplyAll()
        {
            ApplyLanguage();
            ApplySpeakerMode();
            ApplyWordStrip();
            ApplyTranslationBubble();
            ApplyBookMode();
            ApplyHotspots();
            ApplyHoverLabel();
            ApplyMuteVisual();
        }

        private void ApplyLanguage()
        {
            bool zh = language == "zh";
            if (brandLabel != null)
                brandLabel.text = zh ? "LUNA'S ROOM · 露娜的房间" : "LUNA'S ROOM";

            for (int i = 0; i < 4; i++)
            {
                if (i < wordPillLabels.Length && wordPillLabels[i] != null)
                    wordPillLabels[i].text = zh ? WordsEn[i] + "\n" + WordsZh[i] : WordsEn[i].ToUpperInvariant();
            }

            SetButtonLabel(btnPrev, zh ? "上一页" : "PREV");
            SetButtonLabel(btnPageReplay, zh ? "重播本页" : "REPLAY");
            SetButtonLabel(btnNext, zh ? "下一页" : "NEXT");

            string[] hotspotEn = { "book", "ball", "Luna" };
            string[] hotspotZh = { "书", "皮球", "露娜" };
            for (int i = 0; i < hotspotLabels.Length; i++)
            {
                if (hotspotLabels[i] == null) continue;
                int wordIndex = Mathf.Min(i, hotspotEn.Length - 1);
                hotspotLabels[i].text = zh
                    ? hotspotEn[wordIndex] + " · " + hotspotZh[wordIndex]
                    : hotspotEn[wordIndex].ToUpperInvariant();
            }

            if (hoverLabelText != null)
                hoverLabelText.text = zh ? "bed · 床" : "BED";
            if (captionTranslationHeading != null)
                captionTranslationHeading.text = zh ? "中文释义" : "TRANSLATION";
            ApplyCaptionText();
        }

        private void ApplySpeakerMode()
        {
            if (speakerPortraitRoot != null) speakerPortraitRoot.SetActive(lunaSpeaking);
            ApplyCaptionText();
        }

        private void ApplyCaptionText()
        {
            bool zh = language == "zh";
            string en = lunaSpeaking
                ? "“I’m still sleepy… but the sun is waking up!”"
                : "Luna is sleeping in her cozy bed.";
            string zhText = lunaSpeaking
                ? "“我还想再睡一会儿……可是太阳已经醒啦！”"
                : "露娜正在暖暖的被窝里睡觉。";

            if (primaryCaption != null)
            {
                primaryCaption.text = zh ? en + "\n" + zhText : en;
                primaryCaption.fontSize = zh ? 34f : 44f;
            }
            if (captionTranslationText != null)
                captionTranslationText.text = zhText.Trim('“', '”');
        }

        private void ApplyWordStrip()
        {
            for (int i = 0; i < 4; i++)
            {
                if (i < wordPillBgs.Length && wordPillBgs[i] != null)
                    wordPillBgs[i].color = i == activeWord ? PillActive : PillIdle;
                if (i < wordPillCounts.Length && wordPillCounts[i] != null)
                    wordPillCounts[i].text = wordCounts[i].ToString();
                if (i < wordPillRoots.Length && wordPillRoots[i] != null)
                    wordPillRoots[i].transform.localScale = i == activeWord ? Vector3.one * 1.06f : Vector3.one;
            }
        }

        private void ApplyTranslationBubble()
        {
            if (captionTranslationRoot != null) captionTranslationRoot.SetActive(translationVisible);
        }

        private void ApplyBookMode()
        {
            if (narrationRoot != null) narrationRoot.SetActive(!bookMode);
            if (bookNavRoot != null) bookNavRoot.SetActive(bookMode);
        }

        private void ApplyHotspots()
        {
            if (hotspotsRoot != null) hotspotsRoot.SetActive(hotspotsVisible);
        }

        private void ApplyHoverLabel()
        {
            if (hoverLabelRoot != null) hoverLabelRoot.SetActive(hoverVisible);
        }

        private void ApplyMuteVisual()
        {
            if (soundLabel != null)
                soundLabel.text = muted ? (language == "zh" ? "静音" : "MUTE") : (language == "zh" ? "有声" : "ON");
            var image = btnSound != null ? btnSound.targetGraphic as Image : null;
            if (image != null) image.color = muted ? SoundOff : SoundOn;
            if (soundIcon != null) soundIcon.sprite = muted ? soundMutedSprite : soundOnSprite;
        }

        private static void Wire(Button button, UnityAction action)
        {
            if (button != null && action != null) button.onClick.AddListener(action);
        }

        private string L10n(string zh, string en) => language == "zh" ? zh : en;

        private static string PrettyHotspotName(string objectName)
        {
            return objectName != null && objectName.StartsWith("Hotspot_") ? objectName.Substring("Hotspot_".Length) : objectName;
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (button == null) return;
            var labels = button.GetComponentsInChildren<TMP_Text>(true);
            foreach (var label in labels)
            {
                if (label.name != "Label") continue;
                label.text = text;
                return;
            }
            if (labels.Length > 0) labels[0].text = text;
        }
    }
}
