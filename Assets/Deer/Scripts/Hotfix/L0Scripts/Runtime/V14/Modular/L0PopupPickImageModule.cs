using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupPickImageModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0PickImageSettings config = new L0PickImageSettings();

        public override L0PopupModuleSettings Settings => config;

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0PickImageSettings s)
            {
                config = (L0PickImageSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Button[] optionButtons = new Button[2];
        public Image[] cardBackgrounds = new Image[2];
        public L0SpriteSequencePlayer[] sequencePlayers = new L0SpriteSequencePlayer[2];

        public RectTransform[] checkBadges = new RectTransform[2];

        private bool _solved;
        private readonly L0WrongFeedbackShake[] _wrongShakes = { new L0WrongFeedbackShake(), new L0WrongFeedbackShake() };
        private int _pressedIndex = -1;
        private Vector2 _pressedOrigin;
        private Vector3 _pressedScale = Vector3.one;

        public override bool IsPassed => _solved;

        private void Reset()
        {
            layout.preferredWidth = 430f;
            layout.preferredHeight = 190f;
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
            if (optionButtons == null) return;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int idx = i;
                if (optionButtons[i] == null) continue;
                optionButtons[i].onClick.RemoveAllListeners();
                optionButtons[i].onClick.AddListener(() => OnPick(idx));
            }
        }

        public override void ApplyInspectorToView()
        {
            ApplyOption(0, config.leftOption);
            ApplyOption(1, config.rightOption);
        }

        private void ApplyOption(int idx, L0ImageOptionConfig cfg)
        {
            if (sequencePlayers == null || idx >= sequencePlayers.Length || sequencePlayers[idx] == null || cfg == null) return;
            sequencePlayers[idx].ApplyConfig(cfg.sprite, cfg.useSpriteSheetAnimation, cfg.columns, cfg.rows, cfg.fps, cfg.customFrames);
        }


        private void OnDisable()
        {
            for (int i = 0; i < _wrongShakes.Length; i++) _wrongShakes[i].Stop();
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            if (_pressedIndex >= 0)
            {
                var prt = Rt(_pressedIndex);
                if (prt != null)
                {
                    // restore only while the pressed visual is still owned: a layout that has
                    // repositioned the card anew must not be reverted
                    Vector2 pressedPos = _pressedOrigin + new Vector2(0f, -5f);
                    if ((prt.anchoredPosition - pressedPos).sqrMagnitude < 0.0001f)
                        prt.anchoredPosition = _pressedOrigin;
                    if ((prt.localScale - _pressedScale * 0.96f).sqrMagnitude < 0.0001f)
                        prt.localScale = _pressedScale;
                }
                _pressedIndex = -1;
            }
            _solved = false;
            StopAllCoroutines();
            for (int i = 0; i < 2; i++)
            {
                _wrongShakes[i].Stop();
                if (cardBackgrounds != null && i < cardBackgrounds.Length && cardBackgrounds[i] != null)
                    cardBackgrounds[i].color = Color.white;
                if (optionButtons != null && i < optionButtons.Length && optionButtons[i] != null)
                    optionButtons[i].interactable = true;
                if (checkBadges != null && i < checkBadges.Length && checkBadges[i] != null)
                {
                    checkBadges[i].gameObject.SetActive(false);
                    checkBadges[i].localScale = Vector3.one;
                }
            }
        }

        public override void OnHelpRequested(int helpLevel)
        {
            if (_solved || cardBackgrounds == null) return;
            int target = CorrectIndex;
            if (target < cardBackgrounds.Length && cardBackgrounds[target] != null)
                cardBackgrounds[target].color = L0V14Spec.ValaHintBg;
        }

        private int CorrectIndex => Mathf.Clamp(config.correctIndex, 0, 1);

        private RectTransform Rt(int idx)
        {
            return optionButtons != null && idx < optionButtons.Length && optionButtons[idx] != null
                ? optionButtons[idx].transform as RectTransform : null;
        }


        private void OnPick(int idx)
        {
            if (!ConsumeClick(idx)) return;
            if (_solved || !Application.isPlaying) return;
            bool correct = idx == CorrectIndex;
            Host?.NotifyChoiceAnswered(correct);
            if (!correct)
            {
                StartWrongShake(idx);
                return;
            }

            _solved = true;
            for (int i = 0; i < _wrongShakes.Length; i++) _wrongShakes[i].Stop();
            var rt = Rt(idx);
            if (rt != null)
            {
                if (rt.parent is RectTransform parent) LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
                _pressedIndex = idx;
                _pressedOrigin = rt.anchoredPosition;
                _pressedScale = rt.localScale;
                rt.anchoredPosition = _pressedOrigin + new Vector2(0f, -5f);
                rt.localScale = _pressedScale * 0.96f;
            }
            if (cardBackgrounds != null && idx < cardBackgrounds.Length && cardBackgrounds[idx] != null)
                cardBackgrounds[idx].color = L0V14Spec.ValaSelectedBg;
            for (int i = 0; i < optionButtons.Length; i++)
                if (optionButtons[i] != null) optionButtons[i].interactable = false;
            NotifyPassStateChanged();
        }

        private void StartWrongShake(int idx)
        {
            var rt = Rt(idx);
            var bg = cardBackgrounds != null && idx < cardBackgrounds.Length ? cardBackgrounds[idx] : null;
            _wrongShakes[idx].Play(this, rt, bg, L0V14Spec.ValaWrongBg);
        }


        public override void PlayCorrectFeedback()
        {
            int idx = CorrectIndex;
            if (cardBackgrounds != null && idx < cardBackgrounds.Length && cardBackgrounds[idx] != null)
                cardBackgrounds[idx].color = L0V14Spec.ValaCorrectBg;
            if (checkBadges == null || idx >= checkBadges.Length || checkBadges[idx] == null) return;
            checkBadges[idx].gameObject.SetActive(true);
            if (Application.isPlaying) StartCoroutine(BadgePopRoutine(checkBadges[idx]));
            else checkBadges[idx].localScale = Vector3.one;
        }

        private IEnumerator BadgePopRoutine(RectTransform badge)
        {
            float elapsed = 0f;
            const float duration = 0.25f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = t < 0.72f ? Mathf.Lerp(0f, 1.15f, t / 0.72f) : Mathf.Lerp(1.15f, 1f, (t - 0.72f) / 0.28f);
                badge.localScale = Vector3.one * scale;
                yield return null;
            }
            badge.localScale = Vector3.one;
        }

    }
}
