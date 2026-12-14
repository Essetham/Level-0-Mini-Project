using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    [CustomEditor(typeof(L0PopupTemplateController))]
    public class L0PopupTemplateControllerEditor : UnityEditor.Editor
    {
        private bool _editingLayout;
        private ReorderableList _modulesList;
        private readonly List<Transform> _moduleEntries = new List<Transform>();
        private int _objectPickerControlId = -1;

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Repaint;
            EditorApplication.hierarchyChanged += Repaint;
        }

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
            DrawModulesList(ctrl, unopenedPrefabAsset);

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
                            FitAndCapture(ctrl);
                        }
                        else
                        {
                            RecordFullLayoutUndo(ctrl, true);
                            FitAndCapture(ctrl);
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
                RecordChildrenUndo(ctrl);
                if (ctrl.config != null && ctrl.config.useCustomLayout)
                {
                    FitAndCapture(ctrl);
                }
                else
                    ctrl.RebuildAdaptiveLayout();
                EditorUtility.SetDirty(ctrl.gameObject);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button("一键生成组件数据", GUILayout.Height(28)))
            {
                string path = EditorUtility.SaveFilePanelInProject(
                    "生成 L0InteractionType",
                    L0InteractionTypeExporter.ComponentFileName(ctrl.gameObject.name),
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


        // ===== Modules ReorderableList =====

        private void SyncModuleEntries(L0PopupTemplateController ctrl)
        {
            Transform previouslySelected = null;
            if (_modulesList != null && _modulesList.index >= 0 && _modulesList.index < _moduleEntries.Count)
                previouslySelected = _moduleEntries[_modulesList.index];
            _moduleEntries.Clear();
            if (ctrl != null && ctrl.contentRoot != null)
            {
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                {
                    var child = ctrl.contentRoot.GetChild(i);
                    if (child != null && child.GetComponent<L0PopupModuleBase>() != null)
                        _moduleEntries.Add(child);
                }
            }
            if (_modulesList != null)
            {
                int restored = previouslySelected != null ? _moduleEntries.IndexOf(previouslySelected) : -1;
                _modulesList.index = restored >= 0 ? restored : Mathf.Clamp(_modulesList.index, -1, _moduleEntries.Count - 1);
            }
        }

        // inherited-lock applies only in a scene prefab-INSTANCE context: the contentRoot
        // itself belongs to an enclosing prefab instance and the module was inherited rather
        // than added as an override. Prefab Mode/asset contents and plain scene objects are
        // always fully editable, including nested-prefab module roots.
        private static bool IsLockedInheritedChild(L0PopupTemplateController ctrl, Transform t)
        {
            if (t == null || ctrl == null || ctrl.contentRoot == null) return false;
            if (!PrefabUtility.IsPartOfPrefabInstance(ctrl.contentRoot.gameObject)) return false;
            if (!PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) return false;
            return !PrefabUtility.IsAddedGameObjectOverride(t.gameObject);
        }

        private void EnsureModulesList(L0PopupTemplateController ctrl)
        {
            if (_modulesList != null) return;
            _modulesList = new ReorderableList(_moduleEntries, typeof(Transform), true, true, true, true);
            _modulesList.drawHeaderCallback = rect =>
            {
                EditorGUI.LabelField(rect, $"Modules ({_moduleEntries.Count})", EditorStyles.boldLabel);
            };
            _modulesList.drawElementCallback = (rect, index, active, focused) =>
            {
                if (index < 0 || index >= _moduleEntries.Count) return;
                var t = _moduleEntries[index];
                string label = t != null ? t.name : "(missing)";
                EditorGUI.LabelField(new Rect(rect.x, rect.y + 1f, rect.width - 62f, EditorGUIUtility.singleLineHeight), label);
                if (GUI.Button(new Rect(rect.xMax - 58f, rect.y + 1f, 36f, EditorGUIUtility.singleLineHeight), "Ping", EditorStyles.miniButton) && t != null)
                    EditorGUIUtility.PingObject(t.gameObject);
                EditorGUI.LabelField(new Rect(rect.xMax - 20f, rect.y + 1f, 20f, EditorGUIUtility.singleLineHeight), index.ToString(), EditorStyles.miniLabel);
            };
            _modulesList.onAddDropdownCallback = (rect, list) => ShowAddModuleMenu(ctrl, rect);
            _modulesList.onRemoveCallback = list =>
            {
                int idx = list.index;
                if (idx < 0 || idx >= _moduleEntries.Count) return;
                var t = _moduleEntries[idx];
                if (t == null) return;
                RemoveModule(ctrl, t);
            };
            _modulesList.onReorderCallbackWithDetails = (list, oldIndex, newIndex) =>
            {
                ApplyModuleOrder(ctrl);
            };
        }

        private void DrawModulesList(L0PopupTemplateController ctrl, bool unopenedPrefabAsset)
        {
            SyncModuleEntries(ctrl);
            EnsureModulesList(ctrl);
            bool canEdit = !Application.isPlaying && !unopenedPrefabAsset && ctrl.contentRoot != null;

            bool anyLockedInherited = false;
            for (int i = 0; i < _moduleEntries.Count; i++)
                if (IsLockedInheritedChild(ctrl, _moduleEntries[i])) anyLockedInherited = true;
            bool anyLockedInheritedNonModule = false;
            if (canEdit && ctrl.contentRoot != null)
            {
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                {
                    var child = ctrl.contentRoot.GetChild(i);
                    if (child.GetComponent<L0PopupModuleBase>() == null && IsLockedInheritedChild(ctrl, child))
                        anyLockedInheritedNonModule = true;
                }
            }
            // reordering may transiently move non-module siblings past module slots; locked
            // inherited ones cannot be moved at all, so the permutation could fail midway
            bool reorderLocked = anyLockedInherited || anyLockedInheritedNonModule;
            _modulesList.draggable = canEdit && !reorderLocked;
            _modulesList.displayAdd = canEdit;
            bool removeAllowed = canEdit;
            if (canEdit && _modulesList.index >= 0 && _modulesList.index < _moduleEntries.Count
                && IsLockedInheritedChild(ctrl, _moduleEntries[_modulesList.index]))
                removeAllowed = false;
            _modulesList.displayRemove = removeAllowed;

            using (new EditorGUI.DisabledScope(!canEdit))
            {
                _modulesList.DoLayoutList();
            }
            if (anyLockedInherited || anyLockedInheritedNonModule)
                EditorGUILayout.HelpBox("包含继承自 Prefab 的模组/子对象：实例内不可重排或删除继承子对象（重排可能需要临时经过继承的非模组子对象索引）；新增的模组可正常添加/删除。调整整体顺序请打开源 Prefab（Prefab Mode）编辑。", MessageType.Warning);
            if (Application.isPlaying)
                EditorGUILayout.HelpBox("播放模式中结构编辑不可用。", MessageType.None);

            if (_objectPickerControlId != -1 && Event.current != null && Event.current.commandName == "ObjectSelectorClosed"
                && EditorGUIUtility.GetObjectPickerControlID() == _objectPickerControlId)
            {
                var picked = EditorGUIUtility.GetObjectPickerObject() as GameObject;
                _objectPickerControlId = -1;
                if (canEdit && IsValidModulePrefabRoot(picked))
                    AddModulePrefab(ctrl, picked);
                else if (picked != null)
                    Debug.LogWarning("[L0Popup] 选择的不是有效的模块 Prefab 根（需要根上带 L0PopupModuleBase）。");
                Repaint();
            }
        }

        private void ShowAddModuleMenu(L0PopupTemplateController ctrl, Rect footerRect)
        {
            var menu = new GenericMenu();
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { L0WordCardAssetBuilder.ModularPrefabDir });
            var valid = new List<System.Tuple<string, GameObject>>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (IsValidModulePrefabRoot(go))
                    valid.Add(System.Tuple.Create(go.name, go));
            }
            valid.Sort((a, b) => string.CompareOrdinal(a.Item1, b.Item1));
            foreach (var entry in valid)
            {
                var captured = entry.Item2;
                menu.AddItem(new GUIContent(entry.Item1), false, () =>
                {
                    if (!Application.isPlaying) AddModulePrefab(ctrl, captured);
                });
            }
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("选择其他 Prefab..."), false, () =>
            {
                _objectPickerControlId = EditorGUIUtility.GetControlID(FocusType.Passive) + 100;
                EditorGUIUtility.ShowObjectPicker<GameObject>(null, false, "", _objectPickerControlId);
            });
            menu.DropDown(footerRect);
        }

        private void RemoveModule(L0PopupTemplateController ctrl, Transform moduleTransform)
        {
            if (Application.isPlaying || ctrl == null || moduleTransform == null || ctrl.contentRoot == null) return;
            if (moduleTransform.parent != ctrl.contentRoot || moduleTransform.GetComponent<L0PopupModuleBase>() == null) return;
            if (IsLockedInheritedChild(ctrl, moduleTransform)) return;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Remove L0 Popup Module");
            int group = Undo.GetCurrentGroup();
            RecordLayoutParticipantsUndo(ctrl);
            Undo.DestroyObjectImmediate(moduleTransform.gameObject);
            AfterStructuralChange(ctrl, true);
            Undo.CollapseUndoOperations(group);
        }

        // deterministic placement: build the full desired child arrangement (non-modules keep
        // absolute slots, modules fill module slots in backing-list order), then move only the
        // intended child into each position left-to-right; positions already fixed are never
        // disturbed, so non-modules are guaranteed their original absolute indices in the end.
        private void ApplyModuleOrder(L0PopupTemplateController ctrl)
        {
            if (Application.isPlaying || ctrl.contentRoot == null) return;
            for (int i = 0; i < _moduleEntries.Count; i++)
                if (IsLockedInheritedChild(ctrl, _moduleEntries[i])) return;
            for (int i = 0; i < ctrl.contentRoot.childCount; i++)
            {
                var child = ctrl.contentRoot.GetChild(i);
                if (child.GetComponent<L0PopupModuleBase>() == null && IsLockedInheritedChild(ctrl, child))
                    return;
            }

            var desired = new Transform[ctrl.contentRoot.childCount];
            var moduleSlots = new List<int>();
            for (int i = 0; i < ctrl.contentRoot.childCount; i++)
            {
                var child = ctrl.contentRoot.GetChild(i);
                if (child.GetComponent<L0PopupModuleBase>() != null)
                    moduleSlots.Add(i);
                else
                    desired[i] = child;
            }
            if (moduleSlots.Count != _moduleEntries.Count) return;
            for (int k = 0; k < moduleSlots.Count; k++)
                desired[moduleSlots[k]] = _moduleEntries[k];
            for (int i = 0; i < desired.Length; i++)
                if (desired[i] == null) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Reorder L0 Popup Modules");
            int group = Undo.GetCurrentGroup();
            RecordLayoutParticipantsUndo(ctrl);
            // deterministic prefix placement: positions 0..i-1 already match desired and the
            // permutation guarantees desired[i] is never inside that fixed prefix, so moving it
            // to index i only ever disturbs the unfixed suffix; non-modules keep absolute slots
            int total = ctrl.contentRoot.childCount;
            for (int i = 0; i < total; i++)
            {
                if (desired[i].GetSiblingIndex() != i)
                    Undo.SetSiblingIndex(desired[i], i, "Reorder L0 Popup Modules");
            }
            AfterStructuralChange(ctrl, false);
            Undo.CollapseUndoOperations(group);
        }

        private void RecordLayoutParticipantsUndo(L0PopupTemplateController ctrl)
        {
            Undo.RecordObject(ctrl, "L0 Module Structure Change");
            if (ctrl.panelRoot != null) Undo.RecordObject(ctrl.panelRoot, "L0 Module Structure Change");
            if (ctrl.bodyBg != null) Undo.RecordObject(ctrl.bodyBg, "L0 Module Structure Change");
            if (ctrl.headerRoot != null) Undo.RecordObject(ctrl.headerRoot, "L0 Module Structure Change");
            if (ctrl.waveEdge != null) Undo.RecordObject(ctrl.waveEdge, "L0 Module Structure Change");
            if (ctrl.contentRoot != null) Undo.RecordObject(ctrl.contentRoot, "L0 Module Structure Change");
            if (ctrl.contentLayout != null) Undo.RecordObject(ctrl.contentLayout, "L0 Module Structure Change");
            if (ctrl.contentRoot != null)
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                    Undo.RecordObject(ctrl.contentRoot.GetChild(i), "L0 Module Structure Change");
        }

        // shared post-op: layout refresh + audio controller re-anchor, same undo group
        private void AfterStructuralChange(L0PopupTemplateController ctrl, bool fitForCustom)
        {
            SyncModuleEntries(ctrl);
            bool customLayout = ctrl.config != null && ctrl.config.useCustomLayout;
            if (!customLayout)
                ctrl.RebuildAdaptiveLayout();
            else if (fitForCustom)
                FitAndCapture(ctrl);
            if (ctrl.contentRoot != null)
            {
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                {
                    var am = ctrl.contentRoot.GetChild(i).GetComponent<L0PopupAudioControllerModule>();
                    if (am == null) continue;
                    Undo.RecordObject(am.transform, "L0 Module Structure Change");
                    am.AlignToAboveViewImage();
                    MarkDirtyAndRecord(am.transform);
                    var le = am.GetComponent<LayoutElement>();
                    if (le != null) MarkDirtyAndRecord(le);
                }
                MarkDirtyAndRecord(ctrl.contentRoot);
            }
            if (ctrl.panelRoot != null) MarkDirtyAndRecord(ctrl.panelRoot);
            if (ctrl.bodyBg != null) MarkDirtyAndRecord(ctrl.bodyBg);
            if (ctrl.headerRoot != null) MarkDirtyAndRecord(ctrl.headerRoot);
            if (ctrl.waveEdge != null) MarkDirtyAndRecord(ctrl.waveEdge);
            if (ctrl.contentLayout != null) MarkDirtyAndRecord(ctrl.contentLayout);
            MarkDirtyAndRecord(ctrl);
            if (PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null)
            {
                var scene = ctrl.gameObject.scene;
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.MarkSceneDirty(scene);
            }
            SceneView.RepaintAll();
            Repaint();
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

                // stable order per event: every handle is always drawn; at most one reports
                // a change, which is collected and applied after all handles execute
                Vector3 moveDelta = Vector3.zero;
                int resizeCorner = -1;
                Vector3 resizeDelta = Vector3.zero;

                EditorGUI.BeginChangeCheck();
                float size = HandleUtility.GetHandleSize(center) * 0.11f;
                Vector3 nextPosition = Handles.FreeMoveHandle(center, size, Vector3.zero, Handles.CircleHandleCap);
                if (EditorGUI.EndChangeCheck())
                    moveDelta = nextPosition - center;

                // 4 square corner resize handles: drag resizes, opposite world corner pinned
                var corners = new Vector3[4];
                childRt.GetWorldCorners(corners);
                for (int ci = 0; ci < 4; ci++)
                {
                    EditorGUI.BeginChangeCheck();
                    float cs = HandleUtility.GetHandleSize(corners[ci]) * 0.09f;
                    Vector3 nextCorner = Handles.FreeMoveHandle(corners[ci], cs, Vector3.zero, Handles.RectangleHandleCap);
                    if (EditorGUI.EndChangeCheck() && resizeCorner < 0)
                    {
                        resizeCorner = ci;
                        resizeDelta = nextCorner - corners[ci];
                    }
                }

                if (moveDelta == Vector3.zero && resizeCorner < 0) continue;

                // one Undo gesture per drag: record everything the fit can touch, collapse own group
                BeginGestureUndo(ctrl, childRt);
                bool mutated = false;
                if (resizeCorner >= 0)
                    mutated = L0PopupCustomLayoutEditor.ResizeChildWithPinnedCorner(childRt, resizeCorner, resizeDelta);
                else
                {
                    Vector3 localDelta = ctrl.contentRoot.InverseTransformPoint(center + moveDelta) - ctrl.contentRoot.InverseTransformPoint(center);
                    localDelta.z = 0f;
                    childRt.localPosition += localDelta;
                    mutated = true;
                }
                if (!mutated) continue;
                FitAndCapture(ctrl, childRt);
            }

            if (Event.current != null && (Event.current.rawType == EventType.MouseUp || Event.current.rawType == EventType.Ignore))
                CollapseGestureUndo();

            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(12f, 12f, 430f, 34f), GUI.skin.box);
            GUILayout.Label("Edit Layout：圆点拖动移动模组，四角方块拖拽调整大小（对角固定），面板/内容自动适配", EditorStyles.miniLabel);
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private int _gestureHotControl;
        private int _gestureGroup = -1;

        private void BeginGestureUndo(L0PopupTemplateController ctrl, RectTransform childRt)
        {
            // one complete-object snapshot of everything fit can touch, taken once per drag
            // gesture immediately before the first actual delta; own undo group, collapsed on MouseUp
            if (GUIUtility.hotControl != 0 && GUIUtility.hotControl == _gestureHotControl) return;
            _gestureHotControl = GUIUtility.hotControl;
            var objs = new System.Collections.Generic.List<UnityEngine.Object> { ctrl, childRt };
            if (ctrl.panelRoot != null) objs.Add(ctrl.panelRoot);
            if (ctrl.contentRoot != null) objs.Add(ctrl.contentRoot);
            if (ctrl.contentRoot != null)
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                    if (ctrl.contentRoot.GetChild(i) is RectTransform other && other != childRt)
                        objs.Add(other);
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Edit L0 Popup Module Layout");
            _gestureGroup = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(objs.ToArray(), "Edit L0 Popup Module Layout");
        }

        // centralized fit+capture: capture always, dirty-mark collaborators only on real change
        private void FitAndCapture(L0PopupTemplateController ctrl, RectTransform draggedChild = null)
        {
            bool changed = L0PopupCustomLayoutEditor.FitToChildren(ctrl);
            ctrl.CaptureCustomTemplateLayout();
            MarkDirtyAndRecord(ctrl);
            if (!changed && draggedChild == null) return;
            if (changed)
            {
                if (ctrl.panelRoot != null) MarkDirtyAndRecord(ctrl.panelRoot);
                if (ctrl.contentRoot != null) MarkDirtyAndRecord(ctrl.contentRoot);
                if (ctrl.contentRoot != null)
                    for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                        if (ctrl.contentRoot.GetChild(i) is RectTransform ch)
                            MarkDirtyAndRecord(ch);
            }
            if (draggedChild != null) MarkDirtyAndRecord(draggedChild);
        }

        private void OnDisable()
        {
            CollapseGestureUndo();
            Undo.undoRedoPerformed -= Repaint;
            EditorApplication.hierarchyChanged -= Repaint;
        }

        private void CollapseGestureUndo()
        {
            if (_gestureGroup >= 0)
            {
                Undo.CollapseUndoOperations(_gestureGroup);
                _gestureGroup = -1;
            }
            _gestureHotControl = 0;
        }

        private void RecordChildrenUndo(L0PopupTemplateController ctrl)
        {
            if (ctrl.contentRoot == null) return;
            for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                if (ctrl.contentRoot.GetChild(i) is RectTransform childRt)
                    Undo.RecordObject(childRt, "Fit L0 Popup Template Layout");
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
            if (Application.isPlaying || ctrl == null || ctrl.contentRoot == null) return;
            if (!IsValidModulePrefabRoot(prefab)) return;
            bool unopenedAsset = PrefabUtility.IsPartOfPrefabAsset(ctrl.gameObject) &&
                PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null;
            if (unopenedAsset) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add L0 Popup Module");
            int group = Undo.GetCurrentGroup();

            var instance = PrefabUtility.InstantiatePrefab(prefab, ctrl.contentRoot) as GameObject;
            if (instance == null) return;
            Undo.RegisterCreatedObjectUndo(instance, "Add L0 Popup Module");

            // record layout participants AFTER creation: RegisterCreatedObjectUndo flushes
            // prior RecordObject state, so anything the layout pass may mutate is recorded now
            RecordLayoutParticipantsUndo(ctrl);

            bool customLayout = ctrl.config != null && ctrl.config.useCustomLayout;
            if (customLayout && instance.transform is RectTransform instanceRt)
                instanceRt.anchoredPosition = Vector2.zero;

            AfterStructuralChange(ctrl, customLayout);

            // select the new row inside the list only; never steal global selection
            SyncModuleEntries(ctrl);
            int newIndex = _moduleEntries.IndexOf(instance.transform);
            if (newIndex >= 0 && _modulesList != null) _modulesList.index = newIndex;
            Undo.CollapseUndoOperations(group);
        }
    }
}
