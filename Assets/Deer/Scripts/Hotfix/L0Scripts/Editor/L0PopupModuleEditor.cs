using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    [CustomEditor(typeof(L0PopupModuleBase), true)]
    public class L0PopupModuleEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var mod = (L0PopupModuleBase)target;
            EditorGUILayout.HelpBox($"{mod.GetType().Name} | {mod.PreferredWidth:0} × {mod.PreferredHeight:0}", MessageType.Info);
            base.OnInspectorGUI();
        }
    }
}
