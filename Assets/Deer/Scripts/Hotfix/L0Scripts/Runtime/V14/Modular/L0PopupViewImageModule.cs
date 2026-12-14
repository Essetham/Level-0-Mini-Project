using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace L0Demo.V14
{
    public class L0PopupViewImageModule : L0PopupModuleBase, IL0PopupAnimTarget
    {
        [Header("Config")]
        public L0ViewImageSettings config = new L0ViewImageSettings();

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
        public AudioSource audioSource;

        [Header("Editor")]
        public Vector2 defaultGizmoSize = new Vector2(120f, 120f);

        private Coroutine _frameRangeRoutine;

        public L0PopupControllerModuleBase LastController { get; private set; }
        public bool IsTriggered { get; private set; }
        public GameObject TargetGameObject => gameObject;
        public RectTransform TargetRectTransform => transform as RectTransform;
        public AudioClip DefaultAudio => config != null ? config.replayAudio : null;

        private void ClaimControl(L0PopupControllerModuleBase source)
        {
            if (source == null) return;
            if (LastController != null && LastController != source)
            {
                StopFrameRangeRoutine();
                StopAudio();
                LastController.StopControllerOwnAudio();
            }
            LastController = source;
        }

        public void SetTriggeredState(bool triggered, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            IsTriggered = triggered;
        }

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 156f;
        }

        private void Awake()
        {
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnDisable()
        {
            StopFrameRangeRoutine();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0ViewImageSettings s)
            {
                config = (L0ViewImageSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        public override void ApplyInspectorToView()
        {
            if (sequencePlayer != null)
            {
                sequencePlayer.reverseFrames = config.reverseSequenceFrames;
                sequencePlayer.ApplyConfig(config.sprite, config.useSpriteSheetAnimation, config.columns, config.rows, config.fps, config.customFrames, false);
                if (sequenceViewRect == null) sequenceViewRect = sequencePlayer.transform as RectTransform;
            }
        }

        public void SetAnimationProgress(float normalizedProgress, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            StopFrameRangeRoutine();
            ApplyAnimationProgress(normalizedProgress);
        }

        public void SetAnimationFrameFloat(float frameFloat, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            StopFrameRangeRoutine();
            ApplyAnimationFrameFloat(frameFloat);
        }

        public void SetAnimationFrame(int frameIndex, L0PopupControllerModuleBase source = null)
        {
            SetAnimationFrameFloat(frameIndex, source);
        }

        public void PlayFrameRange(int startFrame, int endFrame, float durationSeconds, L0PopupControllerModuleBase source = null)
        {
            PlayFrameRange(startFrame, endFrame, durationSeconds, source, false);
        }

        // skipAnchorInterpolation: frames advance but the final transform (position/scale) is kept
        // as-is — used by scratch so the post-wipe replay cannot jump back toward the start anchor
        public void PlayFrameRange(int startFrame, int endFrame, float durationSeconds, L0PopupControllerModuleBase source, bool skipAnchorInterpolation)
        {
            ClaimControl(source);
            StopFrameRangeRoutine();
            _suppressAnchorInterpolation = skipAnchorInterpolation;
            if (!Application.isPlaying)
            {
                ApplyAnimationFrameFloat(endFrame);
                _suppressAnchorInterpolation = false;
                return;
            }
            _frameRangeRoutine = StartCoroutine(FrameRangeRoutine(startFrame, endFrame, durationSeconds));
        }

        public void PlayFullAnimationOnce(L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            if (sequencePlayer == null) return;
            int count = sequencePlayer.GetFrameCount();
            float duration = Mathf.Max(1, count - 1) / Mathf.Max(0.5f, config.fps);
            if (!Application.isPlaying)
            {
                SetAnimationFrame(0);
                return;
            }
            PlayFrameRange(0, Mathf.Max(0, count - 1), duration, source);
        }

        public void PlayAudio(AudioClip overrideClip = null, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            if (!Application.isPlaying) return;
            AudioClip clip = overrideClip != null ? overrideClip : config.replayAudio;
            EnsureAudioSource();
            if (audioSource == null) return;
            audioSource.Stop();
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        public void StopAudio()
        {
            if (audioSource != null) audioSource.Stop();
        }

        public override void PlayCorrectFeedback()
        {
            if (LastController != null || HasActiveControllerInTemplate()) return;
            PlayFullAnimationOnce();
            PlayAudio(null);
        }

        private bool HasActiveControllerInTemplate()
        {
            if (Host == null || Host.contentRoot == null) return false;
            var controllers = Host.contentRoot.GetComponentsInChildren<L0PopupControllerModuleBase>(false);
            for (int i = 0; i < controllers.Length; i++)
                if (controllers[i] != null && controllers[i].isActiveAndEnabled) return true;
            return false;
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            StopFrameRangeRoutine();
            StopAudio();
            LastController = null;
            IsTriggered = false;
            SetAnimationProgress(0f);
        }

        private void ApplyAnimationProgress(float normalizedProgress)
        {
            float t = Mathf.Clamp01(normalizedProgress);
            if (sequencePlayer != null) sequencePlayer.SetNormalizedProgress(t);
            ApplyAnchorInterpolation(t);
        }

        private void ApplyAnimationFrameFloat(float frameFloat)
        {
            int count = sequencePlayer != null ? sequencePlayer.GetFrameCount() : 0;
            if (sequencePlayer != null && count > 0)
                sequencePlayer.SetFrameIndex(Mathf.RoundToInt(frameFloat));
            float t = count > 1 ? Mathf.Clamp01(frameFloat / (count - 1)) : 0f;
            ApplyAnchorInterpolation(t);
        }

        private bool _suppressAnchorInterpolation;

        private void ApplyAnchorInterpolation(float t)
        {
            if (_suppressAnchorInterpolation) return;
            if (sequenceViewRect == null || startStateAnchor == null || endStateAnchor == null) return;
            Vector2 startPos = GetPositionInSequenceParent(startStateAnchor);
            Vector2 endPos = GetPositionInSequenceParent(endStateAnchor);
            sequenceViewRect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, t);
            sequenceViewRect.localScale = Vector3.LerpUnclamped(startStateAnchor.localScale, endStateAnchor.localScale, t);
        }

        private IEnumerator FrameRangeRoutine(int startFrame, int endFrame, float durationSeconds)
        {
            float duration = Mathf.Max(0f, durationSeconds);
            if (duration <= 0.0001f)
            {
                ApplyAnimationFrameFloat(endFrame);
                _frameRangeRoutine = null;
                _suppressAnchorInterpolation = false;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                ApplyAnimationFrameFloat(Mathf.Lerp(startFrame, endFrame, t));
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            ApplyAnimationFrameFloat(endFrame);
            _frameRangeRoutine = null;
            _suppressAnchorInterpolation = false;
        }

        private void StopFrameRangeRoutine()
        {
            _suppressAnchorInterpolation = false;
            if (_frameRangeRoutine == null) return;
            StopCoroutine(_frameRangeRoutine);
            _frameRangeRoutine = null;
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
