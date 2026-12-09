using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0TimerRing : MaskableGraphic
    {
        private float _remaining = 1f;
        public float Remaining
        {
            get => _remaining;
            set
            {
                float next = Mathf.Clamp01(value);
                if (!Mathf.Approximately(_remaining, next)) { _remaining = next; SetVerticesDirty(); }
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            AddArc(mesh, 1f, 6f, new Color(.24f, .19f, .21f, .43f));
            AddArc(mesh, _remaining, 12f, L0Colors.Hex("#fff9ed"));
            AddArc(mesh, _remaining, 7.25f, color);
        }

        private void AddArc(VertexHelper mesh, float fraction, float thickness, Color tint)
        {
            if (fraction <= 0f) return;
            const int segments = 72;
            var rect = rectTransform.rect;
            float rx = rect.width * .43f, ry = rect.height * .43f;
            float half = thickness / 200f;
            int count = Mathf.Max(1, Mathf.CeilToInt(segments * fraction));
            int start = mesh.currentVertCount;
            for (int i = 0; i <= count; i++)
            {
                float part = Mathf.Min(fraction, i / (float)segments);
                float angle = Mathf.PI * .5f - part * Mathf.PI * 2f;
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                mesh.AddVert(rect.center + new Vector2(c * (rx + rect.width * half), s * (ry + rect.height * half)), tint, Vector2.zero);
                mesh.AddVert(rect.center + new Vector2(c * (rx - rect.width * half), s * (ry - rect.height * half)), tint, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int a = start + i * 2, b = a + 2;
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(b, b + 1, a + 1);
            }
        }
    }
}
