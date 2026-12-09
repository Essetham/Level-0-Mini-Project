using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>1.4 `#wake-choices`: picture, text, audio-to-text and pair-match cards.</summary>
    public class L0V14ChoicePopup : L0V14PopupBase
    {
        public TMP_Text targetText;
        public TMP_Text instructionText;
        public Button replayButton;
        public Button[] cardButtons = new Button[2];
        public Image[] cardBackgrounds = new Image[2];
        public TMP_Text[] cardLabels = new TMP_Text[2];
        public Image[] cardArt = new Image[2];

        private static readonly Color Chosen = L0V14Spec.Hex("#E1F9EB");
        private static readonly Color Retry = L0V14Spec.Hex("#FFE5E0");

        private Action _onReplay;
        private Action<int> _onPick;
        private Action<string, string> _onPlayAudio;
        private Action<bool> _onFeedback;
        private Action _onComplete;
        private L0V14ChoiceOption[] _options;
        private string _mode = "";
        private string _matchInstruction = "";
        private string _answerId = "";
        private int _matchIndex;
        private bool _completed;
        private Vector2[] _labelHomePos;
        private float[] _labelHomeSize;

        private void Awake()
        {
            _labelHomePos = new Vector2[cardLabels.Length];
            _labelHomeSize = new float[cardLabels.Length];
            for (int i = 0; i < cardLabels.Length; i++)
                if (cardLabels[i] != null)
                {
                    _labelHomePos[i] = cardLabels[i].rectTransform.anchoredPosition;
                    _labelHomeSize[i] = cardLabels[i].fontSize;
                }
            if (replayButton != null) replayButton.onClick.AddListener(ReplayCurrent);
            for (int i = 0; i < cardButtons.Length; i++)
            {
                int index = i;
                if (cardButtons[i] != null) cardButtons[i].onClick.AddListener(() => Pick(index));
            }
        }

        public void Open(string target, string instruction, string[] labels, Sprite[] art,
                         int correct, bool english, Action onReplay, Action<int> onPick)
        {
            ResetState();
            _onReplay = onReplay;
            _onPick = onPick;
            English = english;
            if (targetText != null) targetText.text = target;
            if (instructionText != null) instructionText.text = instruction;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                Sprite sprite = art != null && i < art.Length ? art[i] : null;
                string label = labels != null && i < labels.Length ? labels[i] : "";
                ConfigureCard(i, sprite, label, false, false);
            }
            ShowRoot();
        }

        public void OpenMode(
            string mode,
            string target,
            string instruction,
            string matchInstruction,
            L0V14ChoiceOption[] options,
            Sprite[] art,
            string answerId,
            bool english,
            Action onReplay,
            Action<string, string> onPlayAudio,
            Action<bool> onFeedback,
            Action onComplete)
        {
            ResetState();
            _mode = mode ?? "";
            _matchInstruction = matchInstruction ?? "";
            _options = options ?? Array.Empty<L0V14ChoiceOption>();
            _answerId = answerId ?? "";
            _onReplay = onReplay;
            _onPlayAudio = onPlayAudio;
            _onFeedback = onFeedback;
            _onComplete = onComplete;
            English = english;
            bool audioText = _mode == "audio-to-text";
            bool match = _mode == "match";
            if (targetText != null) targetText.text = target;
            if (instructionText != null) instructionText.text = instruction;

            for (int i = 0; i < cardButtons.Length; i++)
            {
                var option = i < _options.Length ? _options[i] : null;
                Sprite sprite = art != null && i < art.Length ? art[i] : null;
                string label = LabelFor(option);
                if (audioText) ConfigureTextOnlyCard(i, label, 44f);
                else ConfigureCard(i, sprite, label, false, true);
            }

            ShowRoot();
            if (match) PresentMatchPair();
        }

        private void ResetState()
        {
            _options = null;
            _mode = "";
            _matchInstruction = "";
            _answerId = "";
            _matchIndex = 0;
            _completed = false;
            _onPick = null;
            _onPlayAudio = null;
            _onFeedback = null;
            _onComplete = null;
            for (int i = 0; i < cardButtons.Length; i++)
            {
                if (cardButtons[i] != null) cardButtons[i].interactable = true;
                if (cardBackgrounds[i] != null) cardBackgrounds[i].color = Color.white;
                if (cardLabels[i] != null)
                {
                    cardLabels[i].rectTransform.anchoredPosition = _labelHomePos[i];
                    cardLabels[i].fontSize = _labelHomeSize[i] > 0f ? _labelHomeSize[i] : 24f;
                    cardLabels[i].alignment = TextAlignmentOptions.Center;
                    cardLabels[i].color = L0V14Spec.WarmInk;
                }
            }
        }

        private static string LabelFor(L0V14ChoiceOption option)
        {
            if (option == null) return "";
            return !string.IsNullOrEmpty(option.labelEn) ? option.labelEn :
                   !string.IsNullOrEmpty(option.label) ? option.label :
                   !string.IsNullOrEmpty(option.labelZh) ? option.labelZh : option.id;
        }

        private void ConfigureTextOnlyCard(int index, string label, float fontSize)
        {
            if (cardArt[index] != null)
            {
                cardArt[index].sprite = null;
                cardArt[index].enabled = false;
            }
            if (cardLabels[index] != null)
            {
                cardLabels[index].text = label;
                cardLabels[index].gameObject.SetActive(true);
                cardLabels[index].rectTransform.anchoredPosition = Vector2.zero;
                cardLabels[index].fontSize = fontSize;
                cardLabels[index].alignment = TextAlignmentOptions.Center;
                cardLabels[index].color = L0V14Spec.WarmInk;
            }
        }

        private void ConfigureCard(int index, Sprite sprite, string label, bool showLabelWithArt, bool centeredFallback)
        {
            bool hasArt = sprite != null;
            if (cardArt[index] != null)
            {
                cardArt[index].sprite = sprite;
                cardArt[index].enabled = hasArt;
                cardArt[index].rectTransform.anchoredPosition = Vector2.zero;
                cardArt[index].preserveAspect = true;
            }
            if (cardLabels[index] != null)
            {
                bool show = !hasArt || showLabelWithArt;
                cardLabels[index].text = label;
                cardLabels[index].gameObject.SetActive(show);
                if (!hasArt && centeredFallback)
                {
                    cardLabels[index].rectTransform.anchoredPosition = Vector2.zero;
                    cardLabels[index].fontSize = 30f;
                }
                else if (showLabelWithArt && hasArt)
                {
                    cardLabels[index].rectTransform.anchoredPosition = new Vector2(0f, -48f);
                    cardLabels[index].fontSize = 20f;
                }
                cardLabels[index].alignment = TextAlignmentOptions.Center;
                cardLabels[index].color = L0V14Spec.WarmInk;
            }
        }

        private void PresentMatchPair()
        {
            if (_matchIndex < 0 || _matchIndex >= _options.Length) return;
            var pair = _options[_matchIndex];
            if (targetText != null) targetText.text = LabelFor(pair);
            if (instructionText != null)
                instructionText.text = string.IsNullOrEmpty(_matchInstruction)
                    ? L10n("Tap the matching picture", "点出对应的图")
                    : _matchInstruction;
            _onPlayAudio?.Invoke(pair.audioEn, pair.audioZh);
        }

        private void ReplayCurrent()
        {
            if (_mode == "match" && _options != null && _matchIndex >= 0 && _matchIndex < _options.Length)
            {
                var pair = _options[_matchIndex];
                _onPlayAudio?.Invoke(pair.audioEn, pair.audioZh);
            }
            else _onReplay?.Invoke();
        }

        private void Pick(int index)
        {
            if (_completed || index < 0 || index >= cardButtons.Length) return;
            if (_onPick != null)
            {
                if (cardBackgrounds[index] != null) cardBackgrounds[index].color = Chosen;
                _onPick.Invoke(index);
                return;
            }

            bool correct;
            if (_mode == "match") correct = index == _matchIndex;
            else correct = _options != null && index < _options.Length && _options[index] != null && _options[index].id == _answerId;

            if (!correct)
            {
                MarkRetry(index);
                _onFeedback?.Invoke(false);
                return;
            }

            if (cardBackgrounds[index] != null) cardBackgrounds[index].color = Chosen;
            _onFeedback?.Invoke(true);

            if (_mode == "match")
            {
                if (cardButtons[index] != null) cardButtons[index].interactable = false;
                _matchIndex++;
                if (_matchIndex < (_options != null ? _options.Length : 0))
                {
                    PresentMatchPair();
                    return;
                }
            }
            else if (cardButtons[index] != null) cardButtons[index].interactable = false;

            CompleteSoon();
        }

        private void CompleteSoon()
        {
            if (_completed) return;
            _completed = true;
            StartCoroutine(CompleteRoutine());
        }

        private IEnumerator CompleteRoutine()
        {
            yield return new WaitForSecondsRealtime(0.45f);
            _onComplete?.Invoke();
        }

        public void MarkRetry(int index)
        {
            if (index >= 0 && index < cardBackgrounds.Length && cardBackgrounds[index] != null)
                cardBackgrounds[index].color = Retry;
        }
    }
}
