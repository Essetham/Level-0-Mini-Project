using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(RawImage))]
    public class L0SheetImage : MonoBehaviour
    {
        private RawImage _image;
        private int _cols = 2, _rows = 2;

        private void Awake() => _image = GetComponent<RawImage>();

        public void Set(Texture texture, int cols, int rows, int frame)
        {
            if (_image == null) _image = GetComponent<RawImage>();
            _image.texture = texture;
            _cols = Mathf.Max(1, cols);
            _rows = Mathf.Max(1, rows);
            SetFrame(frame);
        }

        public void SetFrame(int frame)
        {
            if (_image == null) return;
            int f = Mathf.Clamp(frame, 0, _cols * _rows - 1);
            int col = f % _cols;
            int row = f / _cols;
            float w = 1f / _cols;
            float h = 1f / _rows;
            _image.uvRect = new Rect(col * w, 1f - (row + 1) * h, w, h);
        }
    }
}
