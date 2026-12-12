using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// build-trigger-1
namespace L0Demo
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(AudioListener))]
    public class L0DemoBootstrap : MonoBehaviour
    {
        public L0DemoConfig config;
        public bool startAtLibrary = true;
        public bool startAtArcade;
        public bool startAtBook;
        public int startGame;
        public int autoStartMode;
        public bool autoPlayGame;

        private L0DemoContext _ctx;
        private L0ScreenRouter _router;
        private Camera _camera;

        private void Awake()
        {
            Application.runInBackground = true;
            if (config == null) config = Resources.Load<L0DemoConfig>("L0DemoConfig");
            if (config == null)
            {
                Debug.LogError("[L0] L0DemoConfig is missing. Run Tools/Level 0/1. Setup Assets.");
                return;
            }

            config.EnsureStoryUnits();
            L0ArtMap.Active = config.artMap;
            L0VectorMap.Active = config.vectorMap;
            var state = L0SaveService.Load();

            _ctx = new L0DemoContext
            {
                Config = config,
                Art = config.artMap,
                VectorMap = config.vectorMap,
                State = state,
                Font = config.latinFont != null ? config.latinFont : TMP_Settings.defaultFontAsset
            };
            L0DemoContext.Current = _ctx;

            EnsureCamera();
            EnsureEventSystem();

            if (Application.isPlaying && L0SaveService.IsRebake)
            {
                var existingCanvas = transform.Find("L0 Canvas");
                if (existingCanvas != null) DestroyImmediate(existingCanvas.gameObject);
            }

            var canvas = CreateCanvas();
            _router = gameObject.GetOrAdd<L0ScreenRouter>();
            _ctx.Router = _router;
            _ctx.Audio = new L0AudioService(gameObject, config, state);
            _ctx.StoryHost = gameObject.GetOrAdd<L0StorySceneHost>();
            _ctx.StoryHost.Init(_ctx, canvas.gameObject, _camera);

            RectTransform screensRoot;
            L0UI.BeginBuild();
            try
            {
                screensRoot = L0UI.Full(canvas.transform, "Screens");
            }
            finally
            {
                L0UI.EndBuild();
            }
            AddScreen<L0LibraryScreen>(screensRoot, "Library");
            AddScreen<L0BookScreen>(screensRoot, "Book");
            AddScreen<L0StarLibraryScreen>(screensRoot, "StarLibrary");
            AddScreen<L0PouchScreen>(screensRoot, "Pouch");
            AddScreen<L0WordAlbumScreen>(screensRoot, "Album");
            AddScreen<L0ArcadeScreen>(screensRoot, "Arcade");

            L0UI.BeginBuild();
            try
            {
                _ctx.Toast = L0Toast.Create(canvas.transform, _ctx.Font);
            }
            finally
            {
                L0UI.EndBuild();
            }

            _ctx.Audio.Apply();
            _router.Show(startAtLibrary ? (L0Screen)state.screen : L0Screen.Library, true);
            if (startAtBook)
            {
                _router.Show(L0Screen.Book, true);
            }
            if (startAtArcade)
            {
                state.selectedGame = Mathf.Clamp(startGame, 0, 3);
                _router.Show(L0Screen.Arcade, true);
                if (autoStartMode > 0)
                {
                    var arcade = FindObjectOfType<L0ArcadeScreen>();
                    if (arcade != null)
                    {
                        arcade.DebugStart(autoStartMode == 2);
                    }
                }
            }
            L0SaveService.Save(state);
        }

        private void EnsureCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var go = new GameObject("L0 Camera");
                _camera = go.AddComponent<Camera>();
            }
            _camera.tag = "MainCamera";
            _camera.orthographic = true;
            _camera.orthographicSize = 5f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = L0Colors.Paper;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.transform.rotation = Quaternion.identity;
            if (_camera.GetComponent<L0AspectFitter>() == null) _camera.gameObject.AddComponent<L0AspectFitter>();
        }

        private static void EnsureEventSystem()
        {
            var es = EventSystem.current != null ? EventSystem.current : Object.FindObjectOfType<EventSystem>(true);
            if (es == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es = go.GetComponent<EventSystem>();
            }
            DontDestroyOnLoad(es.gameObject);
        }

        private Canvas CreateCanvas()
        {
            var canvasTransform = transform.Find("L0 Canvas");
            var go = canvasTransform != null
                ? canvasTransform.gameObject
                : new GameObject("L0 Canvas", typeof(RectTransform));
            if (canvasTransform == null) go.transform.SetParent(transform, false);
            var canvas = go.GetOrAdd<Canvas>();
            go.GetOrAdd<CanvasScaler>();
            go.GetOrAdd<GraphicRaycaster>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord2;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 100;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            return canvas;
        }

        private void AddScreen<T>(Transform parent, string name) where T : L0ScreenBase
        {
            var existing = parent.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            if (existing == null)
            {
                rt.SetParent(parent, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            var group = go.GetOrAdd<CanvasGroup>();
            var screen = go.GetOrAdd<T>();
            screen.Group = group;
            L0UI.BeginBuild();
            try
            {
                screen.Build(_ctx);
            }
            finally
            {
                L0UI.EndBuild();
            }
            _router.Add(screen);
            go.SetActive(false);
        }
    }
}
