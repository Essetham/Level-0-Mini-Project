using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    public abstract class L0PopupControllerModuleBase : L0PopupModuleBase
    {
        public virtual bool ContributesToLayout => true;

        protected abstract L0PopupControllerSettingsBase ControllerSettings { get; }

        public AudioSource audioSource;

        private readonly List<IL0PopupAnimTarget> _targetBuffer = new List<IL0PopupAnimTarget>();
        private readonly HashSet<AudioClip> _triggeredClips = new HashSet<AudioClip>();

        protected IL0PopupAnimTarget FindAboveTarget()
        {
            Transform parent = transform.parent;
            if (parent == null) return null;
            for (int i = transform.GetSiblingIndex() - 1; i >= 0; i--)
            {
                var target = parent.GetChild(i).GetComponent<IL0PopupAnimTarget>();
                if (target != null && target.TargetGameObject != null && target.TargetGameObject.activeInHierarchy)
                    return target;
            }
            return null;
        }

        protected L0PopupViewImageModule FindAboveViewImage()
        {
            return FindAboveTarget() as L0PopupViewImageModule;
        }

        protected void CollectTargets(List<IL0PopupAnimTarget> results)
        {
            if (results == null) return;
            results.Clear();
            var settings = ControllerSettings;
            if (settings == null || settings.targetMode == L0ControllerTargetMode.AboveViewImage)
            {
                var above = FindAboveTarget();
                if (above != null) results.Add(above);
                return;
            }

            Transform container = Host != null && Host.contentRoot != null ? Host.contentRoot : transform.parent;
            if (container == null) return;
            var targets = container.GetComponentsInChildren<IL0PopupAnimTarget>(false);
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                if (target == null || target.TargetGameObject == null || !target.TargetGameObject.activeInHierarchy) continue;
                if (!results.Contains(target)) results.Add(target);
            }
        }

        protected void CollectTargetViewImages(List<L0PopupViewImageModule> results)
        {
            if (results == null) return;
            results.Clear();
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] is L0PopupViewImageModule view) results.Add(view);
            _targetBuffer.Clear();
        }

        protected void DriveTargetsProgress(float normalizedProgress, bool onlyIfOwnerOrUnclaimed = false)
        {
            var settings = ControllerSettings;
            if (settings == null || !settings.playAnimation) return;
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
            {
                var target = _targetBuffer[i];
                if (target == null) continue;
                if (onlyIfOwnerOrUnclaimed && target.LastController != null && target.LastController != this)
                    continue;
                target.SetAnimationProgress(normalizedProgress, this);
            }
            _targetBuffer.Clear();
        }

        protected void DriveTargetsFrameFloat(float frameFloat)
        {
            var settings = ControllerSettings;
            if (settings == null || !settings.playAnimation) return;
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] != null) _targetBuffer[i].SetAnimationFrameFloat(frameFloat, this);
            _targetBuffer.Clear();
        }

        protected void DriveTargetsFrameRange(int startFrame, int endFrame, float durationSeconds)
        {
            var settings = ControllerSettings;
            if (settings == null || !settings.playAnimation) return;
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] != null) _targetBuffer[i].PlayFrameRange(startFrame, endFrame, durationSeconds, this);
            _targetBuffer.Clear();
        }

        protected void DriveTargetsFullAnimationOnce()
        {
            var settings = ControllerSettings;
            if (settings == null || !settings.playAnimation) return;
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] != null) _targetBuffer[i].PlayFullAnimationOnce(this);
            _targetBuffer.Clear();
        }

        protected void TriggerTargetsAudio()
        {
            var settings = ControllerSettings;
            if (settings == null || !settings.playAudio || !Application.isPlaying) return;
            if (settings.audioOverride != null)
            {
                CollectTargets(_targetBuffer);
                for (int i = 0; i < _targetBuffer.Count; i++)
                    if (_targetBuffer[i] != null) _targetBuffer[i].SetTriggeredState(_targetBuffer[i].IsTriggered, this);
                _targetBuffer.Clear();
                EnsureControllerAudioSource();
                if (audioSource != null)
                {
                    audioSource.Stop();
                    audioSource.PlayOneShot(settings.audioOverride);
                }
                return;
            }

            CollectTargets(_targetBuffer);
            _triggeredClips.Clear();
            for (int i = 0; i < _targetBuffer.Count; i++)
            {
                var target = _targetBuffer[i];
                if (target == null || target.DefaultAudio == null) continue;
                if (!_triggeredClips.Add(target.DefaultAudio)) continue;
                target.PlayAudio(null, this);
            }
            _triggeredClips.Clear();
            _targetBuffer.Clear();
        }

        protected void TriggerSingleTarget(IL0PopupAnimTarget target, bool markTriggered = true)
        {
            if (target == null) return;
            var settings = ControllerSettings;
            if (settings != null && settings.playAnimation)
                target.PlayFullAnimationOnce(this);
            if (settings != null && settings.playAudio && Application.isPlaying)
            {
                if (settings.audioOverride != null)
                {
                    EnsureControllerAudioSource();
                    if (audioSource != null)
                    {
                        audioSource.Stop();
                        audioSource.PlayOneShot(settings.audioOverride);
                    }
                }
                else
                {
                    target.PlayAudio(null, this);
                }
            }
            target.SetTriggeredState(markTriggered, this);
        }

        protected void SetTargetsTriggered(bool triggered)
        {
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] != null) _targetBuffer[i].SetTriggeredState(triggered, this);
            _targetBuffer.Clear();
        }

        protected void StopTargetsAudio()
        {
            if (audioSource != null) audioSource.Stop();
            CollectTargets(_targetBuffer);
            for (int i = 0; i < _targetBuffer.Count; i++)
                if (_targetBuffer[i] != null) _targetBuffer[i].StopAudio();
            _targetBuffer.Clear();
        }

        public void StopControllerOwnAudio()
        {
            if (audioSource != null) audioSource.Stop();
        }

        protected void EnsureControllerAudioSource()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null && Application.isPlaying) audioSource = gameObject.AddComponent<AudioSource>();
            if (audioSource != null) audioSource.playOnAwake = false;
        }
    }
}
