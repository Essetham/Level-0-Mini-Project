using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(RawImage))]
    public class L0CoverImage : MonoBehaviour
    {
        public float focusX = 0.5f;
        public float focusY = 0.5f;
        private RawImage _image;
        private bool _dirty;
        private float _pendingFocus = -1f;
        private Vector2 _designSize;

        private void Awake() => _image = GetComponent<RawImage>();

        public void Set(Texture texture, float focusYOverride = -1f, Vector2 designSize = default)
        {
            if (_image == null) _image = GetComponent<RawImage>();
            _image.texture = texture;
            _pendingFocus = focusYOverride >= 0f ? focusYOverride : focusY;
            _designSize = designSize;
            _dirty = true;
            Apply(_pendingFocus);
        }

        private void LateUpdate()
        {
            if (!_dirty) return;
            Apply(_pendingFocus);
            _dirty = false;
        }

        public void Apply(float focusYValue = -1f)
        {
            if (_image == null || _image.texture == null) return;
            var rt = (RectTransform)transform;
            float dstW = _designSize.x > 0f ? _designSize.x * L0UI.Scale : Mathf.Abs(rt.rect.width);
            float dstH = _designSize.y > 0f ? _designSize.y * L0UI.Scale : Mathf.Abs(rt.rect.height);
            if (dstW < 1f || dstH < 1f) return;
            float srcAspect = _image.texture.width / (float)_image.texture.height;
            float dstAspect = dstW / dstH;
            float fy = focusYValue >= 0f ? focusYValue : focusY;
            if (srcAspect > dstAspect)
            {
                float uw = dstAspect / srcAspect;
                _image.uvRect = new Rect((1f - uw) * focusX, 0f, uw, 1f);
            }
            else
            {
                float uh = srcAspect / dstAspect;
                _image.uvRect = new Rect(0f, (1f - uh) * fy, 1f, uh);
            }
        }

        private void OnRectTransformDimensionsChange() => Apply();
    }
}
