using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0V14MwChallengePopup : L0V14PopupBase
    {
        public Button replayButton;
        public TMP_Text instructionText;
        public TMP_Text statusText;
        public Button closeButton;
        public Image wordArt;
        public TMP_Text wordLabel;
        public Button[] choiceButtons = new Button[3];
        public Image[] choiceBackgrounds = new Image[3];
        public Image[] choiceArts = new Image[3];
        public TMP_Text[] choiceLabels = new TMP_Text[3];
        public Button actionButton;
        public TMP_Text actionLabel;

        private L0V14MwWordItem _item;
        private Action _onSolved;
        private Action _onClose;
        private bool _solved;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);
            if (actionButton != null) actionButton.onClick.AddListener(() => StartCoroutine(ActionSuccess()));
        }

        public void Show(L0V14MwWordItem item, bool isEnglish, Func<string, Sprite> artResolver,
                         Action onReplay, Action onSolved, Action onClose)
        {
            _item = item; English = isEnglish; _onSolved = onSolved; _onClose = onClose; _solved = false;
            if (replayButton != null)
            {
                replayButton.onClick.RemoveAllListeners();
                replayButton.onClick.AddListener(() => onReplay?.Invoke());
            }
            if (instructionText != null) instructionText.text = L10n(item.promptEn, item.promptZh);
            if (statusText != null) statusText.text = L10n("Tap the matching card", "点一点匹配的卡片");
            if (wordLabel != null) wordLabel.text = item.titleEn;
            if (wordArt != null) wordArt.sprite = artResolver?.Invoke(item.artKey);
            bool action = item.challengeKind == "action";
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(action);
                if (actionLabel != null) actionLabel.text = L10n("Do it!", "做一做！");
            }
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool active = !action && item.options != null && i < item.options.Length;
                if (choiceButtons[i] == null) continue;
                choiceButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                int index = i;
                var opt = item.options[i];
                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => Choose(index));
                if (choiceLabels[i] != null) choiceLabels[i].text = isEnglish ? opt.labelEn : opt.labelZh;
                if (choiceArts[i] != null) choiceArts[i].sprite = artResolver?.Invoke(opt.artKey);
                if (choiceBackgrounds[i] != null) choiceBackgrounds[i].color = Color.white;
            }
            ShowRoot();
        }

        private void Choose(int index)
        {
            if (_solved || _item == null) return;
            if (index == _item.correctIndex)
            {
                _solved = true;
                if (choiceBackgrounds[index] != null) choiceBackgrounds[index].color = new Color(0.55f, 0.78f, 0.42f);
                if (statusText != null) statusText.text = L10n("Great job!", "太棒了！");
                StartCoroutine(SolveSoon());
            }
            else
            {
                if (statusText != null) statusText.text = L10n("Try again", "再试一次");
                if (choiceButtons[index] != null) StartCoroutine(Shake(choiceButtons[index].transform as RectTransform));
            }
        }

        private IEnumerator ActionSuccess()
        {
            if (_solved) yield break;
            _solved = true;
            if (statusText != null) statusText.text = L10n("Wonderful!", "做得真好！");
            yield return SolveSoon();
        }

        private IEnumerator SolveSoon()
        {
            yield return new WaitForSecondsRealtime(0.55f);
            _onSolved?.Invoke();
        }

        private IEnumerator Shake(RectTransform rt)
        {
            if (rt == null) yield break;
            Vector2 origin = rt.anchoredPosition;
            for (int i = 0; i < 5; i++)
            {
                rt.anchoredPosition = origin + new Vector2((i % 2 == 0 ? 8f : -8f) * (5 - i) / 5f, 0f);
                yield return new WaitForSecondsRealtime(0.035f);
            }
            rt.anchoredPosition = origin;
        }

        private void ClosePopup()
        {
            _onClose?.Invoke();
            Close();
        }
    }
}
