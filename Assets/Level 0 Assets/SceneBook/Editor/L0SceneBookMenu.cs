using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace L0Demo.SceneBook.Editor
{
    public static class L0SceneBookMenu
    {
        private const string Root = "Assets/Level 0 Assets/SceneBook/";

        [MenuItem("Tools/Level 0/Scene Book/Open Demo")]
        private static void OpenDemo()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Root + "Scenes/L0SceneBookDemo.unity");
        }

        [MenuItem("Tools/Level 0/Scene Book/Create Page")]
        private static void CreatePage()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/L0ScenePage.prefab");
            if (prefab == null)
            {
                Debug.LogError("[SceneBook] Page prefab not found.");
                return;
            }
            var selectedCamera = Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponent<Camera>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Create Scene Book Page");
            if (selectedCamera != null)
            {
                var page = instance.GetComponent<L0ScenePage>();
                var serialized = new SerializedObject(page);
                serialized.FindProperty("sourceCamera").objectReferenceValue = selectedCamera;
                serialized.ApplyModifiedProperties();
            }
            Selection.activeGameObject = instance;
        }
    }
}
