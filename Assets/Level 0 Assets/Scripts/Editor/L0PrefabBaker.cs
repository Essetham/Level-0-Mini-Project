using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace L0Demo.Editor
{
    [InitializeOnLoad]
    public static class L0PrefabBaker
    {
        private const string ScenePath = "Assets/Level 0 Assets/Scenes/L0Demo.unity";
        private const string PrefabDirectory = "Assets/Level 0 Assets/Prefabs/Screens/";
        private const string StageSessionKey = "L0.RebakePrefabs.Stage";
        private static double _enteredPlayAt = -1d;
        private static int _enteredPlayFrame;
        private static bool _bookPreparationDone;

        static L0PrefabBaker()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Tools/Level 0/4. Rebake Screen Prefabs (overwrites layouts)", false, 5)]
        public static void RebakeScreenPrefabs()
        {
            if (!CanBeginRebake()) return;
            if (!EditorUtility.DisplayDialog(
                    "Rebake Screen Prefabs",
                    "This overwrites the six screen prefabs and the scene's editable layout instances. Continue?",
                    "Continue",
                    "Cancel"))
                return;
            RebakeNoConfirm();
        }

        [MenuItem("Tools/Level 0/Advanced/Rebake Screen Prefabs (no confirm)", false, 100)]
        public static void RebakeScreenPrefabsNoConfirm() => RebakeNoConfirm();

        public static void RebakeNoConfirm()
        {
            if (!CanBeginRebake()) return;
            SessionState.SetBool(L0SaveService.RebakeSessionKey, true);
            SessionState.SetInt(StageSessionKey, 1);
            _enteredPlayAt = -1d;
            EditorApplication.isPlaying = true;
        }

        private static bool CanBeginRebake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[L0] Rebake requires Edit Mode.");
                return false;
            }

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                Debug.LogError("[L0] Make L0Demo.unity the active scene before rebaking.");
                return false;
            }

            if (scene.isDirty)
            {
                Debug.LogError("[L0] Save or discard scene edits before rebaking.");
                return false;
            }

            return true;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || SessionState.GetInt(StageSessionKey, 0) != 1)
                return;
            if (_enteredPlayAt < 0d || L0DemoContext.Current == null)
                return;
            if (Time.frameCount - _enteredPlayFrame < 30 ||
                EditorApplication.timeSinceStartup - _enteredPlayAt < 1d)
                return;

            try
            {
                var context = L0DemoContext.Current;
                if (context.Router == null)
                    throw new InvalidOperationException("L0Demo screen router was not initialized.");

                if (!_bookPreparationDone)
                {
                    context.Router.Show(L0Screen.StarLibrary, true);
                    context.Router.Show(L0Screen.Album, true);
                    context.Router.Show(L0Screen.Book, true);
                    _bookPreparationDone = true;
                    _enteredPlayAt = EditorApplication.timeSinceStartup;
                    _enteredPlayFrame = Time.frameCount;
                    return;
                }

                foreach (var screen in context.Router.Screens)
                {
                    if (screen == null || screen.gameObject == null)
                        throw new InvalidOperationException("A screen was missing from the runtime router.");

                    GameObject clone = null;
                    try
                    {
                        clone = UnityEngine.Object.Instantiate(screen.gameObject);
                        clone.name = screen.gameObject.name;
                        clone.SetActive(true);

                        var rect = clone.GetComponent<RectTransform>();
                        if (rect == null)
                            throw new InvalidOperationException(screen.GetType().Name + " has no RectTransform.");
                        rect.anchorMin = Vector2.zero;
                        rect.anchorMax = Vector2.one;
                        rect.offsetMin = Vector2.zero;
                        rect.offsetMax = Vector2.zero;
                        rect.pivot = new Vector2(0.5f, 0.5f);
                        rect.localScale = Vector3.one;

                        var group = clone.GetComponent<CanvasGroup>();
                        if (group == null) group = clone.AddComponent<CanvasGroup>();
                        group.alpha = 1f;
                        group.interactable = false;
                        group.blocksRaycasts = false;

                        int missing = CountMissingScripts(clone);
                        var typeName = screen.GetType().Name;
                        Debug.Log($"[L0] rebake {typeName}: missing scripts={missing}");
                        var path = PrefabDirectory + typeName + ".prefab";
                        var prefab = PrefabUtility.SaveAsPrefabAsset(clone, path, out bool ok);
                        Debug.Log($"[L0] rebake {typeName}: saved={ok} path={path}");
                        if (!ok || prefab == null)
                            throw new InvalidOperationException("Could not save screen prefab: " + path);
                    }
                    finally
                    {
                        if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                    }
                }

                SessionState.SetInt(StageSessionKey, 2);
            }
            catch (Exception exception)
            {
                Debug.LogError("[L0] rebake failed: " + exception);
                SessionState.SetInt(StageSessionKey, 0);
                SessionState.SetBool(L0SaveService.RebakeSessionKey, false);
            }

            _enteredPlayAt = -1d;
            EditorApplication.isPlaying = false;
        }

        private static int CountMissingScripts(GameObject root)
        {
            int count = 0;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                var gameObject = child.gameObject;
                count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                foreach (var behaviour in gameObject.GetComponents<MonoBehaviour>())
                    if (behaviour != null && MonoScript.FromMonoBehaviour(behaviour) == null)
                        count++;
            }
            return count;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _bookPreparationDone = false;
                if (SessionState.GetInt(StageSessionKey, 0) == 1)
                {
                    _enteredPlayAt = EditorApplication.timeSinceStartup;
                    _enteredPlayFrame = Time.frameCount;
                }
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            int stage = SessionState.GetInt(StageSessionKey, 0);
            if (stage == 2)
            {
                ClearSession();
                EditorApplication.delayCall += ReplaceEditableLayouts;
            }
            else if (stage == 1)
            {
                ClearSession();
                Debug.LogWarning("[L0] rebake aborted");
            }
        }

        private static void ClearSession()
        {
            SessionState.SetBool(L0SaveService.RebakeSessionKey, false);
            SessionState.SetInt(StageSessionKey, 0);
            _enteredPlayAt = -1d;
        }

        private static void ReplaceEditableLayouts()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
            {
                Debug.LogError("[L0] Could not find active L0Demo.unity after rebaking.");
                return;
            }

            GameObject demo = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "L0Demo") { demo = root; break; }
            var screens = demo != null ? demo.transform.Find("L0 Canvas/Screens") : null;
            if (screens == null)
            {
                Debug.LogError("[L0] Could not find L0Demo/L0 Canvas/Screens after rebaking.");
                return;
            }

            foreach (var name in new[] { "Library", "Book", "StarLibrary", "Pouch", "Album", "Arcade" })
            {
                var child = screens.Find(name);
                if (child != null) Undo.DestroyObjectImmediate(child.gameObject);
            }

            if (L0SceneBuilder.AddEditableScreenLayoutsInternal(scene))
                Debug.Log("[L0] rebake complete: prefabs regenerated and scene layouts replaced");
        }
    }
}
