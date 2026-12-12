using System.Collections;
using UnityEngine;

namespace L0Demo.V14
{
    public class L0PopupAnimatorModule : L0PopupModuleBase, IL0PopupAnimTarget
    {
        [Header("Config")]
        public L0AnimatorModuleSettings config = new L0AnimatorModuleSettings();

        public override L0PopupModuleSettings Settings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Animator targetAnimator;
        public AudioSource audioSource;

        private Coroutine _playbackRoutine;
        private int _defaultStateHash;

        public L0PopupControllerModuleBase LastController { get; private set; }
        public bool IsTriggered { get; private set; }
        public GameObject TargetGameObject => gameObject;
        public RectTransform TargetRectTransform => transform as RectTransform;
        public AudioClip DefaultAudio => config != null ? config.replayAudio : null;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 156f;
        }

        private void Awake()
        {
            EnsureAnimatorController();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            EnsureAnimatorController();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnDisable()
        {
            StopPlaybackRoutine();
        }

        protected override void OnValidate()
        {
            config.layerIndex = Mathf.Max(0, config.layerIndex);
            config.totalFrames = Mathf.Max(1, config.totalFrames);
            config.playbackSpeed = Mathf.Max(0.1f, config.playbackSpeed);
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0AnimatorModuleSettings s)
            {
                config = (L0AnimatorModuleSettings)s.Clone();
                if (Application.isPlaying)
                {
                    ApplyInspectorToView();
                    ResetModule();
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            EnsureAnimatorController();
        }

        private void ClaimControl(L0PopupControllerModuleBase source)
        {
            if (source == null) return;
            if (LastController != null && LastController != source)
            {
                StopPlaybackRoutine();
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

        private void EnsureAnimatorController()
        {
            if (targetAnimator == null) targetAnimator = GetComponentInChildren<Animator>(true);
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null && Application.isPlaying) audioSource = gameObject.AddComponent<AudioSource>();
            if (audioSource != null) audioSource.playOnAwake = false;
            if (targetAnimator != null && config != null && config.animatorController != null && targetAnimator.runtimeAnimatorController != config.animatorController)
                targetAnimator.runtimeAnimatorController = config.animatorController;
        }

        private int ResolveStateHash(int layer)
        {
            if (config != null && !string.IsNullOrEmpty(config.stateName))
                return Animator.StringToHash(config.stateName);
            if (_defaultStateHash != 0) return _defaultStateHash;
            if (targetAnimator != null && targetAnimator.isActiveAndEnabled && targetAnimator.runtimeAnimatorController != null)
            {
                int safeLayer = Mathf.Clamp(layer, 0, Mathf.Max(0, targetAnimator.layerCount - 1));
                var state = targetAnimator.GetCurrentAnimatorStateInfo(safeLayer);
                if (state.shortNameHash != 0) _defaultStateHash = state.shortNameHash;
            }
            return _defaultStateHash;
        }

        private AnimationClip ResolveClip()
        {
            var controller = targetAnimator != null ? targetAnimator.runtimeAnimatorController : null;
            if (controller == null) return null;
            var clips = controller.animationClips;
            if (clips == null || clips.Length == 0) return null;
            if (config != null && !string.IsNullOrEmpty(config.stateName))
            {
                for (int i = 0; i < clips.Length; i++)
                    if (clips[i] != null && clips[i].name == config.stateName) return clips[i];
            }
            for (int i = 0; i < clips.Length; i++)
                if (clips[i] != null) return clips[i];
            return null;
        }

        private int ResolveFrameCount()
        {
            var clip = ResolveClip();
            if (clip != null)
            {
                int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
                if (frames > 0) return Mathf.Max(2, frames);
            }
            return Mathf.Max(1, config != null ? config.totalFrames : 30);
        }

        private float ResolveClipDuration()
        {
            var clip = ResolveClip();
            float speed = Mathf.Max(0.1f, config != null ? config.playbackSpeed : 1f);
            if (clip != null && clip.length > 0.0001f) return clip.length / speed;
            return 1f;
        }

        private void ApplyNormalizedTime(float t)
        {
            EnsureAnimatorController();
            if (targetAnimator == null || !targetAnimator.isActiveAndEnabled || targetAnimator.runtimeAnimatorController == null) return;
            int layer = Mathf.Clamp(config != null ? config.layerIndex : 0, 0, Mathf.Max(0, targetAnimator.layerCount - 1));
            int hash = ResolveStateHash(layer);
            if (hash == 0) return;
            targetAnimator.speed = 0f;
            targetAnimator.Play(hash, layer, Mathf.Clamp01(t));
            targetAnimator.Update(0f);
        }

        public void SetAnimationProgress(float normalizedProgress, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            StopPlaybackRoutine();
            ApplyNormalizedTime(normalizedProgress);
        }

        public void SetAnimationFrameFloat(float frameFloat, L0PopupControllerModuleBase source = null)
        {
            int count = ResolveFrameCount();
            float t = count > 1 ? Mathf.Clamp01(frameFloat / (count - 1)) : 0f;
            SetAnimationProgress(t, source);
        }

        public void SetAnimationFrame(int frameIndex, L0PopupControllerModuleBase source = null)
        {
            SetAnimationFrameFloat(frameIndex, source);
        }

        public void PlayFrameRange(int startFrame, int endFrame, float durationSeconds, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            StopPlaybackRoutine();
            int count = ResolveFrameCount();
            float startT = count > 1 ? Mathf.Clamp01((float)startFrame / (count - 1)) : 0f;
            float endT = count > 1 ? Mathf.Clamp01((float)endFrame / (count - 1)) : 0f;
            if (!Application.isPlaying || durationSeconds <= 0.0001f)
            {
                ApplyNormalizedTime(endT);
                return;
            }
            _playbackRoutine = StartCoroutine(PlaybackRoutine(startT, endT, durationSeconds));
        }

        public void PlayFullAnimationOnce(L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            StopPlaybackRoutine();
            if (!Application.isPlaying)
            {
                ApplyNormalizedTime(0f);
                return;
            }
            _playbackRoutine = StartCoroutine(PlaybackRoutine(0f, 1f, ResolveClipDuration()));
        }

        private IEnumerator PlaybackRoutine(float startT, float endT, float duration)
        {
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.0001f, duration);
            while (elapsed < safeDuration)
            {
                float t = Mathf.Clamp01(elapsed / safeDuration);
                ApplyNormalizedTime(Mathf.LerpUnclamped(startT, endT, t));
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            ApplyNormalizedTime(endT);
            _playbackRoutine = null;
        }

        private void StopPlaybackRoutine()
        {
            if (_playbackRoutine == null) return;
            StopCoroutine(_playbackRoutine);
            _playbackRoutine = null;
        }

        public void PlayAudio(AudioClip overrideClip = null, L0PopupControllerModuleBase source = null)
        {
            ClaimControl(source);
            if (!Application.isPlaying) return;
            EnsureAnimatorController();
            if (audioSource == null) return;
            AudioClip clip = overrideClip != null ? overrideClip : (config != null ? config.replayAudio : null);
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
            StopPlaybackRoutine();
            StopAudio();
            LastController = null;
            IsTriggered = false;
            ApplyNormalizedTime(0f);
        }
    }
}
