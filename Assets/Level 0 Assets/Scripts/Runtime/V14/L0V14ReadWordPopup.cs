using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>看词认读：先读词形，再选择对应图义。</summary>
    public class L0V14ReadWordPopup : L0V14PopupBase
    {
        public TMP_Text wordText;
        public TMP_Text promptText;
        public TMP_Text feedbackText;
        public Button closeButton;
        public Button helpButton;
        public GameObject readPhaseRoot;
        public Button micButton;
        public Button replayButton;
        public RectTransform waveRoot;
        public RectTransform[] waveBars = new RectTransform[3];
        public GameObject meaningPhaseRoot;
        public Button[] choiceButtons = new Button[2];
        public Image[] choiceBackgrounds = new Image[2];
        public Image[] choiceArts = new Image[2];
        public TMP_Text[] choiceLabels = new TMP_Text[2];

        public int AttemptCount { get; private set; }
        public int HelpLevel { get; private set; }
        public bool ConvertedToRepeat { get; private set; }
        public bool? ReadOutcome { get; private set; }
        public bool? MeaningCorrectFirstTry { get; private set; }
        public bool InMeaningPhase { get; private set; }

        Action _playModel, _complete, _exit;
        int _correct, _wrong;
        bool _done;

        void Awake()
        {
            if (closeButton) closeButton.onClick.AddListener(Exit);
            if (helpButton) helpButton.onClick.AddListener(Help);
            if (micButton) micButton.onClick.AddListener(() => StartCoroutine(FakeRead()));
            if (replayButton) replayButton.onClick.AddListener(() => _playModel?.Invoke());
            for (int i = 0; i < choiceButtons.Length; i++) if (choiceButtons[i]) { int n=i; choiceButtons[i].onClick.AddListener(()=>Choose(n)); }
        }

        public void Open(string targetWord, Sprite[] optionSprites, string[] optionLabels, int correctIndex,
                         string readPrompt, string meaningPrompt, bool english,
                         Action onPlayModelAudio, Action onComplete, Action onExit = null)
        {
            English = english; _playModel = onPlayModelAudio; _complete = onComplete; _exit = onExit; _correct = correctIndex;
            AttemptCount=0; HelpLevel=0; ConvertedToRepeat=false; ReadOutcome=null; MeaningCorrectFirstTry=null; InMeaningPhase=false; _wrong=0; _done=false;
            if (wordText) wordText.text = targetWord;
            if (promptText) promptText.text = readPrompt;
            if (feedbackText) feedbackText.text = meaningPrompt;
            if (readPhaseRoot) readPhaseRoot.SetActive(true);
            if (meaningPhaseRoot) meaningPhaseRoot.SetActive(false);
            if (replayButton) replayButton.gameObject.SetActive(false);
            for (int i=0;i<choiceButtons.Length;i++)
            {
                if (choiceArts[i]) { choiceArts[i].sprite = optionSprites!=null && i<optionSprites.Length ? optionSprites[i] : null; choiceArts[i].preserveAspect=true; }
                if (choiceLabels[i]) choiceLabels[i].text = optionLabels!=null && i<optionLabels.Length ? optionLabels[i] : "";
                if (choiceBackgrounds[i]) choiceBackgrounds[i].color = Color.white;
            }
            ShowRoot();
        }

        void Help()
        {
            HelpLevel++; ConvertedToRepeat = true;
            if (replayButton) replayButton.gameObject.SetActive(true);
            _playModel?.Invoke();
        }

        IEnumerator FakeRead()
        {
            AttemptCount++;
            if (waveRoot) waveRoot.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.1f);
            if (waveRoot) waveRoot.gameObject.SetActive(false);
            CompleteReadPhase(true);
        }

        public void CompleteReadPhase(bool acceptable)
        {
            if (InMeaningPhase) return;
            ReadOutcome = acceptable; InMeaningPhase = true;
            if (readPhaseRoot) readPhaseRoot.SetActive(false);
            if (meaningPhaseRoot) meaningPhaseRoot.SetActive(true);
        }

        void Choose(int index)
        {
            if (!InMeaningPhase || _done) return;
            AttemptCount++;
            if (index == _correct)
            {
                if (!MeaningCorrectFirstTry.HasValue) MeaningCorrectFirstTry = _wrong == 0;
                if (choiceBackgrounds[index]) choiceBackgrounds[index].color = L0V14Spec.ValaCorrectBg;
                _playModel?.Invoke(); _done = true; StartCoroutine(FinishSoon());
            }
            else
            {
                _wrong++; if (!MeaningCorrectFirstTry.HasValue) MeaningCorrectFirstTry = false;
                StartCoroutine(WrongFlash(index));
                if (_wrong >= 2 && choiceBackgrounds[_correct]) choiceBackgrounds[_correct].color = L0V14Spec.ValaHintBg;
            }
        }
        IEnumerator WrongFlash(int index)
        {
            if (choiceBackgrounds[index]) choiceBackgrounds[index].color = L0V14Spec.ValaWrongBg;
            yield return new WaitForSecondsRealtime(.45f);
            if (!_done && choiceBackgrounds[index]) choiceBackgrounds[index].color = Color.white;
        }
        IEnumerator FinishSoon() { yield return new WaitForSecondsRealtime(.7f); _complete?.Invoke(); }
        void Exit() { _exit?.Invoke(); Close(); }
    }
}
