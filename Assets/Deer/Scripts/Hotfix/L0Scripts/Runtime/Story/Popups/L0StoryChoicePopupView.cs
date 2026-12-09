using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryChoicePopupView : L0StoryPopupViewBase
    {
        private static readonly string[] ModeIds = { "audio-pic", "text-pic", "audio-text", "match" };
        private static readonly Color CardIdle = new Color(1f, 0.992f, 0.969f, 1f);
        private static readonly Color CardCorrect = new Color(0.69f, 0.86f, 0.58f, 1f);
        private static readonly Color CardRetry = new Color(0.94f, 0.61f, 0.49f, 1f);
        private static readonly Color CardSelected = new Color(1f, 0.82f, 0.42f, 1f);

        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnReplay;
        [SerializeField] private TMP_Text targetWordText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Button[] modeButtons = new Button[4];
        [SerializeField] private TMP_Text[] modeButtonLabels = new TMP_Text[4];
        [SerializeField] private Image[] modeButtonBgs = new Image[4];
        [SerializeField] private GameObject cardsContainer;
        [SerializeField] private GameObject matchContainer;
        [SerializeField] private Button[] choiceButtons = new Button[2];
        [SerializeField] private Image[] choiceCardBgs = new Image[2];
        [SerializeField] private TMP_Text[] choiceCardTexts = new TMP_Text[2];
        [SerializeField] private Image[] choiceCardImages = new Image[2];
        [SerializeField] private Button[] matchWordButtons = new Button[2];
        [SerializeField] private Image[] matchWordBgs = new Image[2];
        [SerializeField] private Button[] matchPictureButtons = new Button[2];
        [SerializeField] private Image[] matchPictureBgs = new Image[2];
        [SerializeField] private GameObject[] matchConnectors = new GameObject[2];

        private string mode = "audio-pic";
        private int selectedWord = -1;
        private readonly bool[] matched = new bool[2];

        private void Awake()
        {
            Wire(btnClose, Close);
            Wire(btnReplay, () => SetFeedback(L10n("播放题目音频（占位）", "Playing question audio (placeholder)"), false));
            for (int i = 0; i < modeButtons.Length; i++)
            {
                int captured = i;
                Wire(modeButtons[i], () => SetMode(ModeIds[captured]));
            }
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int captured = i;
                Wire(choiceButtons[i], () => AcceptChoice(captured));
            }
            for (int i = 0; i < matchWordButtons.Length; i++)
            {
                int captured = i;
                Wire(matchWordButtons[i], () => SelectWord(captured));
            }
            for (int i = 0; i < matchPictureButtons.Length; i++)
            {
                int captured = i;
                Wire(matchPictureButtons[i], () => SelectPicture(captured));
            }
            SetMode(mode);
            ApplyLanguage();
        }

        public void SetMode(string nextMode)
        {
            mode = string.IsNullOrEmpty(nextMode) ? "audio-pic" : nextMode;
            bool match = mode == "match";
            if (cardsContainer != null) cardsContainer.SetActive(!match);
            if (matchContainer != null) matchContainer.SetActive(match);
            for (int i = 0; i < modeButtonBgs.Length; i++)
            {
                if (modeButtonBgs[i] != null)
                    modeButtonBgs[i].color = ModeIds[i] == mode ? CardSelected : CardIdle;
            }
            ResetRound();
            ApplyLanguage();
        }

        public void AcceptChoice(int index)
        {
            bool correct = index == 0;
            for (int i = 0; i < choiceCardBgs.Length; i++)
                if (choiceCardBgs[i] != null) choiceCardBgs[i].color = i == index ? (correct ? CardCorrect : CardRetry) : CardIdle;
            SetFeedback(correct ? L10n("答对啦！", "Correct!") : L10n("再试一次", "Try again"), !correct);
        }

        public void SelectWord(int index)
        {
            if (matched[index]) return;
            selectedWord = index;
            for (int i = 0; i < matchWordBgs.Length; i++)
                if (matchWordBgs[i] != null) matchWordBgs[i].color = i == selectedWord ? CardSelected : (matched[i] ? CardCorrect : CardIdle);
        }

        public void SelectPicture(int index)
        {
            if (selectedWord < 0)
            {
                SetFeedback(L10n("先选一个英文单词", "Choose a word first"), true);
                return;
            }
            bool correct = selectedWord == index;
            matched[index] = correct || matched[index];
            if (matchConnectors[index] != null) matchConnectors[index].SetActive(correct);
            if (matchWordBgs[selectedWord] != null) matchWordBgs[selectedWord].color = correct ? CardCorrect : CardRetry;
            if (matchPictureBgs[index] != null) matchPictureBgs[index].color = correct ? CardCorrect : CardRetry;
            SetFeedback(correct ? L10n("连线成功！", "Matched!") : L10n("再试一次", "Try again"), !correct);
            if (correct) selectedWord = -1;
        }

        protected override void ApplyLanguage()
        {
            bool zh = language == "zh";
            SetText(targetWordText, mode == "audio-text" ? "wake up" : "Open");
            string instruction = mode switch
            {
                "text-pic" => zh ? "读单词，选图片" : "Read the word and choose the picture",
                "audio-text" => zh ? "听发音，选单词" : "Listen and choose the word",
                "match" => zh ? "把单词和图片连起来" : "Match the words and pictures",
                _ => zh ? "听发音，选图片" : "Listen and choose the picture"
            };
            SetText(instructionText, instruction);
            string[] labels = { "Audio→Pic", "Text→Pic", "Audio→Text", "Match" };
            for (int i = 0; i < modeButtonLabels.Length; i++) SetText(modeButtonLabels[i], labels[i]);
            if (mode == "audio-text")
            {
                SetChoiceText(0, "open");
                SetChoiceText(1, "close");
            }
            else
            {
                SetChoiceText(0, "");
                SetChoiceText(1, "");
            }
        }

        private void ResetRound()
        {
            selectedWord = -1;
            for (int i = 0; i < 2; i++)
            {
                matched[i] = false;
                if (choiceCardBgs[i] != null) choiceCardBgs[i].color = CardIdle;
                if (matchWordBgs[i] != null) matchWordBgs[i].color = CardIdle;
                if (matchPictureBgs[i] != null) matchPictureBgs[i].color = CardIdle;
                if (matchConnectors[i] != null) matchConnectors[i].SetActive(false);
            }
            SetFeedback(string.Empty, false);
        }

        private void SetChoiceText(int index, string text)
        {
            if (index >= 0 && index < choiceCardTexts.Length && choiceCardTexts[index] != null)
                choiceCardTexts[index].text = text;
        }

        private void SetFeedback(string text, bool retry)
        {
            SetText(feedbackText, text);
            if (feedbackText != null) feedbackText.color = retry ? new Color(0.72f, 0.28f, 0.18f, 1f) : new Color(0.28f, 0.48f, 0.25f, 1f);
        }
    }
}
