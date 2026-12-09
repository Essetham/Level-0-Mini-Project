using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace L0Demo
{
    public class L0InputModule : StandaloneInputModule
    {
        public float touchToMouseCooldown = 0.35f;
        public float duplicateClickWindow = 0.16f;
        public bool allowKeyboardSubmit = false;

        private float _lastTouchTime = -999f;
        private float _lastClickTime = -999f;
        private GameObject _lastClickTarget;

        protected override void Awake()
        {
            base.Awake();
            ConfigureInput();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ConfigureInput();
        }

        private static void ConfigureInput()
        {
            Input.simulateMouseWithTouches = false;
            Input.multiTouchEnabled = false;
        }

        public override void Process()
        {
            if (Input.touchCount > 0)
            {
                _lastTouchTime = Time.unscaledTime;
                base.Process();
                return;
            }

            if (Time.unscaledTime - _lastTouchTime < touchToMouseCooldown)
                return;

            var mouseData = GetMousePointerEventData(0);
            if (mouseData != null)
            {
                PointerInputModule.MouseButtonEventData left = mouseData.GetButtonState(PointerEventData.InputButton.Left).eventData;
                if (left != null && left.ReleasedThisFrame() && left.buttonData != null && left.buttonData.eligibleForClick && left.buttonData.pointerPress != null)
                {
                    if (left.buttonData.pointerPress == _lastClickTarget && Time.unscaledTime - _lastClickTime < duplicateClickWindow)
                    {
                        left.buttonData.eligibleForClick = false;
                    }
                    else
                    {
                        _lastClickTarget = left.buttonData.pointerPress;
                        _lastClickTime = Time.unscaledTime;
                    }
                }
            }

            if (allowKeyboardSubmit) SendSubmitEventToSelectedObject();
            ProcessMouseEvent();
        }

        public static EventSystem EnsureSingleEventSystem()
        {
            ConfigureInput();

            var all = Resources.FindObjectsOfTypeAll<EventSystem>();
            EventSystem first = null;
            EventSystem active = null;
            EventSystem custom = null;
            for (int i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate == null || !candidate.gameObject.scene.IsValid()) continue;
                if (first == null) first = candidate;
                if (active == null && candidate.enabled) active = candidate;
                if (custom == null && candidate.GetComponent<L0InputModule>() != null) custom = candidate;
            }

            EventSystem main = custom != null ? custom : active != null ? active : first;
            for (int i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate == null || candidate == main || !candidate.gameObject.scene.IsValid()) continue;
                candidate.enabled = false;
            }

            if (main == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(L0InputModule));
                main = go.GetComponent<EventSystem>();
            }

            main.enabled = true;
            if (Application.isPlaying) DontDestroyOnLoad(main.gameObject);

            var inputModule = main.GetComponent<L0InputModule>();
            if (inputModule == null) inputModule = main.gameObject.AddComponent<L0InputModule>();

            var customModules = main.GetComponents<L0InputModule>();
            for (int i = 0; i < customModules.Length; i++)
            {
                if (customModules[i] == inputModule) continue;
                customModules[i].enabled = false;
                DestroyComponent(customModules[i]);
            }

            var standaloneModules = main.GetComponents<StandaloneInputModule>();
            for (int i = 0; i < standaloneModules.Length; i++)
            {
                var module = standaloneModules[i];
                if (module == null || module.GetType() != typeof(StandaloneInputModule)) continue;
                module.enabled = false;
                DestroyComponent(module);
            }

            inputModule.enabled = true;
            main.UpdateModules();
            return main;
        }

        private static void DestroyComponent(Component component)
        {
            if (component == null) return;
            if (Application.isPlaying) Destroy(component);
            else DestroyImmediate(component);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureSingleEventSystem();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSingleEventSystem();
        }
    }
}
