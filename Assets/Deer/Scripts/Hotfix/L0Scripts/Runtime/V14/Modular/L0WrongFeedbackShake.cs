using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>
    /// One tracked wrong-answer shake per instance. Captures the resting position at start
    /// only after stopping any previous shake and flushing the parent's layout; during the
    /// tween applies an additive X offset relative to the last observed resting position —
    /// if the actual anchoredPosition diverges from what the shake last wrote, a layout or
    /// external reposition owns the rect now and becomes the new origin. Restoring removes
    /// only displacement the shake still owns and restores the pre-shake tint only when the
    /// graphic still carries the shake tint, never clobbering newer state.
    /// </summary>
    internal class L0WrongFeedbackShake
    {
        private const float ToleranceSqr = 0.0001f;

        private MonoBehaviour _owner;
        private RectTransform _target;
        private Graphic _background;
        private Color _shakeTint;
        private Color _preTint;
        private bool _ownsTint;
        private Vector2 _rest;
        private Vector2 _lastWritten;
        private Coroutine _routine;
        private float _duration;
        private float _amplitude;

        public bool IsActive => _routine != null;

        public void Play(MonoBehaviour owner, RectTransform target, Graphic background, Color wrongColor, float duration = 0.7f, float amplitude = 14f)
        {
            Stop();
            if (owner == null || target == null || !owner.gameObject.activeInHierarchy) return;
            _owner = owner;
            _target = target;
            _background = background;
            _shakeTint = wrongColor;
            _duration = Mathf.Max(0.05f, duration);
            _amplitude = amplitude;
            if (target.parent is RectTransform parent)
            {
                var layoutGroup = parent.GetComponent<LayoutGroup>();
                if (layoutGroup != null && layoutGroup.isActiveAndEnabled)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            }
            _rest = target.anchoredPosition;
            _lastWritten = _rest;
            if (_background != null)
            {
                _preTint = _background.color;
                _ownsTint = true;
                _background.color = _shakeTint;
            }
            _routine = owner.StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            float elapsed = 0f;
            while (elapsed < _duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _duration);
                float x = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * _amplitude;
                ApplyOffset(x);
                yield return null;
            }
            RestoreOwned();
        }

        private void ApplyOffset(float x)
        {
            if (_target == null) return;
            Vector2 current = _target.anchoredPosition;
            if ((current - _lastWritten).sqrMagnitude > ToleranceSqr)
                _rest = current; // layout/reposition owns the rect: adopt as new origin
            Vector2 next = _rest + new Vector2(x, 0f);
            _target.anchoredPosition = next;
            _lastWritten = next;
        }

        private void RestoreOwned()
        {
            if (_target != null)
            {
                Vector2 current = _target.anchoredPosition;
                if ((current - _lastWritten).sqrMagnitude <= ToleranceSqr)
                    _target.anchoredPosition = _rest;
                // otherwise externally driven: leave the position untouched
            }
            if (_background != null && _ownsTint && _background.color == _shakeTint)
                _background.color = _preTint;
            _ownsTint = false;
            _routine = null;
            _target = null;
            _background = null;
            _owner = null;
        }

        public void Stop()
        {
            if (_routine != null && _owner != null)
                _owner.StopCoroutine(_routine);
            _routine = null;
            if (_target != null || _background != null)
                RestoreOwned();
        }
    }
}
