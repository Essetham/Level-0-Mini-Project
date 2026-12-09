using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public abstract class L0ArcadeGameBase : MonoBehaviour
    {
        protected L0DemoContext Ctx;
        protected L0ArcadeScreen Screen;
        protected RectTransform Root;
        protected bool Challenge;
        protected bool FinishedOnce;
        protected bool Paused;
        protected bool Stopped;
        private float _pausedAt;

        public event Action<bool, float> Finished;

        public abstract string Title { get; }
        public virtual int Score => 0;
        public virtual string ResultDetail => "";

        public virtual void Init(L0DemoContext ctx, L0ArcadeScreen screen, RectTransform root)
        {
            Ctx = ctx;
            Screen = screen;
            Root = root;
        }

        public virtual void Prepare(bool challenge) { }

        public abstract void Begin(bool challenge);

        public virtual void PopulateLobby(RectTransform parent, Action practice, Action challenge) { }

        public virtual void PopulateResult(RectTransform parent, bool success) { }

        public virtual void DebugStep() { }

        public virtual void OnSoundChanged() { }

        public virtual void SetPaused(bool paused)
        {
            if (Stopped || FinishedOnce || Paused == paused) return;
            Paused = paused;
            Ctx?.Audio?.SetPaused(paused);
            if (paused)
            {
                _pausedAt = Time.unscaledTime;
            }
            else
            {
                OnResumed(Time.unscaledTime - _pausedAt);
            }
            if (paused) DOTween.Pause(this);
            else DOTween.Play(this);
            foreach (var target in GetComponentsInChildren<Transform>(true))
            {
                if (paused) DOTween.Pause(target);
                else DOTween.Play(target);
            }
            foreach (var target in GetComponentsInChildren<Graphic>(true))
            {
                if (paused) DOTween.Pause(target);
                else DOTween.Play(target);
            }
            foreach (var target in GetComponentsInChildren<CanvasGroup>(true))
            {
                if (paused) DOTween.Pause(target);
                else DOTween.Play(target);
            }
        }

        protected virtual void OnResumed(float pausedSeconds) { }

        public virtual void Stop()
        {
            if (Stopped) return;
            Stopped = true;
            CancelInvoke();
            StopAllCoroutines();
            DOTween.Kill(this);
            foreach (var target in GetComponentsInChildren<Transform>(true)) DOTween.Kill(target);
            foreach (var target in GetComponentsInChildren<Graphic>(true)) DOTween.Kill(target);
            foreach (var target in GetComponentsInChildren<CanvasGroup>(true)) DOTween.Kill(target);
            if (Paused) Ctx?.Audio?.SetPaused(false);
            Ctx?.Audio?.StopVoice();
            Ctx?.Audio?.StopEffects();
        }

        protected IEnumerator WaitGameSeconds(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !Stopped)
            {
                if (!Paused) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        protected void Later(float seconds, Action action)
        {
            StartCoroutine(Delayed(seconds, action));
        }

        private IEnumerator Delayed(float seconds, Action action)
        {
            yield return WaitGameSeconds(seconds);
            if (!Stopped && !FinishedOnce) action?.Invoke();
        }

        protected void PlayWord(string id)
        {
            if (Ctx != null && Ctx.Audio != null) Ctx.Audio.PlayVoice(id + "_en");
        }

        protected float PlayWordAndGetLength(string id)
        {
            return Ctx != null && Ctx.Audio != null ? Ctx.Audio.PlayVoice(id + "_en") : 0f;
        }

        protected void Sfx(string name)
        {
            if (Ctx != null && Ctx.Audio != null) Ctx.Audio.PlaySfx(name);
        }

        protected void Finish(bool success, float seconds)
        {
            if (FinishedOnce) return;
            FinishedOnce = true;
            Finished?.Invoke(success, seconds);
        }
    }
}
