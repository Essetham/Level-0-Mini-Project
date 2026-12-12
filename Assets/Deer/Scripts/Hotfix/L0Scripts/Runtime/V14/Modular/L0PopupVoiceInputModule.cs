using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14
{
    public class L0PopupVoiceInputModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0VoiceInputSettings config = new L0VoiceInputSettings();

        public override L0PopupModuleSettings Settings => config;

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0VoiceInputSettings s)
            {
                config = (L0VoiceInputSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Button micButton;
        public Image micButtonImage;
        public SVGImage micIcon;
        public Sprite purpleMicSprite;
        public Sprite greenPassSprite;
        public Sprite micIconSprite;
        public Sprite checkIconSprite;
        public RectTransform waveRoot;
        public RectTransform[] waveBars = new RectTransform[3];

        private bool _passed;
        private bool _pressing;
        private bool _recording;
        private bool _evaluating;
        private Coroutine _pressRoutine;
        private Vector2? _basePos;
        private Color? _baseColor;
        private AudioClip _recordClip;

        public override bool IsPassed => _passed;

        private void Reset()
        {
            layout.preferredWidth = 140f;
            layout.preferredHeight = 96f;
        }

        private void Awake()
        {

            BindButtons();
            ResetVisuals();
        }

        private void OnDisable()
        {
            StopRecordingSafe();
        }

        private void BindButtons()
        {
            if (micButton == null) return;
            micButton.onClick.RemoveAllListeners();
            micButton.onClick.AddListener(OnMicClicked);
        }

        private RectTransform MicRt => micButton != null ? micButton.transform as RectTransform : null;

        private Vector2 BasePos()
        {
            var rt = MicRt;
            if (rt == null) return Vector2.zero;
            if (!_basePos.HasValue) _basePos = rt.anchoredPosition;
            return _basePos.Value;
        }

        private Color BaseColor()
        {
            if (micButtonImage == null) return Color.white;
            if (!_baseColor.HasValue) _baseColor = micButtonImage.color;
            return _baseColor.Value;
        }

        private void OnMicClicked()
        {
            if (!ConsumeClick(micButton)) return;
            if (!Application.isPlaying || _passed || _evaluating) return;
            if (!config.enableAsrEvaluation)
            {
                if (_pressing) return;
                _pressRoutine = StartCoroutine(MicPressPassRoutine());
                return;
            }
            if (_recording)
            {
                StopRecordingAndSubmit();
                return;
            }
            if (_pressing) return;
            TryStartRecording();
        }

        // ---------- ASR recording flow ----------

        private void TryStartRecording()
        {
            if (Microphone.devices == null || Microphone.devices.Length == 0)
            {
                Debug.LogWarning("[L0VoiceInput] no microphone device found");
                _pressRoutine = StartCoroutine(FailShakeRoutine());
                return;
            }
            int seconds = Mathf.CeilToInt(Mathf.Max(0.5f, config.maxRecordSeconds));
            int sampleRate = Mathf.Max(8000, config.sampleRate);
            _recordClip = Microphone.Start(null, false, seconds, sampleRate);
            if (_recordClip == null)
            {
                Debug.LogWarning("[L0VoiceInput] Microphone.Start failed");
                _pressRoutine = StartCoroutine(FailShakeRoutine());
                return;
            }
            _recording = true;
            _pressing = true;
            ApplyPressedVisuals();
            _pressRoutine = StartCoroutine(RecordingRoutine());
        }

        private IEnumerator RecordingRoutine()
        {
            float elapsed = 0f;
            float maxSeconds = Mathf.Max(0.5f, config.maxRecordSeconds);
            while (_recording && elapsed < maxSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                AnimateWaveBars(elapsed);
                yield return null;
            }
            if (_recording) StopRecordingAndSubmit();
        }

        private void StopRecordingAndSubmit()
        {
            if (!_recording) return;
            int position = Microphone.GetPosition(null);
            StopRecordingSafe();
            int sampleRate = _recordClip != null ? _recordClip.frequency : Mathf.Max(8000, config.sampleRate);
            int minSamples = Mathf.CeilToInt(sampleRate * 0.2f);
            if (_recordClip == null || position < minSamples)
            {
                Debug.LogWarning("[L0VoiceInput] recording too short or empty (" + position + " samples)");
                RestoreIdleVisuals();
                _pressing = false;
                _pressRoutine = StartCoroutine(FailShakeRoutine());
                CleanupClip();
                return;
            }
            byte[] wav = L0PronEvalClient.EncodeWav16BitMono(_recordClip, position);
            CleanupClip();
            _pressRoutine = StartCoroutine(EvaluateRoutine(wav));
        }

        private IEnumerator EvaluateRoutine(byte[] wav)
        {
            _evaluating = true;
            string authKey = L0PronEvalClient.ResolveAuthKey(config.authKey);
            bool done = false, ok = false;
            L0PronEvalClient.L0PronEvalResponse resp = null;
            string error = null;
            var e = L0PronEvalClient.Evaluate(config.evalApiUrl, authKey, wav, config.targetWord, config.requestTimeoutSeconds,
                (o, r, err) => { done = true; ok = o; resp = r; error = err; });
            while (!done)
            {
                if (!e.MoveNext()) break;
                yield return e.Current;
            }

            bool passedEval = ok && resp != null && resp.code == 0 && resp.data != null && resp.data.totalLevel >= 1;
            if (passedEval)
            {
                Debug.Log("[L0VoiceInput] eval passed, score=" + resp.data.totalScore);
                _evaluating = false;
                _pressing = false;
                _pressRoutine = null;
                _pressRoutine = StartCoroutine(PassVisualRoutine());
            }
            else
            {
                string reason = error;
                if (string.IsNullOrEmpty(reason) && resp != null)
                    reason = "code=" + resp.code + " totalLevel=" + (resp.data != null ? resp.data.totalLevel : -1);
                Debug.LogWarning("[L0VoiceInput] eval failed: " + (reason ?? "unknown"));
                _evaluating = false;
                _pressing = false;
                _pressRoutine = null;
                RestoreIdleVisuals();
                _pressRoutine = StartCoroutine(FailShakeRoutine());
            }
        }

        private void StopRecordingSafe()
        {
            if (!_recording) return;
            _recording = false;
            if (Microphone.IsRecording(null)) Microphone.End(null);
        }

        private void CleanupClip()
        {
            if (_recordClip == null) return;
            if (Application.isPlaying) Destroy(_recordClip);
            else DestroyImmediate(_recordClip);
            _recordClip = null;
        }

        // ---------- visuals ----------

        private void ApplyPressedVisuals()
        {
            var rt = MicRt;
            Vector2 bp = BasePos();
            if (rt != null)
            {
                rt.anchoredPosition = bp + new Vector2(0f, -6f);
                rt.localScale = Vector3.one * 0.93f;
            }
            if (waveRoot != null) waveRoot.gameObject.SetActive(true);
            if (micIcon != null) micIcon.enabled = false;
        }

        private void RestoreIdleVisuals()
        {
            var rt = MicRt;
            if (rt != null)
            {
                rt.anchoredPosition = BasePos();
                rt.localScale = Vector3.one;
            }
            if (micButtonImage != null) micButtonImage.color = BaseColor();
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);
            if (micIcon != null)
            {
                if (!_passed && micIconSprite != null) micIcon.sprite = micIconSprite;
                micIcon.enabled = true;
            }
        }

        private void AnimateWaveBars(float elapsed)
        {
            for (int i = 0; i < waveBars.Length; i++)
            {
                if (waveBars[i] == null) continue;
                float h = 0.35f + Mathf.Abs(Mathf.Sin(elapsed * 10f + i * 0.9f)) * 0.65f;
                waveBars[i].localScale = new Vector3(1f, h, 1f);
            }
        }

        private IEnumerator FailShakeRoutine()
        {
            var rt = MicRt;
            Vector2 bp = BasePos();
            if (micButtonImage != null) micButtonImage.color = new Color(1f, 0.55f, 0.55f);
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                elapsed += Time.unscaledDeltaTime;
                float damping = 1f - elapsed / 0.6f;
                float offset = Mathf.Sin(elapsed * 30f) * 8f * damping;
                if (rt != null) rt.anchoredPosition = bp + new Vector2(offset, 0f);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = bp;
            if (micButtonImage != null) micButtonImage.color = BaseColor();
            _pressRoutine = null;
        }

        private IEnumerator PassVisualRoutine()
        {
            var rt = MicRt;
            if (rt != null)
            {
                rt.anchoredPosition = BasePos();
                rt.localScale = Vector3.one * 1.08f;
            }
            if (micButtonImage != null)
            {
                micButtonImage.color = BaseColor();
                if (greenPassSprite != null) micButtonImage.sprite = greenPassSprite;
            }
            if (micIcon != null)
            {
                if (checkIconSprite != null) micIcon.sprite = checkIconSprite;
                micIcon.enabled = true;
            }
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);

            _passed = true;
            Host?.NotifyVoiceCompleted(config.targetWord);
            NotifyPassStateChanged();

            float elapsed = 0f;
            while (elapsed < 0.16f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.16f);
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, t);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
            _pressRoutine = null;
        }

        // ---------- simulated pass (no mic debugging) ----------

        private IEnumerator MicPressPassRoutine()
        {
            _pressing = true;
            if (micButton != null) micButton.interactable = false;
            ApplyPressedVisuals();

            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                AnimateWaveBars(elapsed);
                yield return null;
            }

            if (micButton != null) micButton.interactable = true;
            _pressing = false;
            _pressRoutine = null;
            yield return PassVisualRoutine();
        }

        // ---------- reset ----------

        public override void ResetModule()
        {
            ClearClickCooldowns();
            _passed = false;
            _pressing = false;
            _evaluating = false;
            StopRecordingSafe();
            if (_pressRoutine != null)
            {
                StopCoroutine(_pressRoutine);
                _pressRoutine = null;
            }
            CleanupClip();
            ResetVisuals();
            _basePos = null;
        }

        private void ResetVisuals()
        {
            var rt = MicRt;
            if (rt != null)
            {
                rt.anchoredPosition = BasePos();
                rt.localScale = Vector3.one;
            }
            if (micButton != null) micButton.interactable = true;
            if (micButtonImage != null)
            {
                micButtonImage.color = BaseColor();
                if (purpleMicSprite != null) micButtonImage.sprite = purpleMicSprite;
            }
            if (micIcon != null)
            {
                if (micIconSprite != null) micIcon.sprite = micIconSprite;
                micIcon.enabled = true;
            }
            if (waveBars != null)
                for (int i = 0; i < waveBars.Length; i++)
                    if (waveBars[i] != null) waveBars[i].localScale = Vector3.one;
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);
        }
    }
}
