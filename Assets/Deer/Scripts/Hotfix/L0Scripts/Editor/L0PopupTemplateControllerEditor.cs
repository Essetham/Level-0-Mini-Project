using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    [CustomEditor(typeof(L0PopupTemplateController))]
    public class L0PopupTemplateControllerEditor : UnityEditor.Editor
    {
        private GameObject _modulePrefabPicker;
        private bool _editingLayout;

        public override void OnInspectorGUI()
        {
            var ctrl = (L0PopupTemplateController)target;
            bool unopenedPrefabAsset = PrefabUtility.IsPartOfPrefabAsset(ctrl.gameObject) &&
                PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null;

            var prevInteractionType = ctrl.interactionType;
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                if (!Application.isPlaying && !unopenedPrefabAsset && ctrl.interactionType != prevInteractionType && ctrl.interactionType != null)
                {
                    L0InteractionTypeExporter.ApplyToControllerInEditor(ctrl, ctrl.interactionType);
                    return;
                }

                if (ctrl.titleText != null && !unopenedPrefabAsset)
                {
                    string nextTitle = ctrl.config != null ? (ctrl.config.title ?? string.Empty) : string.Empty;
                    if (ctrl.titleText.text != nextTitle)
                    {
                        Undo.RecordObject(ctrl.titleText, "Update L0 Popup Title");
                        ctrl.titleText.text = nextTitle;
                        EditorUtility.SetDirty(ctrl.titleText);
                        if (PrefabUtility.IsPartOfPrefabInstance(ctrl.titleText))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(ctrl.titleText);
                        SceneView.RepaintAll();
                    }
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("InteractionType 读取 / 保存", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(unopenedPrefabAsset || ctrl.interactionType == null))
                {
                    if (GUILayout.Button("读取 InteractionType 到模板", GUILayout.Height(24)))
                    {
                        if (Application.isPlaying)
                            ctrl.LoadInteractionType(ctrl.interactionType);
                        else
                            L0InteractionTypeExporter.ApplyToControllerInEditor(ctrl, ctrl.interactionType);
                    }
                }

                using (new EditorGUI.DisabledScope(Application.isPlaying || ctrl.interactionType == null))
                {
                    if (GUILayout.Button("覆盖保存到当前资产", GUILayout.Height(24)))
                    {
                        string existingPath = AssetDatabase.GetAssetPath(ctrl.interactionType);
                        if (!string.IsNullOrEmpty(existingPath))
                        {
                            var saved = L0InteractionTypeExporter.ExportFromController(ctrl, existingPath);
                            if (saved != null) EditorGUIUtility.PingObject(saved);
                        }
                    }
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("添加模块", EditorStyles.boldLabel);
            bool canAddModule = !Application.isPlaying && !unopenedPrefabAsset && ctrl.contentRoot != null;
            using (new EditorGUI.DisabledScope(!canAddModule))
            {
                var picked = (GameObject)EditorGUILayout.ObjectField("Module Prefab", _modulePrefabPicker, typeof(GameObject), false);
                if (picked != _modulePrefabPicker)
                    _modulePrefabPicker = IsValidModulePrefabRoot(picked) ? picked : null;

                using (new EditorGUI.DisabledScope(_modulePrefabPicker == null))
                {
                    if (GUILayout.Button("添加模块到内容区", GUILayout.Height(22)))
                        AddModulePrefab(ctrl, _modulePrefabPicker);
                }
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("布局编辑", EditorStyles.boldLabel);
            bool canEditLayout = !Application.isPlaying && !unopenedPrefabAsset && ctrl.contentRoot != null;
            using (new EditorGUI.DisabledScope(!canEditLayout))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    Color oldColor = GUI.backgroundColor;
                    if (_editingLayout) GUI.backgroundColor = new Color(0.35f, 0.95f, 0.9f, 1f);
                    string editLabel = _editingLayout ? "完成 Edit Layout" : "Edit Layout";
                    if (GUILayout.Button(editLabel, GUILayout.Height(24)))
                    {
                        if (!_editingLayout)
                        {
                            RecordFullLayoutUndo(ctrl, true);
                            ctrl.SetCustomLayoutEnabled(true);
                            _editingLayout = true;
                            Tools.current = Tool.Rect;
                        }
                        else
                        {
                            Undo.RecordObject(ctrl, "Finish L0 Popup Layout Edit");
                            ctrl.CaptureCustomTemplateLayout();
                            _editingLayout = false;
                        }
                        MarkDirtyAndRecord(ctrl);
                        if (ctrl.contentLayout != null) MarkDirtyAndRecord(ctrl.contentLayout);
                        SceneView.RepaintAll();
                    }
                    GUI.backgroundColor = oldColor;

                    using (new EditorGUI.DisabledScope(ctrl.config == null || !ctrl.config.useCustomLayout))
                    {
                        if (GUILayout.Button("恢复自动竖排", GUILayout.Height(24)))
                        {
                            RecordFullLayoutUndo(ctrl, true);
                            _editingLayout = false;
                            ctrl.SetCustomLayoutEnabled(false);
                            MarkDirtyAndRecord(ctrl);
                            if (ctrl.contentLayout != null) MarkDirtyAndRecord(ctrl.contentLayout);
                            if (ctrl.panelRoot != null) MarkDirtyAndRecord(ctrl.panelRoot);
                            if (ctrl.contentRoot != null) MarkDirtyAndRecord(ctrl.contentRoot);
                            SceneView.RepaintAll();
                        }
                    }
                }
            }

            EditorGUILayout.Space(8);
            string passState = ctrl.config.enablePassCondition ? "启用" : "关闭";
            if (Application.isPlaying && ctrl.SpawnedModules != null)
            {
                var states = new System.Text.StringBuilder();
                for (int i = 0; i < ctrl.SpawnedModules.Count; i++)
                {
                    var mod = ctrl.SpawnedModules[i];
                    if (mod == null) continue;
                    if (states.Length > 0) states.Append(" / ");
                    states.Append(mod.name).Append(mod.IsPassed ? ":✓" : ":—");
                }
                passState += " | " + states;
            }
            int childModuleCount = 0;
            if (ctrl.contentRoot != null)
            {
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                    if (ctrl.contentRoot.GetChild(i).GetComponent<L0PopupModuleBase>() != null)
                        childModuleCount++;
            }
            EditorGUILayout.HelpBox(
                $"子模块数: {childModuleCount} | 通过条件: {passState} | 入场动画: {(ctrl.config.enableEnterAnimation ? "启用" : "关闭")}",
                MessageType.Info);

            if (GUILayout.Button("按子 UI 大小适配模板布局", GUILayout.Height(24)))
            {
                if (ctrl.panelRoot != null) Undo.RecordObject(ctrl.panelRoot, "Fit L0 Popup Template Layout");
                if (ctrl.contentRoot != null) Undo.RecordObject(ctrl.contentRoot, "Fit L0 Popup Template Layout");
                if (ctrl.contentLayout != null) Undo.RecordObject(ctrl.contentLayout, "Fit L0 Popup Template Layout");
                Undo.RecordObject(ctrl, "Fit L0 Popup Template Layout");
                ctrl.RebuildAdaptiveLayout();
                EditorUtility.SetDirty(ctrl.gameObject);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("一键生成组件数据", GUILayout.Height(28)))
            {
                string path = EditorUtility.SaveFilePanelInProject(
                    "生成 L0InteractionType",
                    ctrl.gameObject.name,
                    "asset",
                    "选择 L0InteractionType 资产保存位置",
                    L0InteractionTypeExporter.DefaultDir);
                if (!string.IsNullOrEmpty(path))
                {
                    var asset = L0InteractionTypeExporter.ExportFromController(ctrl, path);
                    if (asset != null)
                    {
                        Selection.activeObject = asset;
                        EditorGUIUtility.PingObject(asset);
                    }
                }
            }
        }

        private void OnSceneGUI()
        {
            var ctrl = (L0PopupTemplateController)target;
            if (!_editingLayout || Application.isPlaying || ctrl == null || ctrl.contentRoot == null) return;

            DrawRectOutline(ctrl.contentRoot, new Color(0.25f, 0.95f, 1f, 0.95f));
            Handles.Label(ctrl.contentRoot.TransformPoint(ctrl.contentRoot.rect.center), "ContentRoot");

            Handles.color = new Color(1f, 0.78f, 0.18f, 0.95f);
            for (int i = 0; i < ctrl.contentRoot.childCount; i++)
            {
                var childRt = ctrl.contentRoot.GetChild(i) as RectTransform;
                if (childRt == null || !childRt.gameObject.activeSelf) continue;

                DrawRectOutline(childRt, new Color(1f, 0.78f, 0.18f, 0.9f));
                Vector3 center = childRt.TransformPoint(childRt.rect.center);
                Handles.Label(center, childRt.name);

                EditorGUI.BeginChangeCheck();
                float size = HandleUtility.GetHandleSize(center) * 0.11f;
                Vector3 nextPosition = Handles.FreeMoveHandle(center, size, Vector3.zero, Handles.CircleHandleCap);
                if (!EditorGUI.EndChangeCheck()) continue;

                Undo.RecordObject(childRt, "Move L0 Popup Module");
                Vector3 localDelta = ctrl.contentRoot.InverseTransformPoint(nextPosition) - ctrl.contentRoot.InverseTransformPoint(center);
                localDelta.z = 0f;
                childRt.localPosition += localDelta;
                ctrl.CaptureCustomTemplateLayout();
                MarkDirtyAndRecord(childRt);
                MarkDirtyAndRecord(ctrl);
            }

            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(12f, 12f, 430f, 34f), GUI.skin.box);
            GUILayout.Label("Edit Layout 模式：可直接拖动各模组手柄，或选中子模组调整位置/大小/缩放", EditorStyles.miniLabel);
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private static void DrawRectOutline(RectTransform rt, Color color)
        {
            if (rt == null) return;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Handles.color = color;
            for (int i = 0; i < 4; i++)
                Handles.DrawLine(corners[i], corners[(i + 1) % 4]);
        }

        private static void RecordFullLayoutUndo(L0PopupTemplateController ctrl, bool includeChildren)
        {
            if (ctrl == null) return;
            Undo.RecordObject(ctrl, "Edit L0 Popup Layout");
            if (ctrl.panelRoot != null) Undo.RecordObject(ctrl.panelRoot, "Edit L0 Popup Layout");
            if (ctrl.contentRoot != null) Undo.RecordObject(ctrl.contentRoot, "Edit L0 Popup Layout");
            if (ctrl.contentLayout != null) Undo.RecordObject(ctrl.contentLayout, "Edit L0 Popup Layout");
            if (!includeChildren || ctrl.contentRoot == null) return;
            for (int i = 0; i < ctrl.contentRoot.childCount; i++)
            {
                if (ctrl.contentRoot.GetChild(i) is RectTransform childRt)
                    Undo.RecordObject(childRt, "Edit L0 Popup Layout");
            }
        }

        private static void MarkDirtyAndRecord(Object obj)
        {
            if (obj == null) return;
            EditorUtility.SetDirty(obj);
            if (PrefabUtility.IsPartOfPrefabInstance(obj))
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }

        private bool IsValidModulePrefabRoot(GameObject prefab)
        {
            return prefab != null &&
                   EditorUtility.IsPersistent(prefab) &&
                   PrefabUtility.IsPartOfPrefabAsset(prefab) &&
                   prefab.transform.parent == null &&
                   prefab.GetComponent<L0PopupModuleBase>() != null;
        }

        private void AddModulePrefab(L0PopupTemplateController ctrl, GameObject prefab)
        {
            if (ctrl == null || ctrl.contentRoot == null || !IsValidModulePrefabRoot(prefab)) return;
            var instance = PrefabUtility.InstantiatePrefab(prefab, ctrl.contentRoot) as GameObject;
            if (instance == null) return;
            Undo.RegisterCreatedObjectUndo(instance, "Add L0 Popup Module");
            var module = instance.GetComponent<L0PopupModuleBase>();
            var audioController = instance.GetComponent<L0PopupAudioControllerModule>();
            bool customLayout = ctrl.config != null && ctrl.config.useCustomLayout;
            if (customLayout && instance.transform is RectTransform instanceRt)
                instanceRt.anchoredPosition = Vector2.zero;

            bool contributes = !(module is L0PopupControllerModuleBase controllerModule) || controllerModule.ContributesToLayout;
            var layoutElement = instance.GetComponent<LayoutElement>();
            if (!customLayout && ((module != null && contributes && (layoutElement == null || !layoutElement.ignoreLayout)) || audioController != null))
                ctrl.RebuildAdaptiveLayout();
            if (audioController != null)
                audioController.AlignToAboveViewImage();
            Selection.activeGameObject = instance;
            _modulePrefabPicker = null;
            if (PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null)
            {
                var scene = ctrl.gameObject.scene;
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.MarkSceneDirty(scene);
            }
        }
    }
}
