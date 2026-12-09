using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>1.4 `dialog#gloss`: word card with picture, meaning, example, listen/back/home.</summary>
    public class L0V14GlossPopup : L0V14PopupBase
    {
        public Button closeButton;
        public Image picture;
        public TMP_Text wordText;
        public TMP_Text meaningText;
        public TMP_Text copyText;
        public Button listenButton;
        public TMP_Text listenLabel;
        public Button backButton;
        public TMP_Text backLabel;
        public Button homeButton;
        public TMP_Text homeLabel;

        private Action _onListen;
        private Action _onBack;
        private Action _onHome;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (listenButton != null) listenButton.onClick.AddListener(() => _onListen?.Invoke());
            if (backButton != null) backButton.onClick.AddListener(() => _onBack?.Invoke());
            if (homeButton != null) homeButton.onClick.AddListener(() => _onHome?.Invoke());
        }

        public void Open(Sprite artSprite, string word, string meaning, string example, bool english,
                         Action onListen, Action onBack, Action onHome)
        {
            English = english;
            _onListen = onListen;
            _onBack = onBack;
            _onHome = onHome;
            if (picture != null)
            {
                picture.sprite = artSprite;
                picture.enabled = artSprite != null;
            }
            if (wordText != null) wordText.text = word;
            if (meaningText != null) meaningText.text = meaning;
            if (copyText != null) copyText.text = example;
            ApplyLanguage();
            ShowRoot();
        }

        protected override void ApplyLanguage()
        {
            if (listenLabel != null) listenLabel.text = L10n("Listen again", "再听一次");
            if (backLabel != null) backLabel.text = L10n("Back to Luna", "回到故事");
            if (homeLabel != null) homeLabel.text = "<u>" + L10n("Back to lessons", "返回书架") + "</u>";
        }
    }
}
