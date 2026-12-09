using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace L0Demo
{
    public class L0StorySceneHost : MonoBehaviour
    {
        private L0DemoContext _ctx;
        private GameObject _l0Canvas;
        private Camera _l0Camera;
        private AudioListener _l0Listener;
        private EventSystem _l0EventSystem;
        private Scene _l0Scene;
        private Scene _loadedScene;
        private GameObject _returnOverlay;
        private bool _loading;
        private bool _disabledL0Listener;

        public static L0StorySceneHost Current { get; private set; }

        public static bool IsStorySceneLoaded => Current != null && Current._loadedScene.IsValid() && Current._loadedScene.isLoaded;

        public static void ReturnToBook() => Current?.CloseStoryScene();

        public void Init(L0DemoContext ctx, GameObject l0Canvas, Camera l0Camera)
        {
            _ctx = ctx;
            _l0Canvas = l0Canvas;
            _l0Camera = l0Camera;
            _l0Listener = GetComponent<AudioListener>();
            _l0EventSystem = FindObjectOfType<EventSystem>();
            _l0Scene = gameObject.scene;
            Current = this;
        }

        private void OnDestroy()
        {
            if (_loadedScene.IsValid() && _loadedScene.isLoaded) StoryFullTest.StopAndCleanup();
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (!_loading && IsStorySceneLoaded && Input.GetKeyDown(KeyCode.Escape)) CloseStoryScene();
        }

        public void OpenStoryScene(L0StoryLessonConfig lesson)
        {
            if (lesson == null || !lesson.HasScene)
            {
                _ctx?.Say(_ctx.Text("No scene assigned for this story", "该绘本尚未配置跳转场景"));
                return;
            }
            if (_loading || IsStorySceneLoaded) return;
            StartCoroutine(LoadStoryRoutine(lesson));
        }

        public void CloseStoryScene()
        {
            if (_loading || !_loadedScene.IsValid()) return;
            StartCoroutine(UnloadStoryRoutine());
        }

        private IEnumerator LoadStoryRoutine(L0StoryLessonConfig lesson)
        {
            _loading = true;

            if (_l0Canvas != null) _l0Canvas.SetActive(false);
            if (_l0Camera != null) _l0Camera.enabled = false;
            _ctx?.Audio?.SetPaused(true);

            if (StoryFullTest.Available)
            {
                bool booting = StoryFullTest.EnsureFrameworkBooting();
                if (booting)
                {
                    float waitStart = Time.unscaledTime;
                    while (!StoryFullTest.IsFrameworkReady() && Time.unscaledTime - waitStart < 15f)
                        yield return null;
                }
                if (!booting || !StoryFullTest.IsFrameworkReady())
                {
                    string err = StoryFullTest.LastError;
                    Debug.LogWarning("[L0] story framework boot failed or timed out" + (string.IsNullOrEmpty(err) ? "" : ": " + err));
                    RestoreL0();
                    Fail("[L0] story framework is not ready", "Story framework is not ready", "剧情框架尚未就绪");
                    yield break;
                }
            }

            StoryFullTest.BeginDirectLoad();

            var before = new HashSet<int>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                before.Add(SceneManager.GetSceneAt(i).handle);

            AsyncOperation op;
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(lesson.scenePath))
            {
                if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(lesson.scenePath) == null)
                {
                    StoryFullTest.EndDirectLoad();
                    RestoreL0();
                    Fail("[L0] story scene asset is missing: " + lesson.scenePath, "Story scene file is missing", "该绘本场景文件缺失");
                    yield break;
                }
                op = EditorSceneManager.LoadSceneAsyncInPlayMode(lesson.scenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            }
            else
#endif
            {
                string target = !string.IsNullOrEmpty(lesson.scenePath) && Application.CanStreamedLevelBeLoaded(lesson.scenePath)
                    ? lesson.scenePath
                    : lesson.sceneName;
                if (string.IsNullOrEmpty(target) || !Application.CanStreamedLevelBeLoaded(target))
                {
                    StoryFullTest.EndDirectLoad();
                    RestoreL0();
                    Fail("[L0] story scene is not in build settings: " + (string.IsNullOrEmpty(lesson.sceneName) ? lesson.scenePath : lesson.sceneName), "Story scene is not in Build Settings", "该绘本场景未加入构建设置");
                    yield break;
                }
                op = SceneManager.LoadSceneAsync(target, LoadSceneMode.Additive);
            }
            if (op == null)
            {
                StoryFullTest.EndDirectLoad();
                RestoreL0();
                Fail("[L0] story scene could not start loading: " + lesson.label, "Story scene failed to load", "该绘本场景加载失败");
                yield break;
            }

            yield return op;

            StoryFullTest.EndDirectLoad();

            Scene loaded = default;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidate = SceneManager.GetSceneAt(i);
                if (before.Contains(candidate.handle) || !candidate.isLoaded) continue;
                loaded = candidate;
                break;
            }
            if (!loaded.IsValid() || !loaded.isLoaded)
            {
                RestoreL0();
                Fail("[L0] story scene failed to load: " + lesson.label, "Story scene failed to load", "该绘本场景加载失败");
                yield break;
            }

            _loadedScene = loaded;
            SceneManager.SetActiveScene(loaded);

            bool storyHasListener = false;
            foreach (var root in loaded.GetRootGameObjects())
                foreach (var listener in root.GetComponentsInChildren<AudioListener>(false))
                    if (listener.enabled) storyHasListener = true;
            if (storyHasListener && _l0Listener != null)
            {
                _l0Listener.enabled = false;
                _disabledL0Listener = true;
            }

            if (_l0EventSystem != null && _l0EventSystem.isActiveAndEnabled)
                foreach (var root in loaded.GetRootGameObjects())
                    foreach (var eventSystem in root.GetComponentsInChildren<EventSystem>(true))
                        if (eventSystem != _l0EventSystem) eventSystem.enabled = false;

            yield return null;

            if (StoryFullTest.Available && !StoryFullTest.StartFullTestInScene(loaded))
            {
                string err = StoryFullTest.LastError;
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[L0] " + err);
            }

            if (_ctx?.Config == null || _ctx.Config.ShowStoryReturnButton) BuildReturnOverlay();
            _loading = false;
        }

        private IEnumerator UnloadStoryRoutine()
        {
            _loading = true;
            StoryFullTest.StopAndCleanup();
            if (_returnOverlay != null) Destroy(_returnOverlay);
            _returnOverlay = null;

            var op = SceneManager.UnloadSceneAsync(_loadedScene);
            if (op != null) yield return op;

            _loadedScene = default;
            RestoreL0();
            _ctx?.Router?.Show(L0Screen.Book, true);
            _loading = false;
        }

        private void RestoreL0()
        {
            if (_l0Scene.IsValid() && _l0Scene.isLoaded) SceneManager.SetActiveScene(_l0Scene);
            if (_disabledL0Listener && _l0Listener != null) _l0Listener.enabled = true;
            _disabledL0Listener = false;
            if (_l0Camera != null) _l0Camera.enabled = true;
            if (_l0Canvas != null) _l0Canvas.SetActive(true);
            _ctx?.Audio?.SetPaused(false);
        }

        private void Fail(string log, string en, string zh)
        {
            Debug.LogWarning(log);
            _ctx?.Say(_ctx.Text(en, zh));
            _loading = false;
        }

        private void BuildReturnOverlay()
        {
            _returnOverlay = new GameObject("L0StoryReturnOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _returnOverlay.transform.SetParent(transform, false);
            var rt = (RectTransform)_returnOverlay.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var canvas = _returnOverlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = _returnOverlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;

            var back = L0UI.LBtn(rt, "Back", 30f, 23f, 47f, 47f, new Color(1f, 0.984f, 0.929f, 0.81f), 24, "ui.rounded.48", CloseStoryScene);
            L0UI.LSvg(back.transform, "Icon", 12f, 12f, 23f, 23f, L0Colors.Ink, "ui.icon.back", false, true);
        }

        /// <summary>
        /// 反射桥：L0Demo.Runtime 不直接引用热更程序集，通过反射调用 Vala.Timeline.L0StoryFullTestPlayer。
        /// </summary>
        private static class StoryFullTest
        {
            private static Type _type;
            private static bool _resolved;

            public static bool Available => Resolve() != null;

            private static Type Resolve()
            {
                if (_resolved) return _type;
                _resolved = true;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _type = assembly.GetType("Vala.Timeline.L0StoryFullTestPlayer");
                    if (_type != null) break;
                }
                return _type;
            }

            private static object Invoke(string method, params object[] args)
            {
                var type = Resolve();
                if (type == null) return null;
                try
                {
                    var flags = BindingFlags.Public | BindingFlags.Static;
                    var info = type.GetMethod(method, flags);
                    if (info == null) return null;
                    return info.Invoke(null, args);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[L0] L0StoryFullTestPlayer." + method + " reflection call failed: " + (e.InnerException ?? e).Message);
                    return null;
                }
            }

            public static bool IsFrameworkReady()
            {
                return Invoke("IsFrameworkReady") is true;
            }

            public static bool EnsureFrameworkBooting()
            {
                return Invoke("EnsureFrameworkBooting") is true;
            }

            public static void BeginDirectLoad()
            {
                Invoke("BeginDirectLoad");
            }

            public static void EndDirectLoad()
            {
                Invoke("EndDirectLoad");
            }

            public static bool StartFullTestInScene(Scene scene)
            {
                return Invoke("StartFullTestInScene", scene) is true;
            }

            public static void StopAndCleanup()
            {
                Invoke("StopAndCleanup");
            }

            public static string LastError
            {
                get
                {
                    var type = Resolve();
                    if (type == null) return null;
                    try
                    {
                        return type.GetProperty("LastError", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;
                    }
                    catch (Exception)
                    {
                        return null;
                    }
                }
            }
        }
    }
}
