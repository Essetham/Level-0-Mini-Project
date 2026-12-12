using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    [CustomEditor(typeof(L0PopupModuleBase), true)]
    public class L0PopupModuleEditor : UnityEditor.Editor
    {
        private L0ImageGenConfig _imageGenConfig;
        private int _imageSlotIndex;
        private bool _useReferenceImage = true;
        private bool _promptPreviewFoldout;
        private string _generationStatus = string.Empty;
        private bool _generationHandled;
        private L0SeedreamGenerationRequest _activeGeneration;
        private L0ImageSlotSpec _generationSlot;
        private bool _hasGenerationSlot;
        private readonly Dictionary<string, string> _customPrompts = new Dictionary<string, string>();

        public override void OnInspectorGUI()
        {
            var mod = (L0PopupModuleBase)target;
            EditorGUILayout.HelpBox($"{mod.GetType().Name} | {mod.PreferredWidth:0} × {mod.PreferredHeight:0}", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            base.OnInspectorGUI();
            bool inspectorChanged = EditorGUI.EndChangeCheck();
            if (inspectorChanged) ApplyInspectorChanges();

            DrawImageGenerationSection(mod);
        }

        private void ApplyInspectorChanges()
        {
            foreach (Object obj in targets)
            {
                var targetModule = obj as L0PopupModuleBase;
                if (targetModule == null) continue;
                if (PrefabUtility.IsPartOfPrefabAsset(targetModule.gameObject) &&
                    PrefabStageUtility.GetPrefabStage(targetModule.gameObject) == null)
                    continue;

                Undo.RegisterFullObjectHierarchyUndo(targetModule.gameObject, "Apply L0 Popup Module");
                targetModule.ApplyInspectorToView();
                MarkModuleHierarchyDirty(targetModule);
            }

            SceneView.RepaintAll();
        }

        private void DrawImageGenerationSection(L0PopupModuleBase mod)
        {
            if (mod == null || Application.isPlaying) return;
            bool unopenedPrefabAsset = PrefabUtility.IsPartOfPrefabAsset(mod.gameObject) &&
                PrefabStageUtility.GetPrefabStage(mod.gameObject) == null;
            if (unopenedPrefabAsset) return;

            var slots = L0SeedreamImageGenerator.CollectImageSlots(mod);
            if (slots == null || slots.Count == 0) return;

            if (_imageGenConfig == null)
                _imageGenConfig = AssetDatabase.LoadAssetAtPath<L0ImageGenConfig>(L0ImageGenConfig.DefaultAssetPath);

            HandleCompletedGeneration(mod, slots);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("AI 图片生成（Doubao-Seedream-5.5）", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                var nextConfig = (L0ImageGenConfig)EditorGUILayout.ObjectField(
                    "生成配置", _imageGenConfig, typeof(L0ImageGenConfig), false);
                if (nextConfig != _imageGenConfig) _imageGenConfig = nextConfig;
                if (GUILayout.Button("定位配置", GUILayout.Width(64)))
                {
                    _imageGenConfig = L0ImageGenConfig.LoadOrCreate();
                    Selection.activeObject = _imageGenConfig;
                    EditorGUIUtility.PingObject(_imageGenConfig);
                }
            }

            _imageSlotIndex = Mathf.Clamp(_imageSlotIndex, 0, slots.Count - 1);
            if (slots.Count > 1)
            {
                var labels = new string[slots.Count];
                for (int i = 0; i < slots.Count; i++) labels[i] = slots[i].displayLabel;
                _imageSlotIndex = EditorGUILayout.Popup("图片槽位", _imageSlotIndex, labels);
            }
            var slot = slots[_imageSlotIndex];

            EditorGUILayout.LabelField("参考图: " + (slot.currentSprite != null ? slot.currentSprite.name : "无（文生图）"));
            bool shownUseReferenceImage = _useReferenceImage && slot.currentSprite != null;
            using (new EditorGUI.DisabledScope(slot.currentSprite == null))
            {
                bool nextUseReferenceImage = EditorGUILayout.Toggle("使用当前图片作为参考图", shownUseReferenceImage);
                if (slot.currentSprite != null) _useReferenceImage = nextUseReferenceImage;
            }

            string promptKey = mod.GetInstanceID() + ":" + slot.slotId;
            _customPrompts.TryGetValue(promptKey, out string customPrompt);
            EditorGUILayout.LabelField("自定义提示词（可选）");
            string nextPrompt = EditorGUILayout.TextArea(customPrompt ?? string.Empty, GUILayout.MinHeight(44));
            if (nextPrompt != customPrompt) _customPrompts[promptKey] = nextPrompt;

            bool hasReferenceImage = _useReferenceImage && slot.currentSprite != null;
            string preview = _imageGenConfig != null
                ? L0SeedreamImageGenerator.BuildPrompt(_imageGenConfig, slot, nextPrompt, hasReferenceImage)
                : string.Empty;
            _promptPreviewFoldout = EditorGUILayout.Foldout(_promptPreviewFoldout, "最终提示词预览", true);
            if (_promptPreviewFoldout)
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.TextArea(preview, GUILayout.MinHeight(110));
            }

            bool requestInFlight = _activeGeneration != null && !_activeGeneration.IsDone;
            using (new EditorGUI.DisabledScope(requestInFlight || _imageGenConfig == null))
            {
                string buttonLabel = requestInFlight ? "生成中..." : "生成图片并引用";
                if (GUILayout.Button(buttonLabel, GUILayout.Height(26)))
                {
                    _generationStatus = "正在生成图片...";
                    _generationHandled = false;
                    _generationSlot = slot;
                    _hasGenerationSlot = true;
                    _activeGeneration = L0SeedreamImageGenerator.GenerateAsync(
                        _imageGenConfig, mod.name, slot, nextPrompt, hasReferenceImage,
                        _ =>
                        {
                            if (mod != null)
                                HandleCompletedGeneration(mod, L0SeedreamImageGenerator.CollectImageSlots(mod));
                        });
                    Repaint();
                }
            }

            if (!string.IsNullOrEmpty(_generationStatus))
                EditorGUILayout.HelpBox(_generationStatus, MessageType.None);
        }

        private void HandleCompletedGeneration(L0PopupModuleBase mod, List<L0ImageSlotSpec> slots)
        {
            if (_activeGeneration == null || !_activeGeneration.IsDone || _generationHandled) return;
            _generationHandled = true;
            if (!_activeGeneration.Success)
            {
                _generationStatus = "生成失败: " + (_activeGeneration.Error ?? "未知错误");
                Repaint();
                return;
            }

            var slot = _hasGenerationSlot ? _generationSlot : slots[Mathf.Clamp(_imageSlotIndex, 0, slots.Count - 1)];
            Undo.RegisterFullObjectHierarchyUndo(mod.gameObject, "Generate L0 Module Image");
            slot.applyResult?.Invoke(_activeGeneration.GeneratedSprite);
            mod.ApplyInspectorToView();
            MarkModuleHierarchyDirty(mod);
            _generationStatus = "生成成功: " + (_activeGeneration.AssetPath ?? _activeGeneration.GeneratedSprite.name);
            if (_activeGeneration.GeneratedSprite != null)
                EditorGUIUtility.PingObject(_activeGeneration.GeneratedSprite);
            SceneView.RepaintAll();
            Repaint();
        }

        private static void MarkModuleHierarchyDirty(L0PopupModuleBase targetModule)
        {
            bool partOfPrefabInstance = PrefabUtility.IsPartOfPrefabInstance(targetModule.gameObject);
            var components = targetModule.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null) continue;
                EditorUtility.SetDirty(component);
                if (partOfPrefabInstance)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }

            var transforms = targetModule.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                GameObject child = transforms[i].gameObject;
                EditorUtility.SetDirty(child);
                if (partOfPrefabInstance)
                    PrefabUtility.RecordPrefabInstancePropertyModifications(child);
            }
        }
    }
}
