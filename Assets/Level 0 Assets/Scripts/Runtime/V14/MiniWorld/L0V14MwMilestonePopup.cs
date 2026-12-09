using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0V14MwMilestonePopup : L0V14PopupBase
    {
        public Image[] starIcons = new Image[3];
        public Sprite filledStar;
        public Sprite emptyStar;
        public TMP_Text titleText;
        public TMP_Text countText;
        public Button finishButton;
        public Button continueButton;
        public TMP_Text finishLabel;
        public TMP_Text continueLabel;
        private Action _onFinish;
        private Action _onContinue;

        private void Awake()
        {
            if (finishButton != null) finishButton.onClick.AddListener(() => { _onFinish?.Invoke(); Close(); });
            if (continueButton != null) continueButton.onClick.AddListener(() => { _onContinue?.Invoke(); Close(); });
        }

        public void Show(int collectedCount, int totalCount, int starsEarned, bool isEnglish,
                         Action onFinish, Action onContinue)
        {
            English = isEnglish; _onFinish = onFinish; _onContinue = onContinue;
            if (titleText != null) titleText.text = L10n("Room card milestone!", "迷你屋收集里程碑！");
            if (countText != null) countText.text = collectedCount + " / " + totalCount;
            if (finishLabel != null) finishLabel.text = L10n("Back to books", "返回选课");
            if (continueLabel != null) continueLabel.text = L10n("Keep exploring", "继续探索");
            for (int i = 0; i < starIcons.Length; i++)
                if (starIcons[i] != null)
                {
                    bool earned = i < starsEarned;
                    starIcons[i].sprite = earned ? filledStar : emptyStar;
                    starIcons[i].color = earned ? Color.white : new Color(0.75f, 0.78f, 0.72f, 0.5f);
                }
            ShowRoot();
        }
    }
}
