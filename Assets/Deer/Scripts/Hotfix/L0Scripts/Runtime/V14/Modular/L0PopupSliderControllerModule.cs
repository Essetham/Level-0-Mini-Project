using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupSliderControllerModule : L0PopupControllerModuleBase, IL0SliderDragModule
    {
        [Header("Config")]
        public L0SliderControllerSettings config = new L0SliderControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public RectTransform sliderTrack;
        public RectTransform sliderFill;
        public RectTransform sliderHandle;
        public Image sliderHandleImage;
        public Color handleNormalColor = Color.white;
        public Color handlePressedColor = new Color(0.82f, 0.88f, 0.86f, 1f);
        public Color handleLockedColor = new Color(0.55f, 0.95f, 0.66f, 1f);

        private float _currentProgress;
        private float _targetProgress;
        private float _progressVelocity;
        private float _pressRawNormX;
        private float _lockedElapsed;
        private bool _isPressing;
        private bool _isLocked;
        private bool _passEarned;
        private L0SliderDragSurface _dragSurface;

        public override bool IsPassed => _isLocked && _passEarned;
        public bool IsLocked => _isLocked;
        public float CurrentProgress => _currentProgress;
        public bool IsSliderActiveAndEnabled => isActiveAndEnabled;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 48f;
        }

        private void Awake()
        {
            EnsureDragSurface();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            EnsureDragSurface();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnDisable()
        {
            CancelSliderInteraction();
            ClearLockState(true);
        }

        protected override void OnValidate()
        {
            config.slideDamping = Mathf.Max(0f, config.slideDamping);
            config.passHoldSeconds = Mathf.Max(0f, config.passHoldSeconds);
            config.lockThreshold = Mathf.Clamp(config.lockThreshold, 0.85f, 1f);
            config.unlockDragThreshold = Mathf.Clamp(config.unlockDragThreshold, 0.01f, 0.3f);
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0SliderControllerSettings s)
            {
                config = (L0SliderControllerSettings)s.Clone();
                if (Application.isPlaying)
                {
                    ApplyInspectorToView();
                    ResetModule();
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            if (sliderHandleImage == null && sliderHandle != null)
                sliderHandleImage = sliderHandle.GetComponent<Image>();
            EnsureDragSurface();
            ApplyProgressVisual(true);
        }

        public override void ResetModule()
        {
            CancelSliderInteraction();
            ClearLockState(true);
            _currentProgress = 0f;
            _targetProgress = 0f;
            _progressVelocity = 0f;
            ApplyProgressVisual(true);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            bool progressChanged = false;
            if (!_isLocked && !Mathf.Approximately(_currentProgress, _targetProgress))
            {
                float previousProgress = _currentProgress;
                if (config.slideDamping <= 0.0001f)
                {
                    _currentProgress = _targetProgress;
                    _progressVelocity = 0f;
                }
                else
                {
                    _currentProgress = Mathf.SmoothDamp(_currentProgress, _targetProgress, ref _progressVelocity, config.slideDamping, Mathf.Infinity, Time.unscaledDeltaTime);
                }
                float nextProgress = Mathf.Clamp01(_currentProgress);
                progressChanged = Mathf.Abs(nextProgress - previousProgress) > 0.0001f;
                _currentProgress = nextProgress;
            }

            if (_isLocked && !_passEarned)
            {
                _lockedElapsed += Time.unscaledDeltaTime;
                if (_lockedElapsed >= config.passHoldSeconds)
                {
                    _passEarned = true;
                    NotifyPassStateChanged();
                }
            }

            ApplyProgressVisual(progressChanged || _isPressing, progressChanged && !_isPressing);
        }

        private void LockProgress()
        {
            _currentProgress = 1f;
            _targetProgress = 1f;
            _progressVelocity = 0f;
            _isLocked = true;
            _passEarned = false;
            _lockedElapsed = 0f;
            SetTargetsTriggered(true);
            DriveTargetsProgress(1f);
            TriggerTargetsAudio();
            if (config.passHoldSeconds <= 0f)
            {
                _passEarned = true;
                NotifyPassStateChanged();
            }
        }

        public void HandleSliderPointerDown(float targetNormX, float rawNormX)
        {
            _isPressing = true;
            _pressRawNormX = rawNormX;
            if (_isLocked) return;
            _targetProgress = Mathf.Clamp01(targetNormX);
        }

        public void HandleSliderDrag(float targetNormX, float rawNormX)
        {
            if (!_isPressing) return;
            targetNormX = Mathf.Clamp01(targetNormX);
            if (_isLocked)
            {
                if (_pressRawNormX - rawNormX >= config.unlockDragThreshold)
                {
                    ClearLockState(true);
                    SetTargetsTriggered(false);
                    _targetProgress = targetNormX;
                    NotifyPassStateChanged();
                }
                return;
            }
            _targetProgress = targetNormX;
        }

        public void HandleSliderPointerUp(float targetNormX)
        {
            if (!_isPressing) return;
            _isPressing = false;
            if (_isLocked) return;
            targetNormX = Mathf.Clamp01(targetNormX);
            _targetProgress = targetNormX;
            if (targetNormX >= config.lockThreshold)
                LockProgress();
        }

        public void CancelSliderInteraction()
        {
            _isPressing = false;
            if (_dragSurface != null) _dragSurface.CancelActivePointer();
        }

        public float NormalizeTrackPositionRaw(Vector2 screenPosition, Camera eventCamera)
        {
            if (sliderTrack == null) return 0f;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(sliderTrack, screenPosition, eventCamera, out Vector2 local))
                return _targetProgress;
            GetTrackLocalXRange(out float minX, out float maxX);
            if (maxX - minX <= 0.001f) return 0f;
            return (local.x - minX) / (maxX - minX);
        }

        public float GetHandleNormalizedPosition()
        {
            if (sliderTrack == null || sliderHandle == null) return _currentProgress;
            GetTrackLocalXRange(out float minX, out float maxX);
            if (maxX - minX <= 0.001f) return 0f;
            return Mathf.Clamp01((sliderHandle.anchoredPosition.x - minX) / (maxX - minX));
        }

        private void GetTrackLocalXRange(out float minX, out float maxX)
        {
            Rect rect = sliderTrack != null ? sliderTrack.rect : new Rect(0f, 0f, 1f, 1f);
            float halfHandle = 0f;
            if (sliderHandle != null && sliderTrack != null)
            {
                float trackScale = Mathf.Abs(sliderTrack.lossyScale.x) > 0.0001f ? Mathf.Abs(sliderTrack.lossyScale.x) : 1f;
                halfHandle = sliderHandle.rect.width * 0.5f * Mathf.Abs(sliderHandle.lossyScale.x) / trackScale;
            }
            minX = -rect.width * sliderTrack.pivot.x + halfHandle;
            maxX = rect.width * (1f - sliderTrack.pivot.x) - halfHandle;
        }

        private void ApplyProgressVisual(bool driveTargets, bool passiveEasing = false)
        {
            float t = Mathf.Clamp01(_currentProgress);
            if (driveTargets) DriveTargetsProgress(t, passiveEasing);

            if (sliderFill != null)
            {
                sliderFill.anchorMin = new Vector2(0f, sliderFill.anchorMin.y);
                sliderFill.anchorMax = new Vector2(t, sliderFill.anchorMax.y);
            }

            if (sliderHandleImage == null && sliderHandle != null)
                sliderHandleImage = sliderHandle.GetComponent<Image>();
            if (sliderHandleImage != null)
                sliderHandleImage.color = _isLocked ? handleLockedColor : (_isPressing ? handlePressedColor : handleNormalColor);

            if (sliderTrack != null && sliderHandle != null)
            {
                GetTrackLocalXRange(out float minX, out float maxX);
                float x = Mathf.Lerp(minX, maxX, t);
                if (sliderHandle.parent == sliderTrack)
                {
                    sliderHandle.anchoredPosition = new Vector2(x, sliderHandle.anchoredPosition.y);
                }
                else
                {
                    Vector3 local = new Vector3(x, 0f, 0f);
                    Vector3 world = sliderTrack.TransformPoint(local);
                    world.z = sliderHandle.position.z;
                    sliderHandle.position = world;
                }
            }
        }

        private void ClearLockState(bool stopAudio)
        {
            if (stopAudio) StopTargetsAudio();
            _isLocked = false;
            _passEarned = false;
            _lockedElapsed = 0f;
        }

        private void EnsureDragSurface()
        {
            if (sliderTrack == null) return;
            var surface = sliderTrack.GetComponent<L0SliderDragSurface>();
            if (surface == null && Application.isPlaying) surface = sliderTrack.gameObject.AddComponent<L0SliderDragSurface>();
            if (surface != null)
            {
                surface.sliderModule = this;
                surface.track = sliderTrack;
                surface.handle = sliderHandle;
                _dragSurface = surface;
            }
        }
    }
}
