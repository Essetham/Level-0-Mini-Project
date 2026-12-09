using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StorySpeechPopupView : L0StoryPopupViewBase
    {
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnReplay;
        [SerializeField] private Button btnMic;
        [SerializeField] private Button btnModeToggle;
        [SerializeField] private TMP_Text modeToggleLabel;
        [SerializeField] private TMP_Text modelText;
        [SerializeField] private TMP_Text goalText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private RectTransform[] waveBars = new RectTransform[3];

        private bool pictureMode;
        private bool recording;
        private bool modelVisible = true;

        private void Awake()
        {
            Wire(btnClose, Close);
            Wire(btnModeToggle, ToggleMode);
            Wire(btnReplay, ReplayHint);
            Wire(btnMic, ToggleRecording);
            ApplyLanguage();
            ApplyModelVisibility();
            UpdateWave(0f);
        }

        private void Update()
        {
            UpdateWave(Time.unscaledTime);
        }

        public void ToggleMode()
        {
            pictureMode = !pictureMode;
            recording = false;
            modelVisible = !pictureMode;
            ApplyLanguage();
            ApplyModelVisibility();
        }

        public void ReplayHint()
        {
            modelVisible = true;
            recording = false;
            ApplyModelVisibility();
            SetText(statusText, L10n("示范音频播放中……", "Playing the model audio…"));
        }

        public void ToggleRecording()
        {
            recording = !recording;
            SetText(statusText, recording
                ? L10n("正在听你说……", "Listening to you…")
                : L10n("录音已停止（占位评分：Great!）", "Recording stopped (placeholder score: Great!)"));
        }

        protected override void ApplyLanguage()
        {
            SetText(modeToggleLabel, pictureMode ? "Picture→Speech" : "Audio→Speech");
            SetText(modelText, "Wake up!");
            SetText(goalText, L10n("轮到你啦", "Your turn"));
            if (!recording) SetText(statusText, pictureMode
                ? L10n("看图说一说；点击喇叭可先听提示", "Say what you see; tap the speaker for a hint")
                : L10n("听一听，然后说一说", "Listen, then say it"));
        }

        private void ApplyModelVisibility()
        {
            if (modelText != null) modelText.gameObject.SetActive(modelVisible);
        }

        private void UpdateWave(float time)
        {
            for (int i = 0; i < waveBars.Length; i++)
            {
                if (waveBars[i] == null) continue;
                float height = recording ? 0.55f + Mathf.Abs(Mathf.Sin(time * 7f + i * 0.9f)) : 0.25f;
                waveBars[i].localScale = new Vector3(1f, height, 1f);
            }
        }
    }
}
