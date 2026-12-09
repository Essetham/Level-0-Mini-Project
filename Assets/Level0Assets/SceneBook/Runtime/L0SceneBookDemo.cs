using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo.SceneBook
{
    public sealed class L0SceneBookDemo : MonoBehaviour
    {
        [SerializeField] private L0ScenePage pagePrefab;
        [SerializeField] private Material colorMaterial;

        private readonly List<Material> materials = new List<Material>();
        private L0ScenePage page;
        private Camera sourceCamera;
        private Material windowMaterial;
        private Transform toy;
        private Slider slider;
        private Button previous;
        private Button next;
        private Button reset;
        private Text readout;
        private int lastPercent = -1;
        private int lastCaptureCount = -1;
        private bool lastSnapshot;

        private void Start()
        {
            if (pagePrefab == null || colorMaterial == null)
            {
                Debug.LogError("[SceneBook] Demo needs its page prefab and color material.", this);
                return;
            }
            sourceCamera = new GameObject("World Source Camera").AddComponent<Camera>();
            sourceCamera.transform.SetParent(transform, false);
            sourceCamera.transform.position = new Vector3(0f, 0f, -12f);
            sourceCamera.orthographic = true;
            sourceCamera.orthographicSize = 4.1f;
            sourceCamera.clearFlags = CameraClearFlags.SolidColor;
            sourceCamera.backgroundColor = new Color(0.68f, 0.84f, 0.86f);
            sourceCamera.cullingMask = -1;
            sourceCamera.gameObject.AddComponent<AudioListener>();

            BuildWorld();

            var holder = new GameObject("Page Holder");
            holder.transform.SetParent(transform, false);
            holder.SetActive(false);
            page = Instantiate(pagePrefab, holder.transform);
            page.Configure(sourceCamera, pagePrefab.PageMaterial, pagePrefab.RenderTextureTemplate);
            page.TurnCompleted += ApplyVariant;
            holder.SetActive(true);
            BuildUI();
        }

        private void BuildWorld()
        {
            Shape("Hills", PrimitiveType.Cube, new Vector3(0f, -2.55f, 1f), new Vector3(40f, 3f, 0.2f), new Color(0.49f, 0.69f, 0.49f));
            Shape("Garden Path", PrimitiveType.Cube, new Vector3(0f, -3.35f, -0.05f), new Vector3(40f, 0.55f, 0.1f), new Color(0.84f, 0.72f, 0.54f));
            Shape("House", PrimitiveType.Cube, new Vector3(-1.8f, -0.4f, 0f), new Vector3(3.1f, 3f, 0.3f), new Color(0.96f, 0.85f, 0.65f));
            var roof = Shape("Roof", PrimitiveType.Cube, new Vector3(-1.8f, 1.2f, -0.1f), new Vector3(3.5f, 0.5f, 0.35f), new Color(0.67f, 0.37f, 0.30f));
            roof.transform.rotation = Quaternion.Euler(0f, 0f, 5f);
            Shape("Door", PrimitiveType.Cube, new Vector3(-2.55f, -1.22f, -0.3f), new Vector3(0.65f, 1.3f, 0.1f), new Color(0.48f, 0.34f, 0.27f));
            windowMaterial = Shape("Window", PrimitiveType.Cube, new Vector3(-1.15f, 0.05f, -0.3f), new Vector3(0.85f, 0.85f, 0.1f), new Color(0.43f, 0.66f, 0.72f)).GetComponent<Renderer>().sharedMaterial;
            Shape("Tree Trunk", PrimitiveType.Cube, new Vector3(2.7f, -1.1f, 0f), new Vector3(0.45f, 2.6f, 0.3f), new Color(0.49f, 0.34f, 0.25f));
            Shape("Tree Crown", PrimitiveType.Sphere, new Vector3(2.7f, 0.7f, 0f), new Vector3(2.6f, 2.6f, 0.5f), new Color(0.31f, 0.57f, 0.38f));
            Shape("Sun", PrimitiveType.Sphere, new Vector3(4.2f, 2.6f, 1f), new Vector3(1f, 1f, 0.2f), new Color(0.99f, 0.82f, 0.42f));
            toy = Shape("Moving Toy", PrimitiveType.Sphere, new Vector3(0.6f, -1.85f, -0.5f), new Vector3(0.8f, 0.8f, 0.4f), new Color(0.89f, 0.48f, 0.38f)).transform;
        }

        private GameObject Shape(string name, PrimitiveType kind, Vector3 position, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(kind);
            obj.name = name;
            obj.transform.SetParent(transform, false);
            obj.transform.position = position;
            obj.transform.localScale = scale;
            Destroy(obj.GetComponent<Collider>());
            var material = new Material(colorMaterial) { hideFlags = HideFlags.DontSave };
            material.SetColor("_Color", color);
            materials.Add(material);
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private void BuildUI()
        {
            var canvasObject = new GameObject("Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.layer = 5;
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }
            previous = MakeButton(canvas.transform, "Previous", new Vector2(-330f, 60f), () => page.TurnBackward());
            next = MakeButton(canvas.transform, "Next", new Vector2(330f, 60f), () => page.TurnForward());
            reset = MakeButton(canvas.transform, "Reset", new Vector2(0f, 60f), ResetPage);
            readout = MakeText(canvas.transform, "Progress", new Vector2(0f, 145f), new Vector2(560f, 40f), 22);
            var sliderObject = new GameObject("Turn Progress", typeof(RectTransform), typeof(Image), typeof(Slider));
            sliderObject.transform.SetParent(canvas.transform, false);
            var sliderRect = sliderObject.GetComponent<RectTransform>();
            Bottom(sliderRect, new Vector2(0f, 115f), new Vector2(350f, 14f));
            sliderObject.GetComponent<Image>().color = new Color(0.80f, 0.76f, 0.65f);
            slider = sliderObject.GetComponent<Slider>();
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(sliderObject.transform, false);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(20f, 26f);
            handle.GetComponent<Image>().color = new Color(0.55f, 0.31f, 0.23f);
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handleRect;
            slider.onValueChanged.AddListener(value => page.SetTurnProgress(value));
        }

        private Button MakeButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var obj = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            Bottom(obj.GetComponent<RectTransform>(), position, new Vector2(180f, 52f));
            obj.GetComponent<Image>().color = new Color(0.95f, 0.9f, 0.78f);
            var button = obj.GetComponent<Button>();
            button.onClick.AddListener(action);
            var text = MakeText(obj.transform, label + " Text", Vector2.zero, new Vector2(180f, 52f), 22);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            text.text = label;
            return button;
        }

        private static Text MakeText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>();
            Bottom(text.rectTransform, position, size);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.24f, 0.20f, 0.17f);
            text.raycastTarget = false;
            return text;
        }

        private static void Bottom(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void ApplyVariant(float endpoint)
        {
            bool second = endpoint >= 1f;
            sourceCamera.backgroundColor = second ? new Color(0.82f, 0.72f, 0.68f) : new Color(0.68f, 0.84f, 0.86f);
            windowMaterial.SetColor("_Color", second ? new Color(0.91f, 0.69f, 0.39f) : new Color(0.43f, 0.66f, 0.72f));
        }

        private void ResetPage()
        {
            page.SetTurnProgress(0f);
            ApplyVariant(0f);
        }

        private void Update()
        {
            if (page == null) return;
            toy.localPosition = new Vector3(0.6f + Mathf.Sin(Time.unscaledTime * 1.2f) * 0.7f, -1.85f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f)) * 0.45f, -0.5f);
            if (Input.GetKeyDown(KeyCode.RightArrow)) page.TurnForward();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) page.TurnBackward();
            slider.SetValueWithoutNotify(page.TurnProgress);
            int percent = Mathf.RoundToInt(page.TurnProgress * 100f);
            if (percent != lastPercent || page.IsSnapshotActive != lastSnapshot || page.SuccessfulCaptureCount != lastCaptureCount)
            {
                lastPercent = percent;
                lastSnapshot = page.IsSnapshotActive;
                lastCaptureCount = page.SuccessfulCaptureCount;
                readout.text = "SCENE / " + (lastSnapshot ? "SNAPSHOT " : "LIVE ") + percent + "%   CAPTURES " + lastCaptureCount;
            }
            previous.interactable = page.TurnProgress > 0f;
            next.interactable = page.TurnProgress < 1f;
        }

        private void OnDestroy()
        {
            foreach (var material in materials) if (material != null) Destroy(material);
            materials.Clear();
        }
    }
}
