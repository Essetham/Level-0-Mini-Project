using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Lightweight narration navigation: replay the current line or continue after a page-turn sweep.</summary>
    public class L0V14ReplayContinuePopup : L0V14PopupBase
    {
        public Button replayButton;
        public TMP_Text replayLabel;
        public Button continueButton;
        public TMP_Text continueLabel;
        public RectTransform pageTurnLayer;
        public RectTransform pageSheet;
        public RectTransform foldShadow;
        public CanvasGroup pageTurnGroup;

        private Action _onReplay;
        private Action _onContinue;
        private Sequence _turnSequence;

        public bool IsTurning { get; private set; }

        private void Awake()
        {
            if (replayButton != null) replayButton.onClick.AddListener(() =>
            {
                if (!IsTurning) _onReplay?.Invoke();
            });
            if (continueButton != null) continueButton.onClick.AddListener(() =>
            {
                if (!IsTurning) _onContinue?.Invoke();
            });
            if (pageTurnLayer != null) pageTurnLayer.gameObject.SetActive(false);
        }

        public void Open(bool english, Action onReplay, Action onContinue)
        {
            English = english;
            _onReplay = onReplay;
            _onContinue = onContinue;
            IsTurning = false;
            SetButtonsVisible(true);
            ApplyLanguage();
            ShowRoot();

            if (group != null)
            {
                group.alpha = 0f;
                group.DOFade(1f, 0.2f).SetUpdate(true);
            }
            PopButton(replayButton);
            PopButton(continueButton);
        }

        protected override void ApplyLanguage()
        {
            if (replayLabel != null) replayLabel.text = L10n("Listen again", "重听");
            if (continueLabel != null) continueLabel.text = L10n("Continue ›", "继续 ›");
        }

        public void SetButtonsVisible(bool visible)
        {
            if (replayButton != null) replayButton.gameObject.SetActive(visible);
            if (continueButton != null) continueButton.gameObject.SetActive(visible);
        }

        public void PlayBackwardTurnAndClose(Action onComplete)
        {
            PlayTurn(true, onComplete);
        }

        public void PlayForwardTurnAndClose(Action onComplete)
        {
            PlayTurn(false, onComplete);
        }

        private void PlayTurn(bool backward, Action onComplete)
        {
            if (IsTurning) return;
            IsTurning = true;
            SetButtonsInteractable(false);
            if (pageTurnLayer == null || pageSheet == null)
            {
                IsTurning = false;
                onComplete?.Invoke();
                return;
            }

            _turnSequence?.Kill();
            pageTurnLayer.gameObject.SetActive(true);
            if (pageTurnGroup != null)
            {
                pageTurnGroup.alpha = 1f;
                pageTurnGroup.blocksRaycasts = true;
                pageTurnGroup.interactable = true;
            }

            float width = Mathf.Max(1024f, pageTurnLayer.rect.width);
            float travel = width * 0.72f;
            float startX = backward ? -travel : travel;
            float endX = backward ? travel : -travel;
            float sheetWidth = Mathf.Max(1f, pageSheet.rect.width);
            float progress = 0f;

            System.Action<float> apply = value =>
            {
                float x = Mathf.Lerp(startX, endX, value);
                float grow = value < 0.5f
                    ? Mathf.Lerp(0.16f, 0.82f, value * 2f)
                    : Mathf.Lerp(0.82f, 0.14f, (value - 0.5f) * 2f);
                pageSheet.anchoredPosition = new Vector2(x, 0f);
                pageSheet.localScale = new Vector3(grow, 1f, 1f);

                if (foldShadow != null)
                {
                    float edgeSign = backward ? 1f : -1f;
                    float edgeX = x + edgeSign * sheetWidth * grow * 0.5f;
                    foldShadow.anchoredPosition = new Vector2(edgeX - edgeSign * 30f, 0f);
                    float shadowScale = 0.45f + Mathf.Sin(value * Mathf.PI) * 0.85f;
                    foldShadow.localScale = new Vector3(shadowScale, 1f, 1f);
                }
            };

            apply(0f);
            _turnSequence = DOTween.Sequence();
            _turnSequence.Append(DOTween.To(() => progress, value => { progress = value; apply(progress); }, 1f, 0.42f).SetEase(Ease.InOutQuad));
            if (pageTurnGroup != null)
                _turnSequence.Join(pageTurnGroup.DOFade(0f, 0.1f).SetDelay(0.34f).SetEase(Ease.Linear));
            _turnSequence.OnComplete(() =>
            {
                if (pageTurnLayer != null) pageTurnLayer.gameObject.SetActive(false);
                IsTurning = false;
                onComplete?.Invoke();
            });
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (replayButton != null) replayButton.interactable = interactable;
            if (continueButton != null) continueButton.interactable = interactable;
        }

        private static void PopButton(Button button)
        {
            if (button == null) return;
            button.transform.localScale = Vector3.one * 0.96f;
            button.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        private void OnDestroy()
        {
            _turnSequence?.Kill();
        }
    }
}
