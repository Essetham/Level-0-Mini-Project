using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupButtonControllerModule : L0PopupControllerModuleBase
    {
        [Header("Config")]
        public L0ButtonControllerSettings config = new L0ButtonControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Image buttonImage;
        public TMP_Text buttonLabelText;
        public Color buttonNormalColor = new Color(0.29f, 0.69f, 0.43f, 1f);
        public Color buttonPressedColor = new Color(0.2f, 0.56f, 0.34f, 1f);


        private bool _isPressing;
        private bool _holdStarted;
        private bool _holdCompleted;
        private bool _toggledForward;
        private bool _passed;
        private int _stepFrame;
        private float _pressElapsed;
        private L0ButtonHoldSurface _holdSurface;

        public override bool IsPassed => config.passTrigger == L0ButtonPassTrigger.None || _passed;

        private void Reset()
        {
            layout.preferredWidth = 220f;
            layout.preferredHeight = 56f;
        }

        private void Awake()
        {
            EnsureHoldSurface();
            _stepFrame = config != null ? config.tapStartFrame : 0;
            ApplyInspectorToView();
        }

        private void OnEnable()
        {
            ApplyInspectorToView();
        }

        private void OnDisable()
        {
            CancelPress();
        }

        protected override void OnValidate()
        {
            config.quickTapMaxSeconds = Mathf.Max(0.05f, config.quickTapMaxSeconds);
            config.tapStartFrame = Mathf.Max(0, config.tapStartFrame);
            config.tapEndFrame = Mathf.Max(0, config.tapEndFrame);
            config.tapPlayDuration = Mathf.Max(0.01f, config.tapPlayDuration);
            config.holdDurationSeconds = Mathf.Max(0.05f, config.holdDurationSeconds);
            config.holdStartFrame = Mathf.Max(0, config.holdStartFrame);
            config.holdEndFrame = Mathf.Max(0, config.holdEndFrame);
            config.releaseAfterHoldSeconds = Mathf.Max(0f, config.releaseAfterHoldSeconds);
            config.releaseStartFrame = Mathf.Max(0, config.releaseStartFrame);
            config.releaseEndFrame = Mathf.Max(0, config.releaseEndFrame);
            config.releasePlayDuration = Mathf.Max(0.01f, config.releasePlayDuration);
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0ButtonControllerSettings s)
            {
                config = (L0ButtonControllerSettings)s.Clone();
                _stepFrame = config.tapStartFrame;
                if (Application.isPlaying)
                {
                    ApplyInspectorToView();
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            if (buttonLabelText != null)
                buttonLabelText.text = config != null ? (config.buttonLabel ?? string.Empty) : string.Empty;
        }

        public override void ResetModule()
        {
            if (_holdSurface != null) _holdSurface.CancelActivePointer();
            CancelPress();
            _toggledForward = false;
            _passed = false;
            StopTargetsAudio();
            _stepFrame = config != null ? config.tapStartFrame : 0;
        }

        public void HandleButtonPointerDown()
        {
            if (!Application.isPlaying || _isPressing) return;
            _isPressing = true;
            _holdStarted = false;
            _holdCompleted = false;
            _pressElapsed = 0f;
            SetPressedVisual(true);
            if (!config.stepOneFramePerTap && config.audioTiming == L0ButtonAudioTiming.OnPressDown)
            {
                SetTargetsTriggered(true);
                TriggerTargetsAudio();
            }
        }

        public void HandleButtonPointerUp()
        {
            if (!_isPressing) return;
            bool wasHoldStarted = _holdStarted;
            float elapsed = _pressElapsed;
            _isPressing = false;
            SetPressedVisual(false);

            if (config.stepOneFramePerTap)
            {
                int endFrame = Mathf.Max(config.tapStartFrame, config.tapEndFrame);
                if (_stepFrame < endFrame)
                {
                    SetTargetsTriggered(true);
                    _stepFrame++;
                    DriveTargetsFrameFloat(_stepFrame);
                    if (_stepFrame >= endFrame)
                    {
                        if (config.audioTiming == L0ButtonAudioTiming.OnQuickTap)
                            TriggerTargetsAudio();
                        if (config.passTrigger == L0ButtonPassTrigger.OnQuickTap)
                            MarkPassed();
                    }
                }
            }
            else if (!wasHoldStarted)
            {
                SetTargetsTriggered(true);
                if (config.toggleOnQuickTap)
                {
                    _toggledForward = !_toggledForward;
                    int fromFrame = _toggledForward ? config.tapStartFrame : config.tapEndFrame;
                    int toFrame = _toggledForward ? config.tapEndFrame : config.tapStartFrame;
                    DriveTargetsFrameRange(fromFrame, toFrame, config.tapPlayDuration);
                    if (_toggledForward)
                    {
                        if (config.audioTiming == L0ButtonAudioTiming.OnQuickTap)
                            TriggerTargetsAudio();
                        if (config.passTrigger == L0ButtonPassTrigger.OnQuickTap)
                            MarkPassed();
                    }
                }
                else
                {
                    DriveTargetsFrameRange(config.tapStartFrame, config.tapEndFrame, config.tapPlayDuration);
                    if (config.audioTiming == L0ButtonAudioTiming.OnQuickTap)
                        TriggerTargetsAudio();
                    if (config.passTrigger == L0ButtonPassTrigger.OnQuickTap)
                        MarkPassed();
                }
            }
            else if (elapsed >= config.releaseAfterHoldSeconds)
            {
                SetTargetsTriggered(true);
                DriveTargetsFrameRange(config.releaseStartFrame, config.releaseEndFrame, config.releasePlayDuration);
                if (config.audioTiming == L0ButtonAudioTiming.OnLongPressRelease)
                    TriggerTargetsAudio();
                if (config.passTrigger == L0ButtonPassTrigger.OnLongPressRelease)
                    MarkPassed();
            }
        }

        public void CancelPress()
        {
            if (_holdSurface != null) _holdSurface.CancelActivePointer();
            _isPressing = false;
            _holdStarted = false;
            _holdCompleted = false;
            _pressElapsed = 0f;
            SetPressedVisual(false);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!_isPressing) return;
            if (config.stepOneFramePerTap) return;
            _pressElapsed += Time.unscaledDeltaTime;

            if (!_holdStarted && _pressElapsed >= config.quickTapMaxSeconds)
            {
                _holdStarted = true;
                SetTargetsTriggered(true);
                if (config.audioTiming == L0ButtonAudioTiming.OnHoldStart)
                    TriggerTargetsAudio();
            }

            if (_holdStarted)
            {
                float end = Mathf.Max(config.quickTapMaxSeconds + 0.01f, config.holdDurationSeconds);
                float t = Mathf.InverseLerp(config.quickTapMaxSeconds, end, _pressElapsed);
                DriveTargetsFrameFloat(Mathf.Lerp(config.holdStartFrame, config.holdEndFrame, t));
            }

            if (!_holdCompleted && _pressElapsed >= Mathf.Max(config.quickTapMaxSeconds, config.holdDurationSeconds))
            {
                _holdCompleted = true;
                SetTargetsTriggered(true);
                if (config.audioTiming == L0ButtonAudioTiming.OnHoldComplete)
                    TriggerTargetsAudio();
                if (config.passTrigger == L0ButtonPassTrigger.OnHoldComplete)
                    MarkPassed();
            }
        }

        private void MarkPassed()
        {
            if (_passed) return;
            _passed = true;
            NotifyPassStateChanged();
        }

        private void SetPressedVisual(bool pressed)
        {
            if (buttonImage != null)
                buttonImage.color = pressed ? buttonPressedColor : buttonNormalColor;
        }

        private void EnsureHoldSurface()
        {
            _holdSurface = GetComponent<L0ButtonHoldSurface>();
            if (_holdSurface == null) _holdSurface = GetComponentInChildren<L0ButtonHoldSurface>(true);
            if (_holdSurface != null) _holdSurface.module = this;
        }
    }
}
