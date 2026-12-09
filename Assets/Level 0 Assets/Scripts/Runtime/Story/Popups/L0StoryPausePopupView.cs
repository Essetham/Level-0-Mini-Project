using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryPausePopupView : L0StoryPopupViewBase
    {
        [SerializeField] private TMP_Text headingLabel;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private TMP_Text musicLabel;
        [SerializeField] private TMP_Text zoomLabel;
        [SerializeField] private Button btnContinue;
        [SerializeField] private Button btnMusic;
        [SerializeField] private Button btnZoomOut;
        [SerializeField] private Button btnZoomReset;
        [SerializeField] private Button btnZoomIn;
        [SerializeField] private Image musicIcon;
        [SerializeField] private Sprite musicOnSprite;
        [SerializeField] private Sprite musicMutedSprite;

        private bool musicOn = true;
        private int zoomPercent = 100;

        private void Awake()
        {
            Wire(btnContinue, Close);
            Wire(btnMusic, ToggleMusic);
            Wire(btnZoomOut, () => SetZoom(zoomPercent - 10));
            Wire(btnZoomReset, () => SetZoom(100));
            Wire(btnZoomIn, () => SetZoom(zoomPercent + 10));
            ApplyLanguage();
            ApplyMusic();
            ApplyZoom();
        }

        public void ToggleMusic()
        {
            musicOn = !musicOn;
            ApplyMusic();
        }

        public void SetZoom(int percent)
        {
            zoomPercent = Mathf.Clamp(percent, 50, 160);
            ApplyZoom();
        }

        protected override void ApplyLanguage()
        {
            SetText(headingLabel, L10n("先休息一下", "Taking a little pause"));
            SetText(continueLabel, L10n("继续", "Continue"));
            ApplyMusic();
        }

        private void ApplyMusic()
        {
            SetText(musicLabel, musicOn ? L10n("音乐 开", "MUSIC ON") : L10n("音乐 关", "MUSIC OFF"));
            if (musicIcon != null) musicIcon.sprite = musicOn ? musicOnSprite : musicMutedSprite;
        }

        private void ApplyZoom()
        {
            SetText(zoomLabel, zoomPercent + "%");
        }
    }
}
