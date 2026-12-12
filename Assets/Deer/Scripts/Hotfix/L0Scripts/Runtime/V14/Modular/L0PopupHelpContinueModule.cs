using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14
{
    public class L0PopupHelpContinueModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0HelpContinueSettings config = new L0HelpContinueSettings();

        public override L0PopupModuleSettings Settings => config;

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0HelpContinueSettings s)
            {
                config = (L0HelpContinueSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Button helpButton;
        public TMP_Text helpText;
        public Button continueButton;
        public SVGImage continueIcon;

        private bool _continuePassed;
        private Coroutine _continueRoutine;
        private Vector2? _continueBasePos;

        public override bool IsPassed => _continuePassed;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 58f;
        }

        private void Awake()
        {

            BindButtons();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void BindButtons()
        {
            if (helpButton != null)
            {
                helpButton.onClick.RemoveAllListeners();
                helpButton.onClick.AddListener(() => { if (!ConsumeClick(helpButton)) return; Host?.TriggerHelp(); });
            }
            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(OnContinueClicked);
            }
        }

        public override void ApplyInspectorToView()
        {
            if (helpText != null) helpText.text = config.helpLabel ?? string.Empty;
        }

        private RectTransform ContinueRt => continueButton != null ? continueButton.transform as RectTransform : null;

        private Vector2 ContinueBasePos()
        {
            var rt = ContinueRt;
            if (rt == null) return Vector2.zero;
            if (!_continueBasePos.HasValue) _continueBasePos = rt.anchoredPosition;
            return _continueBasePos.Value;
        }

        private void OnContinueClicked()
        {
            if (!ConsumeClick(continueButton)) return;
            if (!Application.isPlaying) return;
            if (Host != null && !Host.EnablePassCondition)
            {
                Host.TriggerContinue();
                return;
            }
            if (_continueRoutine != null) return;
            _continueRoutine = StartCoroutine(ContinuePressRoutine());
        }

        private IEnumerator ContinuePressRoutine()
        {
            var rt = ContinueRt;
            if (rt != null)
            {
                rt.anchoredPosition = ContinueBasePos() + new Vector2(0f, -5f);
                rt.localScale = Vector3.one * 0.95f;
            }
            _continuePassed = true;
            NotifyPassStateChanged();

            yield return new WaitForSecondsRealtime(0.5f);

            if (this != null && gameObject.activeSelf && (Host == null || !Host.IsPassSequenceRunning))
            {
                _continuePassed = false;
                RestoreContinueVisual();
            }
            _continueRoutine = null;
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            if (_continueRoutine != null)
            {
                StopCoroutine(_continueRoutine);
                _continueRoutine = null;
            }
            _continuePassed = false;
            RestoreContinueVisual();
        }

        private void RestoreContinueVisual()
        {
            var rt = ContinueRt;
            if (rt == null) return;
            rt.anchoredPosition = ContinueBasePos();
            rt.localScale = Vector3.one;
        }
    }
}
