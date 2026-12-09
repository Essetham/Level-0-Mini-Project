using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace L0Demo.V14
{
    public class L0V14WordPairPopup : L0V14PopupBase
    {
        public sealed class PairItem { public string id; public string word; public Sprite art; }
        public TMP_Text promptText, feedbackText;
        public Button closeButton, helpButton, continueButton;
        public Button[] pictureButtons = new Button[2];
        public Image[] pictureBackgrounds = new Image[2];
        public Image[] pictureArts = new Image[2];
        public Button[] wordButtons = new Button[2];
        public Image[] wordBackgrounds = new Image[2];
        public TMP_Text[] wordLabels = new TMP_Text[2];
        public Button[] reviewButtons = new Button[2];
        public TMP_Text[] reviewLabels = new TMP_Text[2];
        public int AttemptCount { get; private set; }
        public int HelpLevel { get; private set; }
        public int PairedCount { get; private set; }
        public bool AllPaired => PairedCount >= 2;
        PairItem[] _pairs = new PairItem[2];
        int[] _order = new int[2];
        bool[] _done = new bool[2];
        int _pic = -1, _word = -1;
        Action<string> _audio; Action _complete, _exit;
        void Awake()
        {
            if (closeButton) closeButton.onClick.AddListener(Exit);
            if (helpButton) helpButton.onClick.AddListener(Help);
            if (continueButton) continueButton.onClick.AddListener(() => _complete?.Invoke());
            for (int i = 0; i < 2; i++) { int n = i; if (pictureButtons[i]) pictureButtons[i].onClick.AddListener(() => TapPic(n)); if (wordButtons[i]) wordButtons[i].onClick.AddListener(() => TapWord(n)); if (reviewButtons[i]) reviewButtons[i].onClick.AddListener(() => _audio?.Invoke(_pairs[n].id)); }
        }
        public void Open(PairItem[] pairs, bool swapWordOrder, string prompt, bool english, Action<string> onPlayWordAudio, Action onComplete, Action onExit = null)
        {
            English = english; _audio = onPlayWordAudio; _complete = onComplete; _exit = onExit;
            AttemptCount = HelpLevel = PairedCount = 0; _pic = _word = -1;
            for (int i = 0; i < 2; i++) { _pairs[i] = pairs != null && i < pairs.Length ? pairs[i] : new PairItem { id = i.ToString(), word = "" }; _done[i] = false; _order[i] = swapWordOrder ? 1 - i : i; }
            if (promptText) promptText.text = prompt;
            for (int i = 0; i < 2; i++)
            {
                if (pictureArts[i]) { pictureArts[i].sprite = _pairs[i].art; pictureArts[i].preserveAspect = true; }
                if (wordLabels[i]) wordLabels[i].text = _pairs[_order[i]].word;
                if (pictureBackgrounds[i]) pictureBackgrounds[i].color = Color.white;
                if (wordBackgrounds[i]) wordBackgrounds[i].color = Color.white;
                if (reviewButtons[i]) reviewButtons[i].gameObject.SetActive(false);
                if (reviewLabels[i]) reviewLabels[i].text = _pairs[i].word;
            }
            if (continueButton) continueButton.gameObject.SetActive(false);
            ShowRoot();
        }
        void TapPic(int i) { if (_done[i]) return; _pic = _pic == i ? -1 : i; Paint(); if (_pic >= 0 && _word >= 0) Check(); }
        void TapWord(int i) { if (_done[_order[i]]) return; _word = _word == i ? -1 : i; Paint(); if (_pic >= 0 && _word >= 0) Check(); }
        void Check()
        {
            AttemptCount++; int p = _pic, w = _word, pi = _order[w];
            if (p == pi)
            {
                _done[p] = true; PairedCount++;
                Color c = PairedCount == 1 ? L0V14Spec.ValaCorrectBg : L0V14Spec.ValaPairDoneB;
                if (pictureBackgrounds[p]) pictureBackgrounds[p].color = c;
                if (wordBackgrounds[w]) wordBackgrounds[w].color = c;
                _pic = _word = -1; if (AllPaired) CompleteAll();
            }
            else StartCoroutine(Wrong(p, w));
        }
        IEnumerator Wrong(int p, int w)
        {
            if (pictureBackgrounds[p]) pictureBackgrounds[p].color = L0V14Spec.ValaWrongBg;
            if (wordBackgrounds[w]) wordBackgrounds[w].color = L0V14Spec.ValaWrongBg;
            yield return new WaitForSecondsRealtime(.45f);
            _pic = _word = -1; Paint();
        }
        void Paint()
        {
            for (int i = 0; i < 2; i++)
            {
                if (!_done[i] && pictureBackgrounds[i]) pictureBackgrounds[i].color = _pic == i ? L0V14Spec.ValaSelectedBg : Color.white;
                if (!_done[_order[i]] && wordBackgrounds[i]) wordBackgrounds[i].color = _word == i ? L0V14Spec.ValaSelectedBg : Color.white;
            }
        }
        void Help()
        {
            HelpLevel++;
            for (int i = 0; i < 2; i++) if (!_done[i])
                {
                    if (pictureBackgrounds[i]) pictureBackgrounds[i].color = L0V14Spec.ValaHintBg;
                    for (int w = 0; w < 2; w++) if (_order[w] == i && wordBackgrounds[w]) wordBackgrounds[w].color = L0V14Spec.ValaHintBg;
                    if (HelpLevel >= 2) _audio?.Invoke(_pairs[i].id);
                    return;
                }
        }
        void CompleteAll() { for (int i = 0; i < 2; i++) if (reviewButtons[i]) reviewButtons[i].gameObject.SetActive(true); if (continueButton) continueButton.gameObject.SetActive(true); }
        void Exit() { _exit?.Invoke(); Close(); }
    }
}
