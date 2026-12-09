using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>看图说词：先根据图画主动说出词，再按需获得两级帮助。</summary>
    public class L0V14LookSpeakPopup : L0V14PopupBase
    {
        public enum VoiceOutcome { Acceptable, Unclear, Silent, ReasonableOther }
        public Image art;
        public Image focusFrame;
        public GameObject wordRevealRoot;
        public TMP_Text wordText;
        public TMP_Text promptText;
        public TMP_Text feedbackText;
        public Button helpButton;
        public Button micButton;
        public Button replayButton;
        public Button closeButton;
        public RectTransform waveRoot;
        public RectTransform[] waveBars = new RectTransform[3];

        public int AttemptCount { get; private set; }
        public int HelpLevel { get; private set; }
        public VoiceOutcome? FirstResponse { get; private set; }
        public string ResultSummary { get; private set; } = "";
        public bool ConvertedToRepeat { get; private set; }

        Action _playModel, _complete, _exit;
        bool _done;

        void Awake()
        {
            if (helpButton) helpButton.onClick.AddListener(Help);
            if (micButton) micButton.onClick.AddListener(() => StartCoroutine(FakeListen()));
            if (replayButton) replayButton.onClick.AddListener(() => _playModel?.Invoke());
            if (closeButton) closeButton.onClick.AddListener(Exit);
        }

        public void Open(Sprite artSprite, string targetWord, string prompt, string clueHint, bool english,
                         Action onPlayModelAudio, Action onComplete, Action onExit = null)
        {
            English = english; _playModel = onPlayModelAudio; _complete = onComplete; _exit = onExit;
            AttemptCount = 0; HelpLevel = 0; FirstResponse = null; ResultSummary = ""; ConvertedToRepeat = false; _done = false;
            if (art) { art.sprite = artSprite; art.preserveAspect = true; }
            if (wordText) wordText.text = targetWord;
            if (promptText) promptText.text = prompt;
            if (feedbackText) feedbackText.text = clueHint;
            if (focusFrame) focusFrame.gameObject.SetActive(false);
            if (wordRevealRoot) wordRevealRoot.SetActive(false);
            if (replayButton) replayButton.gameObject.SetActive(false);
            if (waveRoot) waveRoot.gameObject.SetActive(false);
            ShowRoot();
        }

        void Help()
        {
            HelpLevel = Mathf.Min(2, HelpLevel + 1);
            if (HelpLevel == 1)
            {
                if (focusFrame) focusFrame.gameObject.SetActive(true);
                if (feedbackText) feedbackText.gameObject.SetActive(true);
                return;
            }
            ConvertedToRepeat = true;
            Reveal();
            _playModel?.Invoke();
        }

        IEnumerator FakeListen()
        {
            if (_done) yield break;
            AttemptCount++;
            if (!FirstResponse.HasValue) FirstResponse = VoiceOutcome.Acceptable;
            if (waveRoot) waveRoot.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.1f);
            if (waveRoot) waveRoot.gameObject.SetActive(false);
            ReportVoiceOutcome(VoiceOutcome.Acceptable);
        }

        public void ReportVoiceOutcome(VoiceOutcome outcome, string spokenHint = null)
        {
            if (!FirstResponse.HasValue) FirstResponse = outcome;
            if (outcome == VoiceOutcome.Acceptable)
            {
                ResultSummary = "acceptable";
                Reveal();
                if (!_done) { _done = true; _complete?.Invoke(); }
                return;
            }
            if (outcome == VoiceOutcome.ReasonableOther)
            {
                ResultSummary = "reasonable-other:" + (spokenHint ?? "");
                if (feedbackText) feedbackText.text = English ? "That makes sense. What exactly is it?" : "说得通，再看看具体是什么？";
                return;
            }
            ResultSummary = outcome == VoiceOutcome.Silent ? "silent" : "unclear";
            if (feedbackText) feedbackText.text = outcome == VoiceOutcome.Silent ?
                (English ? "I did not hear you. Try again or ask for help." : "还没有听到声音，再试试或点帮助。") :
                (English ? "Try it once more, or ask for help." : "再试一次，或点帮助。");
        }

        void Reveal()
        {
            if (wordRevealRoot) wordRevealRoot.SetActive(true);
            if (replayButton) replayButton.gameObject.SetActive(true);
        }

        void Exit()
        {
            _exit?.Invoke();
            Close();
        }
    }
}
