using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    [CustomEditor(typeof(L0PopupTemplateController))]
    public class L0PopupTemplateControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var ctrl = (L0PopupTemplateController)target;
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
                ctrl.ScheduleLayoutRefresh();

            EditorGUILayout.Space(8);
            var sz = ctrl.ComputedPanelSize;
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
            EditorGUILayout.HelpBox(
                $"当前模块数: {(ctrl.modules != null ? ctrl.modules.Count : 0)} | 自适应面板尺寸: {sz.x:0} × {sz.y:0} | 通过条件: {passState} | 入场动画: {(ctrl.config.enableEnterAnimation ? "启用" : "关闭")}",
                MessageType.Info);

            if (GUILayout.Button("立即同步模块并刷新布局", GUILayout.Height(28)))
            {
                Undo.RegisterFullObjectHierarchyUndo(ctrl.gameObject, "Sync L0 Popup Template");
                ctrl.SyncModulesAndLayout();
                EditorUtility.SetDirty(ctrl);
            }
        }
    }
}
