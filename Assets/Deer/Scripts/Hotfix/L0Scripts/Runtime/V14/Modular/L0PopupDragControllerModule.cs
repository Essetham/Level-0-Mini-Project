using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupDragControllerModule : L0PopupControllerModuleBase, IL0OptionDragModule
    {
        [Header("Config")]
        public L0DragControllerSettings config = new L0DragControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public RectTransform[] optionCards = new RectTransform[2];
        public Image[] cardBackgrounds = new Image[2];
        public L0SpriteSequencePlayer[] sequencePlayers = new L0SpriteSequencePlayer[2];
        public L0DragOptionSurface[] dragSurfaces = new L0DragOptionSurface[2];

        private bool _solved;
        private int _consumedIndex = -1;
        private int _activeDragIndex = -1;
        private RectTransform _dragGhost;
        private Image _dragGhostImage;
        private readonly Vector2?[] _basePositions = new Vector2?[2];
        private readonly Coroutine[] _shakeRoutines = new Coroutine[2];
        private readonly List<IL0PopupAnimTarget> _dropTargetBuffer = new List<IL0PopupAnimTarget>();

        public override bool IsPassed => _solved;

        private void Reset()
        {
            layout.preferredWidth = 430f;
            layout.preferredHeight = 190f;
        }

        private void Awake()
        {
            BindDragSurfaces();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            BindDragSurfaces();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnDisable()
        {
            CancelDrag(_activeDragIndex);
        }

        protected override void OnValidate()
        {
            if (config != null) config.correctIndex = Mathf.Clamp(config.correctIndex, 0, 1);
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0DragControllerSettings s)
            {
                config = (L0DragControllerSettings)s.Clone();
                if (Application.isPlaying)
                {
                    ApplyInspectorToView();
                    ResetModule();
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            BindDragSurfaces();
            ApplyOption(0, config != null ? config.leftOption : null);
            ApplyOption(1, config != null ? config.rightOption : null);
            for (int i = 0; i < 2; i++)
                SetOptionImageVisible(i, i != _consumedIndex && ResolveOptionSprite(i) != null);
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            DestroyGhost();
            StopAllCoroutines();
            for (int i = 0; i < 2; i++)
            {
                _shakeRoutines[i] = null;
                RestoreCardVisual(i);
                SetOptionImageVisible(i, ResolveOptionSprite(i) != null);
                if (cardBackgrounds != null && i < cardBackgrounds.Length && cardBackgrounds[i] != null)
                    cardBackgrounds[i].color = Color.white;
            }
            _solved = false;
            _consumedIndex = -1;
            _activeDragIndex = -1;
            StopTargetsAudio();
        }

        public bool CanDragOption(int optionIndex)
        {
            if (!Application.isPlaying || _solved || optionIndex < 0 || optionIndex >= 2) return false;
            if (optionIndex == _consumedIndex) return false;
            return ResolveOptionSprite(optionIndex) != null;
        }

        public void HandleOptionPointerDown(int optionIndex, Vector2 screenPosition, Camera eventCamera)
        {
            if (!CanDragOption(optionIndex) || _activeDragIndex >= 0) return;
            _activeDragIndex = optionIndex;
            SetOptionImageVisible(optionIndex, false);
            ShowGhost(optionIndex, screenPosition, eventCamera);
        }

        public void HandleOptionDrag(int optionIndex, Vector2 screenPosition, Camera eventCamera)
        {
            if (optionIndex != _activeDragIndex) return;
            MoveGhost(screenPosition, eventCamera);
        }

        public void HandleOptionPointerUp(int optionIndex, Vector2 screenPosition, Camera eventCamera)
        {
            if (optionIndex != _activeDragIndex) return;
            _activeDragIndex = -1;
            DestroyGhost();

            IL0PopupAnimTarget droppedTarget = null;
            CollectTargets(_dropTargetBuffer);
            for (int i = 0; i < _dropTargetBuffer.Count; i++)
            {
                var target = _dropTargetBuffer[i];
                if (target == null || target.TargetRectTransform == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(target.TargetRectTransform, screenPosition, eventCamera))
                {
                    droppedTarget = target;
                    break;
                }
            }
            _dropTargetBuffer.Clear();

            if (droppedTarget == null)
            {
                RestoreOptionAfterDrop(optionIndex);
                return;
            }

            int correctIndex = Mathf.Clamp(config != null ? config.correctIndex : 0, 0, 1);
            bool correct = optionIndex == correctIndex;
            Host?.NotifyChoiceAnswered(correct);
            if (correct)
            {
                _consumedIndex = optionIndex;
                SetOptionImageVisible(optionIndex, false);
                TriggerSingleTarget(droppedTarget, true);
                _solved = true;
                NotifyPassStateChanged();
            }
            else
            {
                RestoreOptionAfterDrop(optionIndex);
                StartWrongShake(optionIndex);
            }
        }

        public void CancelDrag(int optionIndex)
        {
            if (optionIndex < 0 || optionIndex != _activeDragIndex) return;
            _activeDragIndex = -1;
            DestroyGhost();
            RestoreOptionAfterDrop(optionIndex);
        }

        private void ApplyOption(int idx, L0ImageOptionConfig cfg)
        {
            if (sequencePlayers == null || idx >= sequencePlayers.Length || sequencePlayers[idx] == null || cfg == null) return;
            sequencePlayers[idx].ApplyConfig(cfg.sprite, cfg.useSpriteSheetAnimation, cfg.columns, cfg.rows, cfg.fps, cfg.customFrames, false);
        }

        private Sprite ResolveOptionSprite(int idx)
        {
            if (sequencePlayers != null && idx < sequencePlayers.Length && sequencePlayers[idx] != null &&
                sequencePlayers[idx].targetImage != null && sequencePlayers[idx].targetImage.sprite != null)
                return sequencePlayers[idx].targetImage.sprite;
            var cfg = idx == 0 ? config?.leftOption : config?.rightOption;
            if (cfg == null) return null;
            if (cfg.customFrames != null)
            {
                for (int i = 0; i < cfg.customFrames.Length; i++)
                    if (cfg.customFrames[i] != null) return cfg.customFrames[i];
            }
            return cfg.sprite;
        }

        private void SetOptionImageVisible(int idx, bool visible)
        {
            if (sequencePlayers == null || idx >= sequencePlayers.Length || sequencePlayers[idx] == null) return;
            if (sequencePlayers[idx].targetImage == null) sequencePlayers[idx].targetImage = sequencePlayers[idx].GetComponent<Image>();
            if (sequencePlayers[idx].targetImage != null)
                sequencePlayers[idx].targetImage.enabled = visible;
        }

        private void ShowGhost(int optionIndex, Vector2 screenPosition, Camera eventCamera)
        {
            EnsureGhost();
            if (_dragGhost == null || _dragGhostImage == null) return;
            Sprite sprite = ResolveOptionSprite(optionIndex);
            _dragGhostImage.sprite = sprite;
            _dragGhostImage.enabled = sprite != null;
            var sourceImage = sequencePlayers != null && optionIndex < sequencePlayers.Length && sequencePlayers[optionIndex] != null
                ? sequencePlayers[optionIndex].targetImage : null;
            if (sourceImage != null)
            {
                var sourceRt = sourceImage.rectTransform;
                _dragGhost.sizeDelta = sourceRt.rect.size;
                var parentScale = _dragGhost.parent != null ? _dragGhost.parent.lossyScale : Vector3.one;
                _dragGhost.localScale = new Vector3(
                    SafeScaleRatio(sourceRt.lossyScale.x, parentScale.x),
                    SafeScaleRatio(sourceRt.lossyScale.y, parentScale.y),
                    1f);
            }
            _dragGhost.gameObject.SetActive(true);
            MoveGhost(screenPosition, eventCamera);
        }

        private static float SafeScaleRatio(float child, float parent)
        {
            return Mathf.Abs(parent) > 0.0001f ? child / parent : 1f;
        }

        private void EnsureGhost()
        {
            if (_dragGhost != null || !Application.isPlaying) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Transform parent = canvas != null ? canvas.transform : (Host != null ? Host.transform : transform.root);
            var go = new GameObject("DragGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            _dragGhost = go.transform as RectTransform;
            _dragGhost.SetParent(parent, false);
            _dragGhost.SetAsLastSibling();
            _dragGhost.pivot = new Vector2(0.5f, 0.5f);
            var group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            _dragGhostImage = go.GetComponent<Image>();
            _dragGhostImage.preserveAspect = true;
            _dragGhostImage.raycastTarget = false;
        }

        private void MoveGhost(Vector2 screenPosition, Camera eventCamera)
        {
            if (_dragGhost == null) return;
            var parent = _dragGhost.parent as RectTransform;
            if (parent == null) return;
            Camera cam = eventCamera;
            var canvas = GetComponentInParent<Canvas>();
            if (cam == null && canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screenPosition, cam, out Vector3 world))
                _dragGhost.position = world;
        }

        private void DestroyGhost()
        {
            if (_dragGhost == null) return;
            if (Application.isPlaying) Destroy(_dragGhost.gameObject);
            else DestroyImmediate(_dragGhost.gameObject);
            _dragGhost = null;
            _dragGhostImage = null;
        }

        private void RestoreOptionAfterDrop(int idx)
        {
            SetOptionImageVisible(idx, ResolveOptionSprite(idx) != null);
        }

        private RectTransform CardRt(int idx)
        {
            if (optionCards != null && idx < optionCards.Length && optionCards[idx] != null) return optionCards[idx];
            if (dragSurfaces != null && idx < dragSurfaces.Length && dragSurfaces[idx] != null) return dragSurfaces[idx].transform as RectTransform;
            return null;
        }

        private Vector2 BasePos(int idx)
        {
            var rt = CardRt(idx);
            if (rt == null) return Vector2.zero;
            if (!_basePositions[idx].HasValue) _basePositions[idx] = rt.anchoredPosition;
            return _basePositions[idx].Value;
        }

        private void StartWrongShake(int idx)
        {
            RestoreCardVisual(idx);
            if (!Application.isPlaying) return;
            if (_shakeRoutines[idx] != null) StopCoroutine(_shakeRoutines[idx]);
            _shakeRoutines[idx] = StartCoroutine(ShakeWrongRoutine(idx));
        }

        private IEnumerator ShakeWrongRoutine(int idx)
        {
            var rt = CardRt(idx);
            if (rt == null) yield break;
            Vector2 bp = BasePos(idx);
            if (cardBackgrounds != null && idx < cardBackgrounds.Length && cardBackgrounds[idx] != null)
                cardBackgrounds[idx].color = L0V14Spec.ValaWrongBg;

            float elapsed = 0f;
            const float duration = 0.7f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float x = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * 14f;
                rt.anchoredPosition = bp + new Vector2(x, 0f);
                yield return null;
            }

            rt.anchoredPosition = bp;
            rt.localScale = Vector3.one;
            if (!_solved && cardBackgrounds != null && idx < cardBackgrounds.Length && cardBackgrounds[idx] != null)
                cardBackgrounds[idx].color = Color.white;
            _shakeRoutines[idx] = null;
        }

        private void RestoreCardVisual(int idx)
        {
            var rt = CardRt(idx);
            if (rt == null) return;
            rt.anchoredPosition = BasePos(idx);
            rt.localScale = Vector3.one;
        }

        private void BindDragSurfaces()
        {
            if (dragSurfaces == null) return;
            for (int i = 0; i < dragSurfaces.Length && i < 2; i++)
            {
                if (dragSurfaces[i] == null) continue;
                dragSurfaces[i].module = this;
                dragSurfaces[i].optionIndex = i;
            }
        }
    }
}
