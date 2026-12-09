using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryGlossPopupView : L0StoryPopupViewBase
    {
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnListenAgain;
        [SerializeField] private Button btnBackToStory;
        [SerializeField] private Button btnBackToLessons;
        [SerializeField] private TMP_Text eyebrowLabel;
        [SerializeField] private TMP_Text wordTitle;
        [SerializeField] private TMP_Text wordMeaning;
        [SerializeField] private TMP_Text exampleCopy;
        [SerializeField] private TMP_Text listenAgainLabel;
        [SerializeField] private TMP_Text backToStoryLabel;
        [SerializeField] private TMP_Text backToLessonsLabel;

        private void Awake()
        {
            Wire(btnClose, Close);
            Wire(btnBackToStory, Close);
            Wire(btnBackToLessons, Close);
            Wire(btnListenAgain, () => SetText(exampleCopy, L10n("Luna is sleeping. · 再听一次", "Luna is sleeping. · Listen again")));
            ApplyLanguage();
        }

        protected override void ApplyLanguage()
        {
            SetText(eyebrowLabel, L10n("看看这个单词", "Look and listen"));
            SetText(wordTitle, "sleep");
            SetText(wordMeaning, "睡觉");
            if (wordMeaning != null) wordMeaning.gameObject.SetActive(language == "zh");
            SetText(exampleCopy, "Luna is sleeping.");
            SetText(listenAgainLabel, L10n("再听一次", "Listen again"));
            SetText(backToStoryLabel, L10n("回到故事", "Back to the story"));
            SetText(backToLessonsLabel, L10n("返回书架", "Back to lessons"));
        }
    }
}
