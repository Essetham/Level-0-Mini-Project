using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace L0Demo.V14
{
    public class L0PopupTemplateController : L0V14PopupBase
    {
        [Header("Interaction Type")]
        public L0InteractionType interactionType;
        public bool autoLoadInteractionType = true;

        [Header("Config")]
        public L0PopupTemplateSettings config = new L0PopupTemplateSettings();

        [Header("Layout")]
        public L0PopupTemplateLayout layout = new L0PopupTemplateLayout();

        [Header("Bindings")]
        public RectTransform panelRoot;
        public RectTransform bodyBg;
        public RectTransform headerRoot;
        public RectTransform waveEdge;
        public TMP_Text titleText;
        public RectTransform contentRoot;
        public VerticalLayoutGroup contentLayout;

        [SerializeField] public bool autoResizeAtRuntime = true;

        [SerializeField, HideInInspector]
        private List<L0PopupModuleBase> _spawnedModules = new List<L0PopupModuleBase>();

        public event Action<int> HelpTriggered;
        public event Action ContinueRequested;
        public event Action<bool> ChoiceAnswered;
        public event Action<string> VoiceCompleted;
        public event Action Passed;

        public Vector2 ComputedPanelSize { get; private set; }
        public IReadOnlyList<L0PopupModuleBase> SpawnedModules => _spawnedModules;
        public bool IsPassSequenceRunning => _passSequenceRunning;
        public bool EnablePassCondition => config.enablePassCondition;
        public bool EnableEnterAnimation => config.enableEnterAnimation;

        private int _helpLevel;
        private bool _passSequenceRunning;
        private Coroutine _passRoutine;
        private Coroutine _enterRoutine;
        private Vector2 _passStartPanelPosition;
        private float _passStartGroupAlpha = 1f;
        [NonSerialized] private L0InteractionType _loadedInteractionType;

        private void Awake()
        {
            if (!Application.isPlaying) return;
            if (autoLoadInteractionType && interactionType != null)
                LoadInteractionType(interactionType);
            else
                SyncModulesAndLayout();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (autoLoadInteractionType && interactionType != null && _loadedInteractionType != interactionType)
                LoadInteractionType(interactionType);
            _helpLevel = 0;
            ResetPassSequenceVisuals();
            SyncModulesAndLayout();
            ResetAllModules();
            PlayEnterAnimation();
        }

        private void OnDisable()
        {
            StopEnterAnimation();
        }

        private void OnValidate()
        {
            layout.moduleSpacing = Mathf.Max(0f, layout.moduleSpacing);
            layout.horizontalPadding = Mathf.Max(8f, layout.horizontalPadding);
            layout.topContentPadding = Mathf.Max(4f, layout.topContentPadding);
            layout.bottomPadding = Mathf.Max(8f, layout.bottomPadding);
            layout.headerHeight = Mathf.Max(44f, layout.headerHeight);
            layout.minWidth = Mathf.Max(220f, layout.minWidth);
            layout.maxWidth = Mathf.Max(layout.minWidth, layout.maxWidth);
        }

        public void LoadInteractionType(L0InteractionType type, string customTitle = null)
        {
            interactionType = type;
            _loadedInteractionType = type;
            if (type == null) return;
            ApplyConfigData(type.templateConfig, type.modules, true);
            if (!string.IsNullOrEmpty(customTitle))
            {
                config.title = customTitle;
                if (titleText != null) titleText.text = customTitle;
            }
        }

        public void Open(L0InteractionType type, string customTitle = null)
        {
            LoadInteractionType(type, customTitle);
            Open(customTitle);
        }

        public void Open(string customTitle = null)
        {
            if (Application.isPlaying && autoLoadInteractionType && interactionType != null && _loadedInteractionType != interactionType)
                LoadInteractionType(interactionType, customTitle);
            if (!string.IsNullOrEmpty(customTitle)) config.title = customTitle;
            _helpLevel = 0;
            ResetPassSequenceVisuals();
            SyncModulesAndLayout();
            ResetAllModules();
            ShowRoot();
            PlayEnterAnimation();
        }

        public void PlayEnterAnimation()
        {
            if (!Application.isPlaying || !config.enableEnterAnimation || panelRoot == null) return;
            StopEnterAnimation();
            _enterRoutine = StartCoroutine(EnterRoutine());
        }

        private void StopEnterAnimation()
        {
            if (_enterRoutine == null) return;
            StopCoroutine(_enterRoutine);
            _enterRoutine = null;
        }

        private IEnumerator EnterRoutine()
        {
            float duration = Mathf.Max(0.05f, config.dismissSlideDuration);
            Vector2 start = new Vector2(0f, config.enterSlideDistance);
            Vector2 end = Vector2.zero;
            panelRoot.anchoredPosition = start;
            if (group != null) group.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                panelRoot.anchoredPosition = Vector2.LerpUnclamped(start, end, ease);
                if (group != null) group.alpha = t < 0.5f ? Mathf.Lerp(0f, 1f, t / 0.5f) : 1f;
                yield return null;
            }

            panelRoot.anchoredPosition = end;
            if (group != null) group.alpha = 1f;
            _enterRoutine = null;
        }

        public void ResetAllModules()
        {
            if (_spawnedModules != null && _spawnedModules.Count > 0)
            {
                for (int i = 0; i < _spawnedModules.Count; i++)
                {
                    var mod = _spawnedModules[i];
                    if (mod == null) continue;
                    mod.ResetModule();
                    mod.ApplyInspectorToView();
                }
                return;
            }

            if (contentRoot == null) return;
            var children = contentRoot.GetComponentsInChildren<L0PopupModuleBase>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == null) continue;
                children[i].ResetModule();
                children[i].ApplyInspectorToView();
            }
        }

        public void SyncModulesAndLayout()
        {
            if (titleText != null) titleText.text = config.title ?? string.Empty;
            if (contentRoot == null || panelRoot == null) return;

            CollectExistingChildModules();
            if (!Application.isPlaying) return;
            if (config != null && config.useCustomLayout)
                ApplyCustomTemplateLayout();
            else if (autoResizeAtRuntime)
                RebuildAdaptiveLayout();
        }

        public void ApplyConfigData(L0PopupTemplateSettings templateCfg, L0InteractionModuleEntry[] entries)
        {
            ApplyConfigData(templateCfg, entries, false);
        }

        public void ApplyConfigData(L0PopupTemplateSettings templateCfg, L0InteractionModuleEntry[] entries, bool forceRebuildModules)
        {
            if (templateCfg != null) config = templateCfg.Clone();
            if (titleText != null) titleText.text = config != null ? (config.title ?? string.Empty) : string.Empty;

            if (Application.isPlaying && contentRoot != null && entries != null && (forceRebuildModules || NeedsRuntimeModuleRebuild(entries)))
            {
                ClearRuntimeContentChildren();
                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    if (entry == null || entry.modulePrefab == null) continue;
                    var spawned = Instantiate(entry.modulePrefab, contentRoot);
                    spawned.name = entry.modulePrefab.name;
                }
            }

            CollectExistingChildModules();
            if (config != null && config.useCustomLayout)
                ApplyCustomTemplateLayout();

            if (entries != null)
            {
                int index = 0;
                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    if (entry == null || entry.modulePrefab == null) continue;
                    while (index < _spawnedModules.Count && (_spawnedModules[index] == null || !_spawnedModules[index].gameObject.activeSelf))
                        index++;
                    if (index >= _spawnedModules.Count) break;
                    var mod = _spawnedModules[index];
                    index++;
                    if (mod == null) continue;
                    mod.ApplySettings(entry.moduleConfig);
                    if ((config != null && config.useCustomLayout) || (entry.moduleLayout != null && entry.moduleLayout.useCustomLayout))
                    {
                        if (contentLayout != null) contentLayout.enabled = false;
                        entry.moduleLayout?.ApplyTo(mod.transform as RectTransform);
                    }
                }
            }

            if (autoResizeAtRuntime && (config == null || !config.useCustomLayout))
                RebuildAdaptiveLayout();

            for (int i = 0; i < _spawnedModules.Count; i++)
            {
                if (_spawnedModules[i] is L0PopupAudioControllerModule audioCtrl)
                    audioCtrl.AlignToAboveViewImage();
            }

            ResetAllModules();
        }

        private bool NeedsRuntimeModuleRebuild(L0InteractionModuleEntry[] entries)
        {
            if (contentRoot == null || entries == null) return false;
            var validPrefabs = new List<L0PopupModuleBase>();
            for (int i = 0; i < entries.Length; i++)
                if (entries[i] != null && entries[i].modulePrefab != null)
                    validPrefabs.Add(entries[i].modulePrefab);

            var existing = new List<L0PopupModuleBase>();
            for (int i = 0; i < contentRoot.childCount; i++)
            {
                var child = contentRoot.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;
                var mod = child.GetComponent<L0PopupModuleBase>();
                if (mod != null) existing.Add(mod);
            }

            if (existing.Count != validPrefabs.Count) return true;
            for (int i = 0; i < validPrefabs.Count; i++)
            {
                if (existing[i].GetType() != validPrefabs[i].GetType())
                    return true;
            }
            return false;
        }

        private void ClearRuntimeContentChildren()
        {
            _spawnedModules.Clear();
            if (contentRoot == null) return;
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                var childGo = contentRoot.GetChild(i).gameObject;
                childGo.SetActive(false);
                childGo.transform.SetParent(null, false);
                Destroy(childGo);
            }
        }

        public void TriggerHelp()
        {
            _helpLevel++;
            for (int i = 0; i < _spawnedModules.Count; i++)
                if (_spawnedModules[i] != null) _spawnedModules[i].OnHelpRequested(_helpLevel);
            HelpTriggered?.Invoke(_helpLevel);
        }

        public void TriggerContinue()
        {
            ContinueRequested?.Invoke();
            Close();
        }

        public bool AreAllModulesPassed()
        {
            int activeCount = 0;
            for (int i = 0; i < _spawnedModules.Count; i++)
            {
                var mod = _spawnedModules[i];
                if (mod == null || !mod.gameObject.activeSelf) continue;
                activeCount++;
                if (!mod.IsPassed) return false;
            }
            return activeCount > 0;
        }

        public void EvaluatePassCondition()
        {
            if (!Application.isPlaying || !config.enablePassCondition) return;
            if (!AreAllModulesPassed())
            {
                if (_passSequenceRunning) CancelPassSequence();
                return;
            }
            if (_passSequenceRunning) return;
            StopEnterAnimation();
            _passStartPanelPosition = panelRoot != null ? panelRoot.anchoredPosition : Vector2.zero;
            _passStartGroupAlpha = group != null ? group.alpha : 1f;
            _passSequenceRunning = true;
            _passRoutine = StartCoroutine(PassAndDismissRoutine());
        }

        private void CancelPassSequence()
        {
            if (_passRoutine != null)
            {
                StopCoroutine(_passRoutine);
                _passRoutine = null;
            }
            _passSequenceRunning = false;
            if (panelRoot != null) panelRoot.anchoredPosition = _passStartPanelPosition;
            if (group != null) group.alpha = _passStartGroupAlpha;
        }

        private IEnumerator PassAndDismissRoutine()
        {
            for (int i = 0; i < _spawnedModules.Count; i++)
            {
                var mod = _spawnedModules[i];
                if (mod != null && mod.gameObject.activeSelf) mod.PlayCorrectFeedback();
            }

            yield return new WaitForSecondsRealtime(Mathf.Max(0f, config.passDismissDelay));

            float duration = Mathf.Max(0.05f, config.dismissSlideDuration);
            float elapsed = 0f;
            Vector2 start = panelRoot != null ? panelRoot.anchoredPosition : Vector2.zero;
            Vector2 end = start + new Vector2(0f, 680f);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t * t;
                if (panelRoot != null) panelRoot.anchoredPosition = Vector2.LerpUnclamped(start, end, ease);
                if (group != null && t > 0.5f) group.alpha = Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
                yield return null;
            }

            if (panelRoot != null) panelRoot.anchoredPosition = Vector2.zero;
            if (group != null) group.alpha = 1f;
            _passRoutine = null;
            Passed?.Invoke();
            Close();
        }

        private void ResetPassSequenceVisuals()
        {
            if (_passRoutine != null)
            {
                StopCoroutine(_passRoutine);
                _passRoutine = null;
            }
            _passSequenceRunning = false;
            if (panelRoot != null) panelRoot.anchoredPosition = Vector2.zero;
            if (group != null) group.alpha = 1f;
        }

        public void NotifyChoiceAnswered(bool correct)
        {
            ChoiceAnswered?.Invoke(correct);
        }

        public void NotifyVoiceCompleted(string word)
        {
            VoiceCompleted?.Invoke(word);
        }

        private void CollectExistingChildModules()
        {
            _spawnedModules.Clear();
            if (contentRoot == null) return;
            for (int i = 0; i < contentRoot.childCount; i++)
            {
                var mod = contentRoot.GetChild(i).GetComponent<L0PopupModuleBase>();
                if (mod != null)
                {
                    mod.BindHost(this);
                    _spawnedModules.Add(mod);
                }
            }
        }

        public void CaptureCustomTemplateLayout()
        {
            if (config == null) config = new L0PopupTemplateSettings();
            if (panelRoot != null) config.customPanelSize = panelRoot.sizeDelta;
            if (contentRoot != null)
            {
                config.customContentSize = contentRoot.sizeDelta;
                config.customContentAnchoredPosition = contentRoot.anchoredPosition;
            }
        }

        public void SetCustomLayoutEnabled(bool enabled)
        {
            if (config == null) return;
            if (enabled)
            {
                if (contentLayout != null && contentLayout.enabled && contentRoot != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
                config.useCustomLayout = true;
                if (contentLayout != null) contentLayout.enabled = false;
                CaptureCustomTemplateLayout();
            }
            else
            {
                config.useCustomLayout = false;
                if (contentLayout != null) contentLayout.enabled = true;
                RebuildAdaptiveLayout();
            }
        }

        public void ApplyCustomTemplateLayout()
        {
            if (config == null || !config.useCustomLayout) return;
            if (contentLayout != null) contentLayout.enabled = false;
            if (panelRoot != null && config.customPanelSize.x > 10f && config.customPanelSize.y > 10f)
                panelRoot.sizeDelta = config.customPanelSize;
            if (contentRoot != null)
            {
                if (config.customContentSize.x > 10f && config.customContentSize.y > 10f)
                    contentRoot.sizeDelta = config.customContentSize;
                contentRoot.anchoredPosition = config.customContentAnchoredPosition;
            }
        }

        public void RebuildAdaptiveLayout()
        {
            if (config != null && config.useCustomLayout)
            {
                ApplyCustomTemplateLayout();
                return;
            }

            float maxChildW = 0f;
            float totalChildH = 0f;
            int activeCount = 0;

            if (contentRoot != null)
            {
                for (int i = 0; i < contentRoot.childCount; i++)
                {
                    var childRt = contentRoot.GetChild(i) as RectTransform;
                    if (childRt == null || !childRt.gameObject.activeSelf) continue;
                    var layoutElement = childRt.GetComponent<LayoutElement>();
                    if (layoutElement != null && layoutElement.ignoreLayout) continue;
                    var controllerModule = childRt.GetComponent<L0PopupControllerModuleBase>();
                    if (controllerModule != null && !controllerModule.ContributesToLayout) continue;

                    Vector2 childSize = MeasureChildSize(childRt);
                    maxChildW = Mathf.Max(maxChildW, childSize.x);
                    totalChildH += childSize.y;
                    activeCount++;
                }
            }

            float minContentW = Mathf.Max(160f, layout.minWidth - layout.horizontalPadding * 2f);
            float maxContentW = Mathf.Max(minContentW, layout.maxWidth - layout.horizontalPadding * 2f);
            float contentW = activeCount > 0 ? Mathf.Clamp(maxChildW, minContentW, maxContentW) : minContentW;
            float contentH = activeCount > 0 ? totalChildH + layout.moduleSpacing * Mathf.Max(0, activeCount - 1) : 110f;

            float popupW = contentW + layout.horizontalPadding * 2f;
            float headerTotalH = layout.headerInset + layout.headerHeight + layout.waveHeight;
            float popupH = headerTotalH + layout.topContentPadding + contentH + layout.bottomPadding;
            ComputedPanelSize = new Vector2(popupW, popupH);

            panelRoot.anchorMin = new Vector2(0.5f, 0.5f);
            panelRoot.anchorMax = new Vector2(0.5f, 0.5f);
            panelRoot.pivot = new Vector2(0.5f, 0.5f);
            panelRoot.sizeDelta = ComputedPanelSize;

            if (bodyBg != null)
            {
                bodyBg.anchorMin = Vector2.zero;
                bodyBg.anchorMax = Vector2.one;
                bodyBg.pivot = new Vector2(0.5f, 0.5f);
                bodyBg.offsetMin = new Vector2(-layout.bodyShadowPad, -layout.bodyShadowPad);
                bodyBg.offsetMax = new Vector2(layout.bodyShadowPad, layout.bodyShadowPad);
            }

            if (headerRoot != null)
            {
                headerRoot.anchorMin = new Vector2(0f, 1f);
                headerRoot.anchorMax = new Vector2(1f, 1f);
                headerRoot.pivot = new Vector2(0.5f, 1f);
                headerRoot.offsetMin = new Vector2(layout.headerInset, -(layout.headerInset + layout.headerHeight));
                headerRoot.offsetMax = new Vector2(-layout.headerInset, -layout.headerInset);
            }

            if (waveEdge != null)
            {
                waveEdge.anchorMin = new Vector2(0f, 1f);
                waveEdge.anchorMax = new Vector2(1f, 1f);
                waveEdge.pivot = new Vector2(0.5f, 1f);
                waveEdge.offsetMin = new Vector2(layout.headerInset, -(layout.headerInset + layout.headerHeight + layout.waveHeight));
                waveEdge.offsetMax = new Vector2(-layout.headerInset, -(layout.headerInset + layout.headerHeight));
            }

            if (contentLayout != null)
            {
                contentLayout.enabled = true;
                contentLayout.spacing = layout.moduleSpacing;
                contentLayout.childAlignment = TextAnchor.UpperCenter;
                contentLayout.childControlWidth = false;
                contentLayout.childControlHeight = false;
                contentLayout.childForceExpandWidth = false;
                contentLayout.childForceExpandHeight = false;
            }

            contentRoot.anchorMin = new Vector2(0.5f, 1f);
            contentRoot.anchorMax = new Vector2(0.5f, 1f);
            contentRoot.pivot = new Vector2(0.5f, 1f);
            contentRoot.anchoredPosition = new Vector2(0f, -(headerTotalH + layout.topContentPadding));
            contentRoot.sizeDelta = new Vector2(contentW, contentH);

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRoot);
        }

        private Vector2 MeasureChildSize(RectTransform childRt)
        {
            float fallbackW = 0f;
            float fallbackH = 0f;
            var layoutElement = childRt.GetComponent<LayoutElement>();
            if (layoutElement != null)
            {
                fallbackW = Mathf.Max(layoutElement.preferredWidth, layoutElement.minWidth);
                fallbackH = Mathf.Max(layoutElement.preferredHeight, layoutElement.minHeight);
            }
            var module = childRt.GetComponent<L0PopupModuleBase>();
            if (module != null)
            {
                if (fallbackW <= 0.01f) fallbackW = module.PreferredWidth;
                if (fallbackH <= 0.01f) fallbackH = module.PreferredHeight;
            }
            if (fallbackW <= 0.01f) fallbackW = 120f;
            if (fallbackH <= 0.01f) fallbackH = 40f;

            float w = childRt.rect.width > 0.01f ? childRt.rect.width : (childRt.sizeDelta.x > 0.01f ? childRt.sizeDelta.x : fallbackW);
            float h = childRt.rect.height > 0.01f ? childRt.rect.height : (childRt.sizeDelta.y > 0.01f ? childRt.sizeDelta.y : fallbackH);
            return new Vector2(w * Mathf.Abs(childRt.localScale.x), h * Mathf.Abs(childRt.localScale.y));
        }
    }
}
