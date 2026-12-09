using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>1.4 `dialog#ending`: cream card, art, +1 star, two actions.</summary>
    public class L0V14EndingPopup : L0V14PopupBase
    {
        public Image art;
        public TMP_Text titleText;
        public TMP_Text rewardText;
        public Button homeButton;
        public Button replayButton;
        public TMP_Text homeLabel;
        public TMP_Text replayLabel;

        private Action _onHome;
        private Action _onReplay;
        private string _homeEn;
        private string _homeZh;
        private string _replayEn;
        private string _replayZh;

        private void Awake()
        {
            if (homeButton != null) homeButton.onClick.AddListener(() => _onHome?.Invoke());
            if (replayButton != null) replayButton.onClick.AddListener(() => _onReplay?.Invoke());
        }

        public void Open(Sprite artSprite, string title, int stars, bool english, Action onHome, Action onReplay,
                         string homeEn = null, string homeZh = null, string replayEn = null, string replayZh = null)
        {
            English = english;
            _onHome = onHome;
            _onReplay = onReplay;
            _homeEn = homeEn;
            _homeZh = homeZh;
            _replayEn = replayEn;
            _replayZh = replayZh;
            if (art != null)
            {
                art.sprite = artSprite;
                art.enabled = artSprite != null;
            }
            if (titleText != null) titleText.text = title;
            if (rewardText != null) rewardText.text = "+" + Mathf.Max(0, stars);
            ApplyLanguage();
            ShowRoot();
        }

        protected override void ApplyLanguage()
        {
            if (homeLabel != null)
                homeLabel.text = L10n(string.IsNullOrEmpty(_homeEn) ? "Back to lessons" : _homeEn,
                                      string.IsNullOrEmpty(_homeZh) ? "返回书架" : _homeZh);
            if (replayLabel != null)
                replayLabel.text = L10n(string.IsNullOrEmpty(_replayEn) ? "Play again" : _replayEn,
                                         string.IsNullOrEmpty(_replayZh) ? "再玩一次" : _replayZh);
        }
    }
}
