using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0V14MwAlbumPopup : L0V14PopupBase
    {
        public TMP_Text titleText;
        public TMP_Text countText;
        public Button closeButton;
        public Button[] slotButtons = new Button[8];
        public Image[] slotArts = new Image[8];
        public TMP_Text[] slotLabels = new TMP_Text[8];
        public Image[] slotCollectedMarks = new Image[8];
        public Button prevPageButton;
        public Button nextPageButton;
        public TMP_Text pageText;
        private List<L0V14MwWordItem> _all;
        private HashSet<string> _collected;
        private Func<string, Sprite> _artResolver;
        private Action<L0V14MwWordItem> _onCollected;
        private Action<L0V14MwWordItem> _onUncollected;
        private Action _onClose;
        private int _page;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePopup);
            if (prevPageButton != null) prevPageButton.onClick.AddListener(() => SetPage(_page - 1));
            if (nextPageButton != null) nextPageButton.onClick.AddListener(() => SetPage(_page + 1));
        }

        public void Show(List<L0V14MwWordItem> allWords, HashSet<string> collected, bool isEnglish,
                         Func<string, Sprite> artResolver, Action<L0V14MwWordItem> onSelectCollected,
                         Action<L0V14MwWordItem> onSelectUncollected, Action onClose)
        {
            _all = allWords; _collected = collected; English = isEnglish; _artResolver = artResolver;
            _onCollected = onSelectCollected; _onUncollected = onSelectUncollected; _onClose = onClose; _page = 0;
            if (titleText != null) titleText.text = L10n("Room Cards", "迷你屋单词本");
            RefreshPage();
            ShowRoot();
        }

        private void SetPage(int page)
        {
            int max = Mathf.Max(0, (_all.Count - 1) / 8);
            _page = Mathf.Clamp(page, 0, max);
            RefreshPage();
        }

        private void RefreshPage()
        {
            if (countText != null)
            {
                int validCount = 0;
                foreach (var word in _all) if (word != null && _collected.Contains(word.word)) validCount++;
                countText.text = validCount + " / " + _all.Count;
            }
            if (pageText != null) pageText.text = (_page + 1) + " / " + Mathf.Max(1, Mathf.CeilToInt(_all.Count / 8f));
            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = _page * 8 + i;
                bool active = index < _all.Count;
                if (slotButtons[i] == null) continue;
                slotButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                var item = _all[index];
                bool owned = _collected.Contains(item.word);
                int captured = index;
                slotButtons[i].onClick.RemoveAllListeners();
                slotButtons[i].onClick.AddListener(() => Select(captured));
                if (slotLabels[i] != null) slotLabels[i].text = English ? item.titleEn : item.titleZh;
                if (slotArts[i] != null)
                {
                    slotArts[i].sprite = _artResolver?.Invoke(item.artKey);
                    slotArts[i].color = owned ? Color.white : new Color(0.18f, 0.24f, 0.19f, 0.72f);
                }
                if (slotCollectedMarks[i] != null) slotCollectedMarks[i].gameObject.SetActive(owned);
            }
        }

        private void Select(int index)
        {
            var item = _all[index];
            if (_collected.Contains(item.word)) _onCollected?.Invoke(item);
            else _onUncollected?.Invoke(item);
        }

        private void ClosePopup()
        {
            _onClose?.Invoke();
            Close();
        }
    }
}
