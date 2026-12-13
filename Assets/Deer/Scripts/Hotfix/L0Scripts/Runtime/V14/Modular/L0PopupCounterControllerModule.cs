using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupCounterControllerModule : L0PopupControllerModuleBase
    {
        [Header("Config")]
        public L0CounterControllerSettings config = new L0CounterControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public Button minusButton;
        public Button plusButton;
        public Image countBadgeBg;
        public TMP_Text countText;
        public Color normalBadgeColor = new Color(0.98f, 0.95f, 0.87f, 1f);
        public Color targetBadgeColor = new Color(0.75f, 0.95f, 0.78f, 1f);

        private int _currentCount;
        private float _targetHoldElapsed;
        private bool _passEarned;
        private L0PopupViewImageModule _boundTarget;
        private RectTransform _stageOverlay;
        private readonly List<L0SpriteSequencePlayer> _itemPlayers = new List<L0SpriteSequencePlayer>();

        public int CurrentCount => _currentCount;
        public override bool IsPassed => _passEarned && _currentCount == SafeTargetCount;

        private int SafeMaxCount => Mathf.Max(1, config != null ? config.maxCount : 6);
        private int SafeTargetCount => Mathf.Clamp(config != null ? config.targetCount : 1, 1, SafeMaxCount);

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 64f;
        }

        private void Awake()
        {
            BindButtons();
            _currentCount = Mathf.Clamp(config != null ? config.initialCount : 0, 0, SafeMaxCount);
            ApplyInspectorToView();
            if (Application.isPlaying) SetupStageOverlay();
        }

        private void OnEnable()
        {
            BindButtons();
            if (Application.isPlaying)
            {
                ApplyInspectorToView();
                SetupStageOverlay();
            }
        }

        private void OnDisable()
        {
            CleanupStageOverlay();
        }

        private void OnDestroy()
        {
            CleanupStageOverlay();
        }

        protected override void OnValidate()
        {
            if (config != null)
            {
                config.maxCount = Mathf.Max(1, config.maxCount);
                config.targetCount = Mathf.Clamp(config.targetCount, 1, config.maxCount);
                config.initialCount = Mathf.Clamp(config.initialCount, 0, config.maxCount);
                config.passHoldSeconds = Mathf.Max(0f, config.passHoldSeconds);
            }
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0CounterControllerSettings s)
            {
                config = (L0CounterControllerSettings)s.Clone();
                _currentCount = Mathf.Clamp(config.initialCount, 0, SafeMaxCount);
                ApplyInspectorToView();
                if (Application.isPlaying) ResetModule();
            }
        }

        public override void ApplyInspectorToView()
        {
            BindButtons();
            int displayCount = Application.isPlaying ? _currentCount : Mathf.Clamp(config != null ? config.initialCount : 0, 0, SafeMaxCount);
            if (countText != null)
                countText.text = displayCount.ToString();
            if (countBadgeBg != null)
                countBadgeBg.color = (Application.isPlaying && displayCount == SafeTargetCount) ? targetBadgeColor : normalBadgeColor;
            if (minusButton != null)
                minusButton.interactable = !Application.isPlaying || displayCount > 0;
            if (plusButton != null)
                plusButton.interactable = !Application.isPlaying || displayCount < SafeMaxCount;
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            _currentCount = Mathf.Clamp(config != null ? config.initialCount : 0, 0, SafeMaxCount);
            _targetHoldElapsed = 0f;
            _passEarned = false;
            StopTargetsAudio();
            ApplyInspectorToView();
            if (Application.isPlaying)
            {
                SetupStageOverlay();
                SyncStageItems(-1);
            }
        }

        public void Increment()
        {
            if (!Application.isPlaying) return;
            if (_currentCount >= SafeMaxCount) return;
            _currentCount++;
            OnCountChanged(_currentCount - 1);
        }

        public void Decrement()
        {
            if (!Application.isPlaying) return;
            if (_currentCount <= 0) return;
            _currentCount--;
            OnCountChanged(-1);
        }

        private void OnCountChanged(int newlyAddedIndex)
        {
            _targetHoldElapsed = 0f;
            bool wasPassed = _passEarned;
            _passEarned = false;
            SetTargetsTriggered(true);
            SyncStageItems(newlyAddedIndex);
            ApplyInspectorToView();

            float norm = SafeMaxCount > 0 ? Mathf.Clamp01((float)_currentCount / SafeTargetCount) : 0f;
            DriveTargetsProgress(norm);

            if (_currentCount == SafeTargetCount && config != null && config.passHoldSeconds <= 0f)
            {
                CompleteTargetCount();
                return;
            }

            if (wasPassed)
            {
                StopTargetsAudio();
                NotifyPassStateChanged();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _passEarned) return;
            if (_currentCount != SafeTargetCount) return;

            _targetHoldElapsed += Time.unscaledDeltaTime;
            if (_targetHoldElapsed >= (config != null ? config.passHoldSeconds : 0.75f))
                CompleteTargetCount();
        }

        private void CompleteTargetCount()
        {
            if (_passEarned) return;
            _passEarned = true;
            SetTargetsTriggered(true);
            for (int i = 0; i < _currentCount && i < _itemPlayers.Count; i++)
            {
                if (_itemPlayers[i] != null) _itemPlayers[i].PlayOnce();
            }
            TriggerTargetsAudio();
            NotifyPassStateChanged();
        }

        private void SetupStageOverlay()
        {
            CleanupStageOverlay();
            if (!Application.isPlaying || !isActiveAndEnabled) return;

            var targetView = FindAboveViewImage();
            if (targetView == null)
            {
                var views = new List<L0PopupViewImageModule>();
                CollectTargetViewImages(views);
                if (views.Count > 0) targetView = views[0];
            }
            if (targetView == null) return;

            _boundTarget = targetView;
            targetView.ApplyInspectorToView();
            if (targetView.sequencePlayer != null && targetView.sequencePlayer.targetImage != null)
                targetView.sequencePlayer.targetImage.enabled = false;

            RectTransform stageRt = targetView.sequenceViewRect != null
                ? targetView.sequenceViewRect
                : targetView.transform as RectTransform;
            if (stageRt == null) return;

            var overlayGo = new GameObject("L0CounterItemsStage", typeof(RectTransform));
            _stageOverlay = overlayGo.GetComponent<RectTransform>();
            _stageOverlay.SetParent(stageRt, false);
            _stageOverlay.anchorMin = Vector2.zero;
            _stageOverlay.anchorMax = Vector2.one;
            _stageOverlay.offsetMin = new Vector2(8f, 6f);
            _stageOverlay.offsetMax = new Vector2(-8f, -6f);
            _stageOverlay.localScale = Vector3.one;

            int max = SafeMaxCount;
            Sprite sprite = targetView.config != null ? targetView.config.sprite : null;
            bool useSheet = targetView.config == null || targetView.config.useSpriteSheetAnimation;
            int cols = targetView.config != null ? Mathf.Max(1, targetView.config.columns) : 2;
            int rows = targetView.config != null ? Mathf.Max(1, targetView.config.rows) : 2;
            float fps = targetView.config != null ? Mathf.Max(0.5f, targetView.config.fps) : 4f;

            for (int i = 0; i < max; i++)
            {
                var itemGo = new GameObject("CountItem_" + i, typeof(RectTransform), typeof(Image), typeof(L0SpriteSequencePlayer));
                var itemRt = itemGo.GetComponent<RectTransform>();
                itemRt.SetParent(_stageOverlay, false);
                var img = itemGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                var player = itemGo.GetComponent<L0SpriteSequencePlayer>();
                player.targetImage = img;
                player.ApplyConfig(sprite, useSheet, cols, rows, fps, null, false);
                _itemPlayers.Add(player);
            }

            SyncStageItems(-1);
        }

        private void SyncStageItems(int newlyAddedIndex)
        {
            if (_stageOverlay == null) return;
            if (_boundTarget != null && _boundTarget.sequencePlayer != null && _boundTarget.sequencePlayer.targetImage != null)
                _boundTarget.sequencePlayer.targetImage.enabled = false;

            int active = Mathf.Clamp(_currentCount, 0, _itemPlayers.Count);
            int cols = active <= 3 ? Mathf.Max(1, active) : Mathf.CeilToInt(active * 0.5f);
            int rows = active <= 3 ? 1 : 2;

            for (int i = 0; i < _itemPlayers.Count; i++)
            {
                var player = _itemPlayers[i];
                if (player == null) continue;
                bool show = i < active;
                player.gameObject.SetActive(show);
                if (!show) continue;

                int r = i / cols;
                int itemsInRow = (r == rows - 1 && active % cols != 0) ? (active % cols) : cols;
                int c = i % cols;
                float cellW = 1f / Mathf.Max(1, itemsInRow);
                float cellH = 1f / rows;
                float xMin = c * cellW;
                float yMax = 1f - r * cellH;

                var rt = player.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(xMin + 0.03f, yMax - cellH + 0.04f);
                    rt.anchorMax = new Vector2(xMin + cellW - 0.03f, yMax - 0.04f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localScale = Vector3.one;
                }

                if (i == newlyAddedIndex)
                    player.PlayOnce();
                else
                    player.SetFrameIndex(0);
            }
        }

        private void CleanupStageOverlay()
        {
            if (_boundTarget != null && _boundTarget.sequencePlayer != null && _boundTarget.sequencePlayer.targetImage != null)
            {
                _boundTarget.sequencePlayer.targetImage.enabled = _boundTarget.config != null && _boundTarget.config.sprite != null;
                _boundTarget.sequencePlayer.RefreshVisual();
            }
            if (_stageOverlay != null)
            {
                if (Application.isPlaying) Destroy(_stageOverlay.gameObject);
                else DestroyImmediate(_stageOverlay.gameObject);
            }
            _stageOverlay = null;
            _itemPlayers.Clear();
            _boundTarget = null;
        }

        private void BindButtons()
        {
            if (minusButton != null)
            {
                minusButton.onClick.RemoveAllListeners();
                minusButton.onClick.AddListener(() =>
                {
                    if (!ConsumeClick(minusButton, 0.08f)) return;
                    Decrement();
                });
            }
            if (plusButton != null)
            {
                plusButton.onClick.RemoveAllListeners();
                plusButton.onClick.AddListener(() =>
                {
                    if (!ConsumeClick(plusButton, 0.08f)) return;
                    Increment();
                });
            }
        }
    }
}
