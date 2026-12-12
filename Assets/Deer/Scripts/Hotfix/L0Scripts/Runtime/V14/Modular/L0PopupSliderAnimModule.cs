using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace L0Demo.V14
{
    public class L0PopupSliderAnimModule : L0PopupModuleBase, IL0SliderDragModule
    {
        [Header("Config")]
        public L0SliderAnimSettings config = new L0SliderAnimSettings();

        public override L0PopupModuleSettings Settings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public L0SpriteSequencePlayer sequencePlayer;
        public RectTransform sequenceViewRect;
        public RectTransform startStateAnchor;
        public RectTransform endStateAnchor;
        public RectTransform sliderTrack;
        public RectTransform sliderFill;
        public RectTransform sliderHandle;
        public AudioSource audioSource;
        public Image sliderHandleImage;
        public Color handleNormalColor = Color.white;
        public Color handlePressedColor = new Color(0.82f, 0.88f, 0.86f, 1f);
        public Color handleLockedColor = new Color(0.55f, 0.95f, 0.66f, 1f);

        [Header("Editor")]
        public Vector2 defaultGizmoSize = new Vector2(120f, 120f);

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
            layout.preferredWidth = 380f;
            layout.preferredHeight = 230f;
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

        private void StopCompletionAudio()
        {
            if (audioSource != null) audioSource.Stop();
        }

        private void ClearLockState(bool stopAudio)
        {
            if (stopAudio) StopCompletionAudio();
            _isLocked = false;
            _passEarned = false;
            _lockedElapsed = 0f;
        }

        protected override void OnValidate()
        {
            config.columns = Mathf.Max(1, config.columns);
            config.rows = Mathf.Max(1, config.rows);
            config.slideDamping = Mathf.Max(0f, config.slideDamping);
            config.passHoldSeconds = Mathf.Max(0f, config.passHoldSeconds);
            config.lockThreshold = Mathf.Clamp(config.lockThreshold, 0.85f, 1f);
            config.unlockDragThreshold = Mathf.Clamp(config.unlockDragThreshold, 0.01f, 0.3f);
            defaultGizmoSize.x = Mathf.Max(20f, defaultGizmoSize.x);
            defaultGizmoSize.y = Mathf.Max(20f, defaultGizmoSize.y);
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0SliderAnimSettings s)
            {
                config = (L0SliderAnimSettings)s.Clone();
                if (Application.isPlaying)
                {
                    ApplyInspectorToView();
                    ResetModule();
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            if (sequencePlayer == null && sequenceViewRect != null)
                sequencePlayer = sequenceViewRect.GetComponent<L0SpriteSequencePlayer>();
            if (sequencePlayer != null)
            {
                if (sequencePlayer.targetImage == null)
                    sequencePlayer.targetImage = sequencePlayer.GetComponent<Image>();
                sequencePlayer.ApplyConfig(config.sprite, config.useSpriteSheetAnimation, config.columns, config.rows, 4f, config.customFrames, false);
            }
            if (sliderHandleImage == null && sliderHandle != null)
                sliderHandleImage = sliderHandle.GetComponent<Image>();
            EnsureAudioSource();
            EnsureDragSurface();
            ApplyProgressVisual();
        }

        public override void ResetModule()
        {
            CancelSliderInteraction();
            ClearLockState(true);
            _currentProgress = 0f;
            _targetProgress = 0f;
            _progressVelocity = 0f;
            ApplyProgressVisual();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!_isLocked && !Mathf.Approximately(_currentProgress, _targetProgress))
            {
                if (config.slideDamping <= 0.0001f)
                {
                    _currentProgress = _targetProgress;
                    _progressVelocity = 0f;
                }
                else
                {
                    _currentProgress = Mathf.SmoothDamp(_currentProgress, _targetProgress, ref _progressVelocity, config.slideDamping, Mathf.Infinity, Time.unscaledDeltaTime);
                }
                _currentProgress = Mathf.Clamp01(_currentProgress);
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

            ApplyProgressVisual();
        }

        private void LockProgress()
        {
            _currentProgress = 1f;
            _targetProgress = 1f;
            _progressVelocity = 0f;
            _isLocked = true;
            _passEarned = false;
            _lockedElapsed = 0f;
            EnsureAudioSource();
            if (audioSource != null && config.completeAudio != null)
            {
                audioSource.Stop();
                audioSource.PlayOneShot(config.completeAudio);
            }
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

        public float NormalizeTrackPosition(Vector2 screenPosition, Camera eventCamera)
        {
            return Mathf.Clamp01(NormalizeTrackPositionRaw(screenPosition, eventCamera));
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

        private void ApplyProgressVisual()
        {
            float t = Mathf.Clamp01(_currentProgress);
            if (sequencePlayer != null)
                sequencePlayer.SetNormalizedProgress(t);

            if (sequenceViewRect != null && startStateAnchor != null && endStateAnchor != null)
            {
                Vector2 startPos = GetPositionInSequenceParent(startStateAnchor);
                Vector2 endPos = GetPositionInSequenceParent(endStateAnchor);
                sequenceViewRect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, t);
                sequenceViewRect.localScale = Vector3.LerpUnclamped(startStateAnchor.localScale, endStateAnchor.localScale, t);
            }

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

        private Vector2 GetPositionInSequenceParent(RectTransform anchor)
        {
            if (sequenceViewRect == null || anchor == null) return Vector2.zero;
            if (anchor.parent == sequenceViewRect.parent)
                return anchor.anchoredPosition;
            if (sequenceViewRect.parent == null)
                return anchor.position;
            Vector3 local = sequenceViewRect.parent.InverseTransformPoint(anchor.position);
            return new Vector2(local.x, local.y);
        }

        private void EnsureAudioSource()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null && Application.isPlaying) audioSource = gameObject.AddComponent<AudioSource>();
            if (audioSource != null) audioSource.playOnAwake = false;
        }

        private void EnsureDragSurface()
        {
            if (sliderTrack == null) return;
            var surface = sliderTrack.GetComponent<L0SliderDragSurface>();
            if (surface == null && Application.isPlaying) surface = sliderTrack.gameObject.AddComponent<L0SliderDragSurface>();
            if (surface != null)
            {
                surface.module = this;
                surface.track = sliderTrack;
                surface.handle = sliderHandle;
                _dragSurface = surface;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (startStateAnchor == null && endStateAnchor == null) return;
            bool bright = IsGizmoSelectionActive();
            if (startStateAnchor != null)
                DrawAnchorGizmo(startStateAnchor, bright ? new Color(0f, 0.95f, 1f, 0.95f) : new Color(0f, 0.75f, 0.9f, 0.35f));
            if (endStateAnchor != null)
                DrawAnchorGizmo(endStateAnchor, bright ? new Color(1f, 0.58f, 0.05f, 0.95f) : new Color(1f, 0.55f, 0.05f, 0.35f));
            if (startStateAnchor != null && endStateAnchor != null && startStateAnchor.position != endStateAnchor.position)
            {
                Gizmos.color = bright ? new Color(1f, 1f, 1f, 0.8f) : new Color(1f, 1f, 1f, 0.25f);
                Gizmos.DrawLine(startStateAnchor.position, endStateAnchor.position);
            }
        }

        private bool IsGizmoSelectionActive()
        {
            var selected = Selection.gameObjects;
            if (selected == null) return false;
            for (int i = 0; i < selected.Length; i++)
            {
                if (selected[i] == gameObject) return true;
                if (startStateAnchor != null && selected[i] == startStateAnchor.gameObject) return true;
                if (endStateAnchor != null && selected[i] == endStateAnchor.gameObject) return true;
            }
            return false;
        }

        private void DrawAnchorGizmo(RectTransform anchor, Color color)
        {
            Vector2 size = GetGizmoFrameSize();
            float hw = size.x * 0.5f;
            float hh = size.y * 0.5f;
            Matrix4x4 matrix = anchor.localToWorldMatrix;
            Vector3 bottomLeft = matrix.MultiplyPoint3x4(new Vector3(-hw, -hh, 0f));
            Vector3 bottomRight = matrix.MultiplyPoint3x4(new Vector3(hw, -hh, 0f));
            Vector3 topRight = matrix.MultiplyPoint3x4(new Vector3(hw, hh, 0f));
            Vector3 topLeft = matrix.MultiplyPoint3x4(new Vector3(-hw, hh, 0f));
            Gizmos.color = color;
            Gizmos.DrawLine(bottomLeft, bottomRight);
            Gizmos.DrawLine(bottomRight, topRight);
            Gizmos.DrawLine(topRight, topLeft);
            Gizmos.DrawLine(topLeft, bottomLeft);
        }

        private Vector2 GetGizmoFrameSize()
        {
            Vector2 spriteSize = Vector2.zero;
            if (config.customFrames != null)
            {
                for (int i = 0; i < config.customFrames.Length; i++)
                {
                    if (config.customFrames[i] != null)
                    {
                        spriteSize = config.customFrames[i].rect.size;
                        break;
                    }
                }
            }
            if (spriteSize == Vector2.zero && config.sprite != null)
            {
                spriteSize = config.useSpriteSheetAnimation
                    ? new Vector2(config.sprite.rect.width / Mathf.Max(1, config.columns), config.sprite.rect.height / Mathf.Max(1, config.rows))
                    : config.sprite.rect.size;
            }

            Vector2 fallback = defaultGizmoSize;
            fallback.x = Mathf.Max(20f, fallback.x);
            fallback.y = Mathf.Max(20f, fallback.y);
            Vector2 stageSize = sequenceViewRect != null ? sequenceViewRect.rect.size : fallback;
            if (stageSize.x <= 0.001f || stageSize.y <= 0.001f) stageSize = fallback;
            if (spriteSize.x <= 0.001f || spriteSize.y <= 0.001f) return fallback;

            float scale = Mathf.Min(stageSize.x / spriteSize.x, stageSize.y / spriteSize.y);
            return spriteSize * scale;
        }
#endif
    }
}
