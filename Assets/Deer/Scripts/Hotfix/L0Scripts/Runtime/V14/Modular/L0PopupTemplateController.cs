using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace L0Demo.V14
{
    [ExecuteAlways]
    public class L0PopupTemplateController : L0V14PopupBase
    {
        [Header("Config")]
        public L0PopupTemplateSettings config = new L0PopupTemplateSettings();

        [Header("Layout")]
        public L0PopupTemplateLayout layout = new L0PopupTemplateLayout();

        [Header("Modules")]
        public List<L0PopupModuleBase> modules = new List<L0PopupModuleBase>();

        [Header("Bindings")]
        public RectTransform panelRoot;
        public RectTransform bodyBg;
        public RectTransform headerRoot;
        public RectTransform waveEdge;
        public TMP_Text titleText;
        public RectTransform contentRoot;
        public VerticalLayoutGroup contentLayout;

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
        private bool _refreshQueued;
        private bool _passSequenceRunning;
        private Coroutine _passRoutine;
        private Coroutine _enterRoutine;

        private void Awake()
        {
            SyncModulesAndLayout();
        }

        private void OnEnable()
        {
            _helpLevel = 0;
            ResetPassSequenceVisuals();
            SyncModulesAndLayout();
            if (Application.isPlaying) ResetAllModules();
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
            ScheduleLayoutRefresh();
        }

        public void Open(string customTitle = null)
        {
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

        public void ScheduleLayoutRefresh()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (_refreshQueued) return;
                _refreshQueued = true;
                EditorApplication.delayCall += () =>
                {
                    _refreshQueued = false;
                    if (this == null) return;
                    SyncModulesAndLayout();
                };
                return;
            }
#endif
            SyncModulesAndLayout();
        }

        public void SyncModulesAndLayout()
        {
            if (titleText != null) titleText.text = config.title ?? string.Empty;
            if (contentRoot == null || panelRoot == null) return;

            bool canMutateChildren = CanMutateHierarchy();
            if (canMutateChildren)
                SyncModuleInstances();
            else
                CollectExistingChildModules();

            RebuildAdaptiveLayout();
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
            if (!Application.isPlaying || !config.enablePassCondition || _passSequenceRunning) return;
            if (!AreAllModulesPassed()) return;
            StopEnterAnimation();
            _passSequenceRunning = true;
            _passRoutine = StartCoroutine(PassAndDismissRoutine());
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

        private bool CanMutateHierarchy()
        {
#if UNITY_EDITOR
            if (PrefabUtility.IsPartOfPrefabAsset(gameObject) && PrefabStageUtility.GetPrefabStage(gameObject) == null)
                return false;
#endif
            return true;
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

        private void SyncModuleInstances()
        {
            var existing = new List<L0PopupModuleBase>();
            for (int i = 0; i < contentRoot.childCount; i++)
            {
                var child = contentRoot.GetChild(i).GetComponent<L0PopupModuleBase>();
                if (child != null) existing.Add(child);
            }

            var nextSpawned = new List<L0PopupModuleBase>();
            var used = new HashSet<L0PopupModuleBase>();

            if (modules != null)
            {
                for (int i = 0; i < modules.Count; i++)
                {
                    L0PopupModuleBase spec = modules[i];
                    if (spec == null) continue;

                    string targetKey = ResolveSourceKey(spec);
                    L0PopupModuleBase match = FindReusableInstance(existing, used, spec, targetKey);
                    if (match == null)
                        match = InstantiateModule(spec, targetKey);

                    if (match != null)
                    {
                        used.Add(match);
                        match.sourcePrefabGuid = targetKey;
                        match.transform.SetParent(contentRoot, false);
                        match.transform.SetSiblingIndex(nextSpawned.Count);
                        match.BindHost(this);
                        nextSpawned.Add(match);
                    }
                }
            }

            for (int i = 0; i < existing.Count; i++)
            {
                var old = existing[i];
                if (old == null || used.Contains(old)) continue;
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            _spawnedModules = nextSpawned;
        }

        private L0PopupModuleBase FindReusableInstance(List<L0PopupModuleBase> existing, HashSet<L0PopupModuleBase> used, L0PopupModuleBase spec, string targetKey)
        {
            for (int i = 0; i < existing.Count; i++)
            {
                var candidate = existing[i];
                if (candidate == null || used.Contains(candidate)) continue;
                if (candidate == spec) return candidate;
                if (!string.IsNullOrEmpty(targetKey) && string.Equals(candidate.sourcePrefabGuid, targetKey, StringComparison.Ordinal))
                    return candidate;
#if UNITY_EDITOR
                var src = PrefabUtility.GetCorrespondingObjectFromSource(candidate);
                if (src != null && src == spec) return candidate;
#endif
                if (string.IsNullOrEmpty(targetKey) && candidate.GetType() == spec.GetType())
                    return candidate;
            }
            return null;
        }

        private L0PopupModuleBase InstantiateModule(L0PopupModuleBase spec, string sourceKey)
        {
            L0PopupModuleBase instance = null;
#if UNITY_EDITOR
            if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabAsset(spec.gameObject))
            {
                var go = PrefabUtility.InstantiatePrefab(spec.gameObject, contentRoot) as GameObject;
                if (go != null) instance = go.GetComponent<L0PopupModuleBase>();
            }
#endif
            if (instance == null)
                instance = Instantiate(spec, contentRoot, false);

            if (instance != null)
            {
                instance.name = spec.name;
                instance.sourcePrefabGuid = sourceKey;
            }
            return instance;
        }

        private static string ResolveSourceKey(L0PopupModuleBase spec)
        {
            if (spec == null) return string.Empty;
#if UNITY_EDITOR
            string path = AssetDatabase.GetAssetPath(spec.gameObject);
            if (!string.IsNullOrEmpty(path))
            {
                string guid = AssetDatabase.AssetPathToGUID(path);
                if (!string.IsNullOrEmpty(guid)) return guid;
            }
#endif
            return !string.IsNullOrEmpty(spec.sourcePrefabGuid) ? spec.sourcePrefabGuid : spec.GetType().FullName;
        }

        private void RebuildAdaptiveLayout()
        {
            float maxModW = 0f;
            float totalModH = 0f;
            int activeCount = 0;

            for (int i = 0; i < _spawnedModules.Count; i++)
            {
                var mod = _spawnedModules[i];
                if (mod == null || !mod.gameObject.activeSelf) continue;
                maxModW = Mathf.Max(maxModW, mod.PreferredWidth);
                totalModH += mod.PreferredHeight;
                activeCount++;
            }

            if (activeCount == 0 && modules != null)
            {
                for (int i = 0; i < modules.Count; i++)
                {
                    var spec = modules[i];
                    if (spec == null) continue;
                    maxModW = Mathf.Max(maxModW, spec.PreferredWidth);
                    totalModH += spec.PreferredHeight;
                    activeCount++;
                }
            }

            float minContentW = Mathf.Max(160f, layout.minWidth - layout.horizontalPadding * 2f);
            float maxContentW = Mathf.Max(minContentW, layout.maxWidth - layout.horizontalPadding * 2f);
            float contentW = activeCount > 0 ? Mathf.Clamp(maxModW, minContentW, maxContentW) : minContentW;
            float contentH = activeCount > 0 ? totalModH + layout.moduleSpacing * Mathf.Max(0, activeCount - 1) : 110f;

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
                contentLayout.spacing = layout.moduleSpacing;
                contentLayout.childAlignment = TextAnchor.UpperCenter;
                contentLayout.childControlWidth = true;
                contentLayout.childControlHeight = true;
                contentLayout.childForceExpandWidth = false;
                contentLayout.childForceExpandHeight = false;
            }

            contentRoot.anchorMin = new Vector2(0.5f, 1f);
            contentRoot.anchorMax = new Vector2(0.5f, 1f);
            contentRoot.pivot = new Vector2(0.5f, 1f);
            contentRoot.anchoredPosition = new Vector2(0f, -(headerTotalH + layout.topContentPadding));
            contentRoot.sizeDelta = new Vector2(contentW, contentH);

            for (int i = 0; i < _spawnedModules.Count; i++)
            {
                var mod = _spawnedModules[i];
                if (mod == null) continue;
                var le = mod.GetComponent<LayoutElement>();
                if (le == null) le = mod.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = Mathf.Min(contentW, mod.PreferredWidth);
                le.preferredHeight = mod.PreferredHeight;
                le.minWidth = le.preferredWidth;
                le.minHeight = le.preferredHeight;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRoot);
        }
    }
}
