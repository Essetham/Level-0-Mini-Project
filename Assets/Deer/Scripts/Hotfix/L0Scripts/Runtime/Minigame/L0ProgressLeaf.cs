using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0ProgressLeaf : MaskableGraphic
    {
        private bool _filled;
        public bool Filled
        {
            get => _filled;
            set { if (_filled != value) { _filled = value; SetVerticesDirty(); } }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 24;
            var rect = rectTransform.rect;
            var center = rect.center;
            float rx = rect.width * .5f;
            float ry = rect.height * .5f;
            float thickness = 1f * L0UI.Scale;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                mesh.AddVert(center + new Vector2(x * rx, y * ry), color, Vector2.zero);
                mesh.AddVert(center + new Vector2(x * Mathf.Max(0f, rx - thickness), y * Mathf.Max(0f, ry - thickness)), color, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                mesh.AddTriangle(i * 2, next * 2, i * 2 + 1);
                mesh.AddTriangle(next * 2, next * 2 + 1, i * 2 + 1);
            }
            if (!_filled) return;
            int centerIndex = segments * 2;
            mesh.AddVert(center, color, Vector2.zero);
            for (int i = 0; i < segments; i++)
                mesh.AddTriangle(centerIndex, ((i + 1) % segments) * 2 + 1, i * 2 + 1);
        }
    }
}
