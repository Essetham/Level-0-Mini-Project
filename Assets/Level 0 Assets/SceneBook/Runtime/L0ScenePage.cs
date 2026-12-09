using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace L0Demo.SceneBook
{
    public sealed class L0ScenePage : MonoBehaviour
    {
        [SerializeField, Tooltip("Camera that renders the live scene to the screen. Its settings are never changed.")]
        private Camera sourceCamera;
        [SerializeField, Tooltip("Page material using the Scene Book shader.")]
        private Material pageMaterial;
        [SerializeField, Tooltip("Render texture settings to clone for the snapshot.")]
        private RenderTexture renderTextureTemplate;
        [SerializeField, Range(1, 128), Tooltip("Horizontal mesh subdivisions.")]
        private int horizontalSegments = 32;
        [SerializeField, Range(1, 64), Tooltip("Vertical mesh subdivisions.")]
        private int verticalSegments = 8;
        [SerializeField, Min(0.01f), Tooltip("Seconds for a complete turn, independent of time scale.")]
        private float turnDuration = 1f;
        [SerializeField, Range(0f, 0.3f), Tooltip("Maximum curl depth as a fraction of the page width.")]
        private float bendStrength = 0.07f;
        [SerializeField, Range(0.05f, 0.95f), Tooltip("Turn progress at which the curl peaks.")]
        private float bendPeakProgress = 0.25f;
        [SerializeField, Tooltip("Paper tint used on both sides.")]
        private Color paperColor = new Color(1f, 0.97f, 0.88f, 1f);
        [SerializeField, Tooltip("Optional artwork on the rear face.")]
        private Texture backTexture;
        [SerializeField, Range(0f, 1f), Tooltip("0 is open right; 1 is open left.")]
        private float progress;

        private Camera captureCamera;
        private RenderTexture captureTexture;
        private Material instanceMaterial;
        private Mesh mesh;
        private Vector3[] vertices;
        private L0ScenePagePass pagePass;
        private float target;
        private bool turning;
        private bool snapshotActive;
        private bool finishingSnapshot;
        private bool handlerRegistered;
        private int successfulCaptureCount;
        private bool captureCompleted;
        private static bool capturing;
        private readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        private UniversalRenderPipeline.SingleCameraRequest request;
#if UNITY_EDITOR
        private Action<Camera> captureOverride = null;
#endif

        public Camera CaptureCamera => captureCamera;
        public RenderTexture CaptureTexture => captureTexture;
        public float TurnProgress => progress;
        public bool IsTurning => turning;
        public bool IsSnapshotActive => snapshotActive;
        public int SuccessfulCaptureCount => successfulCaptureCount;
        public Material PageMaterial => pageMaterial;
        public RenderTexture RenderTextureTemplate => renderTextureTemplate;
        public event Action<float> TurnCompleted;

        private float PageWidth => captureTexture == null ? 1f : (float)captureTexture.width / captureTexture.height;

        public static float BendEnvelope(float progress, float peak)
        {
            float p = Mathf.Clamp01(progress);
            float k = Mathf.Clamp(peak, 0.05f, 0.95f);
            float s = p <= k ? 0.5f * p / k : 0.5f + 0.5f * (p - k) / (1f - k);
            return Mathf.Sin(Mathf.PI * s);
        }

        public void Configure(Camera source, Material material, RenderTexture template)
        {
            Release();
            sourceCamera = source;
            pageMaterial = material;
            renderTextureTemplate = template;
        }

        private void OnEnable()
        {
            if (Application.isPlaying) Initialize();
        }

        private void OnDisable() => Release();
        private void OnDestroy() => Release();

        public bool Initialize()
        {
            if (captureCamera != null) return true;
            if (sourceCamera == null || pageMaterial == null || renderTextureTemplate == null)
            {
                Debug.LogError("[SceneBook] Assign a source camera, page material and render texture template before initializing.", this);
                return false;
            }
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                Debug.LogError("[SceneBook] Scene Book needs the Universal Render Pipeline asset as the active render pipeline.", this);
                return false;
            }
            if (pageMaterial.shader == null || !pageMaterial.HasProperty("_MainTex") ||
                !pageMaterial.HasProperty("_BackTex") || !pageMaterial.HasProperty("_HasBackTex") ||
                !pageMaterial.HasProperty("_PaperColor") || !pageMaterial.HasProperty("_Turn"))
            {
                Debug.LogError("[SceneBook] Assign a page material with a shader containing _MainTex, _BackTex, _HasBackTex, _PaperColor and _Turn.", this);
                return false;
            }
            try
            {
                var size = SnapshotSize();
                captureTexture = L0SceneBookRenderUtility.CreateTexture(renderTextureTemplate, size.x, size.y, "Scene Book Snapshot");
                instanceMaterial = new Material(pageMaterial) { name = "Scene Book Page", hideFlags = HideFlags.DontSave };
                instanceMaterial.SetTexture("_MainTex", captureTexture);
                instanceMaterial.SetTexture("_BackTex", backTexture);
                instanceMaterial.SetFloat("_HasBackTex", backTexture != null ? 1f : 0f);
                instanceMaterial.SetColor("_PaperColor", paperColor);
                captureCamera = L0SceneBookRenderUtility.CreateCamera(transform, sourceCamera, "Scene Book Capture Camera");
                request = new UniversalRenderPipeline.SingleCameraRequest { destination = captureTexture };
                BuildMesh();
                pagePass = new L0ScenePagePass();
                progress = Mathf.Clamp01(progress);
                SyncCamera();
                ApplyProgress();
                RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
                handlerRegistered = true;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("[SceneBook] Initialization failed: " + error.Message, this);
                Release();
                return false;
            }
        }

        private Vector2Int SnapshotSize()
        {
            int limit = SystemInfo.maxTextureSize;
            return new Vector2Int(
                Mathf.Clamp(sourceCamera.pixelWidth, 1, limit),
                Mathf.Clamp(sourceCamera.pixelHeight, 1, limit));
        }

        private void BuildMesh()
        {
            int columns = Mathf.Clamp(horizontalSegments, 1, 128);
            int rows = Mathf.Clamp(verticalSegments, 1, 64);
            horizontalSegments = columns;
            verticalSegments = rows;
            vertices = new Vector3[(columns + 1) * (rows + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    uv[i] = new Vector2((float)x / columns, (float)y / rows);
                }
            int t = 0;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    triangles[t++] = i;
                    triangles[t++] = i + columns + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + columns + 1;
                    triangles[t++] = i + columns + 2;
                }
            mesh = new Mesh { name = "Scene Book Page Mesh", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
        }

        private float Bend(float width, float value)
        {
            float bend = bendStrength * width * BendEnvelope(value, bendPeakProgress);
            float radians = 180f * value * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            if (sin > 0f && cos > 0f) bend = Mathf.Min(bend, 0.95f * width * cos / (Mathf.PI * sin));
            return bend;
        }

        private void ApplyProgress()
        {
            if (mesh == null || vertices == null) return;
            float width = PageWidth;
            float bend = Bend(width, progress);
            int columns = horizontalSegments;
            for (int y = 0; y <= verticalSegments; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns;
                    float v = (float)y / verticalSegments;
                    vertices[y * (columns + 1) + x] = new Vector3(u * width, v - 0.5f, -bend * Mathf.Sin(Mathf.PI * u));
                }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            instanceMaterial.SetFloat("_Turn", progress);
        }

        private void SyncCamera()
        {
            L0SceneBookRenderUtility.SyncCamera(captureCamera, sourceCamera, captureTexture);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera != sourceCamera || !snapshotActive || progress >= 0.5f || pagePass == null || mesh == null) return;
            ScriptableRenderer renderer = null;
            if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) renderer = data.scriptableRenderer;
            if (renderer == null) renderer = ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).scriptableRenderer;
            pagePass.Setup(mesh, instanceMaterial, PageWidth, progress);
            renderer.EnqueuePass(pagePass);
        }

        private void ResizeSnapshotIfNeeded()
        {
            var size = SnapshotSize();
            if (captureTexture.width == size.x && captureTexture.height == size.y) return;
            captureCamera.targetTexture = null;
            captureTexture.Release();
            DestroyOwned(captureTexture);
            captureTexture = L0SceneBookRenderUtility.CreateTexture(renderTextureTemplate, size.x, size.y, "Scene Book Snapshot");
            instanceMaterial.SetTexture("_MainTex", captureTexture);
            request = new UniversalRenderPipeline.SingleCameraRequest { destination = captureTexture };
            ApplyProgress();
        }

        private void RenderCapture()
        {
#if UNITY_EDITOR
            if (captureOverride != null)
            {
                captureOverride(captureCamera);
                return;
            }
#endif
            captureCompleted = false;
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                Camera.onPostRender += OnCapturePostRender;
                try { captureCamera.Render(); }
                finally { Camera.onPostRender -= OnCapturePostRender; }
            }
            else
            {
                if (!RenderPipeline.SupportsRenderRequest(captureCamera, request))
                    throw new InvalidOperationException("The active render pipeline does not support a single-camera request.");
                RenderPipelineManager.endCameraRendering += OnCaptureEndRendering;
                try { RenderPipeline.SubmitRenderRequest(captureCamera, request); }
                finally { RenderPipelineManager.endCameraRendering -= OnCaptureEndRendering; }
            }
            if (!captureCompleted) throw new InvalidOperationException("The render pipeline did not complete the capture camera.");
        }

        private void OnCapturePostRender(Camera camera)
        {
            if (camera == captureCamera) captureCompleted = true;
        }

        private void OnCaptureEndRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == captureCamera) captureCompleted = true;
        }

        public bool CaptureNow()
        {
            if (snapshotActive) return true;
            if (capturing || (captureCamera == null && !Initialize()) || sourceCamera == null) return false;
            capturing = true;
            var previousActive = RenderTexture.active;
            hiddenCanvases.Clear();
            try
            {
                ResizeSnapshotIfNeeded();
                SyncCamera();
                foreach (var canvas in FindObjectsOfType<Canvas>())
                    if (canvas.enabled && canvas.gameObject.activeInHierarchy) hiddenCanvases.Add(canvas);
                foreach (var canvas in hiddenCanvases) canvas.enabled = false;
                Canvas.ForceUpdateCanvases();
                RenderCapture();
                successfulCaptureCount++;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError("[SceneBook] Capture failed: " + error.Message, this);
                return false;
            }
            finally
            {
                foreach (var canvas in hiddenCanvases)
                    if (canvas != null) canvas.enabled = true;
                hiddenCanvases.Clear();
                Canvas.ForceUpdateCanvases();
                RenderTexture.active = previousActive;
                capturing = false;
            }
        }

        private void LateUpdate()
        {
            AdvanceTurn(Time.unscaledDeltaTime);
        }

        private void AdvanceTurn(float deltaTime)
        {
            if (turning)
            {
                float previous = progress;
                progress = Mathf.MoveTowards(progress, target, deltaTime / Mathf.Max(0.01f, turnDuration));
                turning = progress != target;
                if (progress != previous) ApplyProgress();
                if (!turning) CompleteSnapshot();
            }
        }

        [ContextMenu("Turn Forward")]
        public void TurnForward() => TurnTo(1f);
        [ContextMenu("Turn Backward")]
        public void TurnBackward() => TurnTo(0f);
        [ContextMenu("Reset Page")]
        private void ResetPage() => SetTurnProgress(0f);

        private void TurnTo(float value)
        {
            if (finishingSnapshot) return;
            if (turning && target == value) return;
            if (!snapshotActive && progress == value) return;
            if (!snapshotActive && !BeginSnapshot()) return;
            target = value;
            turning = progress != target;
            if (!turning) CompleteSnapshot();
        }

        public void SetTurnProgress(float value)
        {
            if (finishingSnapshot) return;
            float clamped = Mathf.Clamp01(value);
            if (clamped > 0f && clamped < 1f && !snapshotActive && !BeginSnapshot()) return;
            bool changed = progress != clamped;
            progress = clamped;
            target = progress;
            turning = false;
            if (changed) ApplyProgress();
            if (snapshotActive && (progress == 0f || progress == 1f)) CompleteSnapshot();
        }

        private bool BeginSnapshot()
        {
            if (finishingSnapshot || !Initialize() || !CaptureNow()) return false;
            snapshotActive = true;
            return true;
        }

        private void CompleteSnapshot()
        {
            if (!snapshotActive) return;
            turning = false;
            finishingSnapshot = true;
            try
            {
                TurnCompleted?.Invoke(progress);
            }
            finally
            {
                finishingSnapshot = false;
                snapshotActive = false;
            }
        }

        public void CancelTurn()
        {
            turning = false;
            target = progress;
            snapshotActive = false;
        }

        public void Release()
        {
            CancelTurn();
            successfulCaptureCount = 0;
            if (handlerRegistered)
            {
                RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
                handlerRegistered = false;
            }
            if (captureCamera != null)
            {
                captureCamera.targetTexture = null;
                DestroyOwned(captureCamera.gameObject);
                captureCamera = null;
            }
            if (captureTexture != null)
            {
                captureTexture.Release();
                DestroyOwned(captureTexture);
                captureTexture = null;
            }
            DestroyOwned(instanceMaterial);
            DestroyOwned(mesh);
            instanceMaterial = null;
            mesh = null;
            vertices = null;
            pagePass?.Dispose();
            pagePass = null;
            request = null;
        }

        private static void DestroyOwned(UnityEngine.Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
