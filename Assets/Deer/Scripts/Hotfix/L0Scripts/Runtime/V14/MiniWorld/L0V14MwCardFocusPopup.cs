using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0V14MwCardFocusPopup : L0V14PopupBase
    {
        public RectTransform card;
        public RectTransform frontRoot;
        public RectTransform backRoot;
        public Image frontArt;
        public TMP_Text frontWord;
        public TMP_Text backWord;
        public TMP_Text ipaText;
        public TMP_Text meaningText;
        public TMP_Text exampleText;
        public Button flipButton;
        public Button listenButton;
        public Button speakButton;
        public Button closeButton;
        public RectTransform waveRoot;
        public TMP_Text flipLabel;

        private Action _onClose;
        private bool _front = true;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);
            if (flipButton != null) flipButton.onClick.AddListener(Flip);
            if (speakButton != null) speakButton.onClick.AddListener(() => StartCoroutine(Wave()));
        }

        public void Show(L0V14MwWordItem item, bool isEnglish, Sprite art, Action onListen, Action onClose)
        {
            English = isEnglish; _onClose = onClose; _front = true;
            if (frontArt != null) frontArt.sprite = art;
            if (frontWord != null) frontWord.text = item.titleEn;
            if (backWord != null) backWord.text = item.titleEn;
            if (ipaText != null) ipaText.text = item.ipa;
            if (meaningText != null) meaningText.text = item.titleZh;
            if (exampleText != null) exampleText.text = L10n("Can you say \"" + item.titleEn + "\"?", "你会说“" + item.titleZh + "”吗？");
            if (listenButton != null)
            {
                listenButton.onClick.RemoveAllListeners();
                listenButton.onClick.AddListener(() => onListen?.Invoke());
            }
            ApplySide();
            ShowRoot();
        }

        private void Flip()
        {
            _front = !_front;
            ApplySide();
        }

        private void ApplySide()
        {
            if (frontRoot != null) frontRoot.gameObject.SetActive(_front);
            if (backRoot != null) backRoot.gameObject.SetActive(!_front);
            if (flipLabel != null) flipLabel.text = L10n(_front ? "Flip" : "Front", _front ? "翻面" : "正面");
        }

        private IEnumerator Wave()
        {
            if (waveRoot == null) yield break;
            waveRoot.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.2f);
            waveRoot.gameObject.SetActive(false);
        }

        private void ClosePopup()
        {
            _onClose?.Invoke();
            Close();
        }
    }
}
