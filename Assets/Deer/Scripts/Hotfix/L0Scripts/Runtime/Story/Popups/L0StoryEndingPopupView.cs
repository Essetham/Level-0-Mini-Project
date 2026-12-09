using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryEndingPopupView : L0StoryPopupViewBase
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text homeLabel;
        [SerializeField] private TMP_Text replayLabel;
        [SerializeField] private Button btnHome;
        [SerializeField] private Button btnReplay;

        private void Awake()
        {
            Wire(btnHome, Close);
            Wire(btnReplay, Close);
            ApplyLanguage();
        }

        protected override void ApplyLanguage()
        {
            SetText(titleLabel, L10n("睡不醒的 Luna", "A Very Sleepy Luna"));
            SetText(homeLabel, L10n("返回书架", "Back to lessons"));
            SetText(replayLabel, L10n("再玩一次", "Play again"));
        }
    }
}
