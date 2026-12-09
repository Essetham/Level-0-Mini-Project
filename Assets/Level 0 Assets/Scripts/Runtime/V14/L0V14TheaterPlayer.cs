using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Small Theater: the 15s "Five More Minutes" caption reel.</summary>
    public class L0V14TheaterPlayer : L0V14SceneBase
    {
        private L0V14Theater _show;
        private float _time;
        private bool _playing;
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _captionZh;
        private Image _fill;
        private TextMeshProUGUI _clock;
        private RectTransform _stage;
        private Button _playButton;

        protected override void Build()
        {
            _show = Content.theater;
            SetTitle(_show != null && !string.IsNullOrEmpty(_show.title) ? _show.title : "Five More Minutes", "再看五分钟");

            _stage = L0UI.Node(Root, "Stage", 112f, 96f, 800f, 480f);
            L0UI.FullImg(_stage, "Card", new Color(0.93f, 0.9f, 0.82f, 1f), "ui.rounded.18", true);
            var art = L0UI.FullImg(_stage, "Art", Color.white, null, true);
            var sprite = ArtLib != null && _show != null ? ArtLib.Get(_show.art) : null;
            if (sprite != null) { art.sprite = sprite; art.preserveAspect = true; }
            else art.color = new Color(0.86f, 0.89f, 0.79f, 1f);

            var captionRoot = L0UI.Node(Root, "Caption", 112f, 596f, 800f, 92f);
            L0UI.FullImg(captionRoot, "Bg", new Color(1f, 0.992f, 0.969f, 0.94f), "ui.rounded.18", true);
            _caption = L0UI.LTxt(captionRoot, "En", "", 24f, 12f, 752f, 36f, 24f, L0Colors.Ink, TextAlignmentOptions.Center, true);
            _captionZh = L0UI.LTxt(captionRoot, "Zh", "", 24f, 50f, 752f, 30f, 17f, L0Colors.Muted, TextAlignmentOptions.Center, true);

            var bar = L0UI.Node(Root, "Bar", 112f, 700f, 800f, 10f);
            L0UI.FullImg(bar, "Track", new Color(0.42f, 0.51f, 0.39f, 0.18f), "ui.rounded.8", true);
            _fill = L0UI.FullImg(bar, "Fill", L0Colors.Green, "ui.rounded.8", true);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillAmount = 0f;

            _clock = L0UI.LTxt(Root, "Clock", "", 0f, 716f, 160f, 30f, 15f, L0Colors.Muted, TextAlignmentOptions.Left);
            L0UI.Place((RectTransform)_clock.transform, 112f, 716f, 160f, 30f);

            _playButton = L0UI.LBtn(Root, "Play", 620f, 690f, 54f, 42f, L0Colors.GreenButton, 20, "ui.rounded.18", TogglePlay);
            L0UI.LTxt(_playButton.transform, "Icon", Tr("Pause", "暂停"), 0f, 8f, 54f, 26f, 12f, L0Colors.Paper, TextAlignmentOptions.Center, true);

            var restart = L0UI.LBtn(Root, "Restart", 686f, 690f, 54f, 42f, new Color(1f, 0.992f, 0.969f, 0.92f), 20, "ui.rounded.18", Restart);
            L0UI.LTxt(restart.transform, "Icon", Tr("Again", "重播"), 0f, 8f, 54f, 26f, 12f, L0Colors.Ink, TextAlignmentOptions.Center, true);

            _time = 0f;
            _playing = true;
            PlayVoice(_show != null ? _show.audio : null);
            UpdateFrame();
        }

        private void TogglePlay()
        {
            _playing = !_playing;
            if (_playing) { if (!Voice.isPlaying) PlayVoice(_show != null ? _show.audio : null); }
            else Voice.Pause();
            var label = _playButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = _playing ? Tr("Pause", "暂停") : Tr("Play", "播放");
        }

        private void Restart()
        {
            _time = 0f;
            _playing = true;
            PlayVoice(_show != null ? _show.audio : null);
            UpdateFrame();
        }

        private void Update()
        {
            if (_show == null) return;
            float duration = Mathf.Max(1f, _show.duration / 1000f);
            if (_playing)
            {
                _time += Time.unscaledDeltaTime;
                if (_time >= duration) { _time = duration; _playing = false; }
            }
            UpdateFrame();
        }

        private void UpdateFrame()
        {
            if (_show == null || _show.scenes == null || _show.scenes.Length == 0) return;
            float ms = _time * 1000f;
            L0V14TheaterScene current = null;
            foreach (var s in _show.scenes)
            {
                if (ms >= s.start && ms < s.end) { current = s; break; }
            }
            if (current == null) current = _show.scenes[_show.scenes.Length - 1];

            if (_caption != null) _caption.text = current.caption;
            if (_captionZh != null)
            {
                _captionZh.gameObject.SetActive(!English && !string.IsNullOrEmpty(current.captionZh));
                _captionZh.text = current.captionZh;
            }
            if (_fill != null) _fill.fillAmount = Mathf.Clamp01(_time / Mathf.Max(1f, _show.duration / 1000f));
            if (_clock != null) _clock.text = _time.ToString("0.0") + "s / " + (_show.duration / 1000f).ToString("0.0") + "s";
        }
    }
}
