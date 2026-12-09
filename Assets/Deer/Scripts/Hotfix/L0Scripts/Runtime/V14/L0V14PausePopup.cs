using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>1.4 `#paused-note` (lesson1/lesson2 variant): full-screen dim + round resume.</summary>
    public class L0V14PausePopup : L0V14PopupBase
    {
        public Button resumeButton;
        public Button musicButton;
        public TMP_Text musicLabel;
        public Button zoomOutButton;
        public Button zoomResetButton;
        public Button zoomInButton;
        public TMP_Text zoomLabel;

        private Action _onResume;
        private Action<bool> _onMusic;
        private Action<int> _onZoom;
        private bool _musicOn;
        private int _zoom = 100;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(() => _onResume?.Invoke());
            if (musicButton != null) musicButton.onClick.AddListener(() =>
            {
                _musicOn = !_musicOn;
                ApplyMusic();
                _onMusic?.Invoke(_musicOn);
            });
            if (zoomOutButton != null) zoomOutButton.onClick.AddListener(() => SetZoom(_zoom - 10));
            if (zoomResetButton != null) zoomResetButton.onClick.AddListener(() => SetZoom(100));
            if (zoomInButton != null) zoomInButton.onClick.AddListener(() => SetZoom(_zoom + 10));
        }

        public void Open(bool english, bool musicOn, int zoom, Action onResume, Action<bool> onMusic, Action<int> onZoom)
        {
            English = english;
            _musicOn = musicOn;
            _zoom = Mathf.Clamp(zoom, 50, 160);
            _onResume = onResume;
            _onMusic = onMusic;
            _onZoom = onZoom;
            ApplyMusic();
            ApplyZoom();
            ShowRoot();
        }

        private void SetZoom(int value)
        {
            _zoom = Mathf.Clamp(value, 50, 160);
            ApplyZoom();
            _onZoom?.Invoke(_zoom);
        }

        private void ApplyMusic()
        {
            if (musicLabel != null) musicLabel.text = _musicOn ? L10n("Music: On", "音乐：开") : L10n("Music: Off", "音乐：关");
        }

        private void ApplyZoom()
        {
            if (zoomLabel != null) zoomLabel.text = _zoom + "%";
        }

        protected override void ApplyLanguage()
        {
            ApplyMusic();
        }
    }
}
