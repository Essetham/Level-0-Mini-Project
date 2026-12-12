using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0PouchScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.Pouch;

        private L0DemoContext _ctx;
        private RectTransform _pouch;
        private L0PouchStarField _field;
        private RectTransform _area;
        private RawImage _backdrop;
        private Texture2D _backdropTexture;

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            var root = (RectTransform)transform;

            var backdrop = L0UI.Full(root, "Backdrop");
            var staleGraphic = backdrop.GetComponent<Graphic>();
            if (staleGraphic != null && !(staleGraphic is RawImage)) DestroyImmediate(staleGraphic);
            _backdrop = backdrop.gameObject.GetOrAdd<RawImage>();
            _backdrop.raycastTarget = false;
            L0UI.FullImg(root, "Dim", L0Colors.Overlay);

            L0UI.Btn(root, "CloseArea", 0f, 0f, 1024f, 768f, new Color(0, 0, 0, 0), 8, "ui.rounded.8", Close);

            _pouch = L0UI.Node(root, "Pouch", 215f, 87f, 593.9f, 593.9f);
            var pouchImg = L0UI.FullImg(_pouch, "Art", Color.white, "ui.pouch.empty", true);
            pouchImg.raycastTarget = true;
            _area = L0UI.Local(_pouch, "StarWindow", 106.7f, 236.7f, 381.8f, 293.3f);
            _field = _area.gameObject.GetOrAdd<L0PouchStarField>();

            L0Anim.Play(_pouch.gameObject, ctx.Config != null ? ctx.Config.animators?.pouchBreathe : null);

            var hit = _pouch.gameObject.GetOrAdd<UIButtonSuper>();
            hit.targetGraphic = pouchImg;
            hit.transition = Selectable.Transition.None;
            hit.onClick.AddListener(ShakePouch);
            _pouch.gameObject.GetOrAdd<L0ButtonFeel>();
        }

        public override void OnShow()
        {
            _field.Init(_area, _ctx.State.totalStars);
            _pouch.localRotation = Quaternion.identity;
            var animator = _pouch.GetComponent<Animator>();
            if (animator != null) animator.enabled = true;
        }

        public bool CaptureBackdrop(Camera camera)
        {
            if (camera == null)
            {
                Debug.LogError("[L0] Cannot capture pouch backdrop without a camera.");
                return false;
            }
            const int width = 256, height = 192;
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var oldRect = camera.rect;
            var oldAspect = camera.aspect;
            Texture2D texture = null;
            try
            {
                camera.targetTexture = rt;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.aspect = 4f / 3f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                var pixels = texture.GetPixels32();
                var scratch = new Color32[pixels.Length];
                Blur(pixels, scratch, width, height, true);
                Blur(scratch, pixels, width, height, false);
                texture.SetPixels32(pixels);
                texture.Apply();
                ReleaseBackdrop();
                _backdropTexture = texture;
                _backdrop.texture = texture;
                texture = null;
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                return false;
            }
            finally
            {
                if (texture != null) Destroy(texture);
                camera.targetTexture = oldTarget;
                camera.rect = oldRect;
                camera.aspect = oldAspect;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(rt);
                Canvas.ForceUpdateCanvases();
            }
        }

        private static void Blur(Color32[] source, Color32[] target, int width, int height, bool horizontal)
        {
            const int radius = 4;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int d = -radius; d <= radius; d++)
                    {
                        int sx = horizontal ? Mathf.Clamp(x + d, 0, width - 1) : x;
                        int sy = horizontal ? y : Mathf.Clamp(y + d, 0, height - 1);
                        var c = source[sy * width + sx];
                        r += c.r; g += c.g; b += c.b; a += c.a;
                    }
                    target[y * width + x] = new Color32((byte)(r / 9), (byte)(g / 9), (byte)(b / 9), (byte)(a / 9));
                }
            }
        }

        private void ReleaseBackdrop()
        {
            if (_backdrop != null) _backdrop.texture = null;
            if (_backdropTexture != null) Destroy(_backdropTexture);
            _backdropTexture = null;
        }

        public override void OnHide() => ReleaseBackdrop();

        private void OnDestroy() => ReleaseBackdrop();

        private void ShakePouch()
        {
            _field.Shake(1f);
            _pouch.DOKill();
            var animator = _pouch.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
            _pouch.localRotation = Quaternion.identity;
            _pouch.DOShakeRotation(0.4f, new Vector3(0f, 0f, 4.5f), 18, 90f, false).OnComplete(() =>
            {
                if (animator != null) animator.enabled = true;
            });
        }

        private void Close()
        {
            _ctx.Router.Show(L0Screen.StarLibrary);
        }
    }
}
