using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryOpeningCeremonyView : L0StoryPopupViewBase
    {
        [SerializeField] private TMP_Text eyebrowLabel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private TMP_Text startLabel;
        [SerializeField] private Button btnStart;

        private void Awake()
        {
            Wire(btnStart, Close);
            ApplyLanguage();
        }

        protected override void ApplyLanguage()
        {
            SetText(eyebrowLabel, L10n("走进绘本", "READ THE STORY"));
            SetText(titleLabel, L10n("睡不醒的 Luna", "A Very Sleepy Luna"));
            SetText(subtitleLabel, "STORY 01");
            SetText(startLabel, L10n("开始", "Start"));
        }
    }
}
