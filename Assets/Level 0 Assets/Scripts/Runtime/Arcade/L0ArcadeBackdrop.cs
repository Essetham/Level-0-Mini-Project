using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace L0Demo
{
    public sealed class L0ArcadeBackdrop : MonoBehaviour
    {
        private Camera _camera;
        private CanvasGroup _overlay;
        private RawImage _image;
        private Material _material;
        private RenderTexture _source;
        private RenderTexture _scratch;
        private RenderTexture _blurred;
        private UniversalRenderPipeline.SingleCameraRequest _request;
        private bool _capturing;
        private bool _failed;

        public static L0ArcadeBackdrop Create(RectTransform overlay, Camera camera, Material material, float sigmaCss)
        {
            if (overlay == null || overlay.parent == null || camera == null || material == null)
            {
                Debug.LogError("[L0] Arcade live backdrop requires an overlay, camera, and bound blur material.");
                return null;
            }
            var rect = L0UI.LocalFull(overlay.parent, "LiveBackdrop");
            rect.SetSiblingIndex(overlay.GetSiblingIndex());
            var backdrop = rect.gameObject.GetOrAdd<L0ArcadeBackdrop>();
            if (backdrop.Initialize(overlay, camera, material, sigmaCss)) return backdrop;
            ReleaseObject(rect.gameObject);
            return null;
        }

        private bool Initialize(RectTransform overlay, Camera camera, Material material, float sigmaCss)
        {
            if (material.shader == null || !material.shader.isSupported)
            {
                Debug.LogError("[L0] Arcade Gaussian blur shader is unavailable or unsupported.");
                return false;
            }
            _camera = camera;
            _overlay = L0UI.Group(overlay.gameObject);
            _image = gameObject.GetOrAdd<RawImage>();
            _image.raycastTarget = false;
            _material = new Material(material) { hideFlags = HideFlags.DontSave };
            _material.SetFloat("_SigmaPixels", Mathf.Max(0f, sigmaCss) * .5f);
            _source = CreateTexture("L0 Arcade Capture", 24);
            _scratch = CreateTexture("L0 Arcade Blur Horizontal", 0);
            _blurred = CreateTexture("L0 Arcade Blur Vertical", 0);
            if (!_source.Create() || !_scratch.Create() || !_blurred.Create())
            {
                Debug.LogError("[L0] Arcade live backdrop render texture creation failed.");
                return false;
            }
            _image.texture = _blurred;
            _request = new UniversalRenderPipeline.SingleCameraRequest { destination = _source };
            if (GraphicsSettings.currentRenderPipeline != null &&
                !RenderPipeline.SupportsRenderRequest(_camera, _request))
            {
                Debug.LogError("[L0] Current render pipeline cannot submit the arcade camera render request.");
                return false;
            }
            return true;
        }

        private static RenderTexture CreateTexture(string name, int depth)
        {
            return new RenderTexture(512, 384, depth, RenderTextureFormat.ARGB32)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false,
                antiAliasing = 1
            };
        }

        private void LateUpdate()
        {
            if (_overlay == null || !_overlay.gameObject.activeInHierarchy)
            {
                ReleaseObject(gameObject);
                return;
            }
            if (!_capturing && !_failed) Capture();
        }

        private void Capture()
        {
            _capturing = true;
            var previousTarget = _camera.targetTexture;
            var previousRect = _camera.rect;
            var previousAspect = _camera.aspect;
            var previousActive = RenderTexture.active;
            var previousAlpha = _overlay.alpha;
            var imageEnabled = _image.enabled;
            try
            {
                _overlay.alpha = 0f;
                _image.enabled = false;
                Canvas.ForceUpdateCanvases();
                _camera.targetTexture = _source;
                _camera.rect = new Rect(0f, 0f, 1f, 1f);
                _camera.aspect = 4f / 3f;
                if (GraphicsSettings.currentRenderPipeline == null) _camera.Render();
                else RenderPipeline.SubmitRenderRequest(_camera, _request);
                _material.SetVector("_Direction", new Vector4(1f, 0f, 0f, 0f));
                Graphics.Blit(_source, _scratch, _material);
                _material.SetVector("_Direction", new Vector4(0f, 1f, 0f, 0f));
                Graphics.Blit(_scratch, _blurred, _material);
            }
            catch (System.Exception error)
            {
                _failed = true;
                Debug.LogError("[L0] Arcade live backdrop capture failed: " + error);
            }
            finally
            {
                _camera.targetTexture = previousTarget;
                _camera.rect = previousRect;
                _camera.aspect = previousAspect;
                RenderTexture.active = previousActive;
                _overlay.alpha = previousAlpha;
                _image.enabled = imageEnabled && !_failed;
                Canvas.ForceUpdateCanvases();
                _capturing = false;
            }
        }

        private void OnDisable() => Dispose();
        private void OnDestroy() => Dispose();

        private void Dispose()
        {
            if (_image != null) _image.texture = null;
            ReleaseTexture(ref _source);
            ReleaseTexture(ref _scratch);
            ReleaseTexture(ref _blurred);
            ReleaseObject(_material);
            _material = null;
        }

        private static void ReleaseTexture(ref RenderTexture texture)
        {
            if (texture == null) return;
            texture.Release();
            ReleaseObject(texture);
            texture = null;
        }

        private static void ReleaseObject(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
