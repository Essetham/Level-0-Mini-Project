using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0WindowBorderGraphic : MaskableGraphic
    {
        [Min(0f)] public float cornerRadius = 24f;
        [Min(0.5f)] public float borderThickness = 6f;
        [Range(2, 24)] public int cornerSegments = 12;

        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0.01f || rect.height <= 0.01f) return;

            float outerR = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            float t = Mathf.Clamp(borderThickness, 0.5f, Mathf.Min(rect.width, rect.height) * 0.5f);
            float innerW = Mathf.Max(0f, rect.width - t * 2f);
            float innerH = Mathf.Max(0f, rect.height - t * 2f);
            Rect inner = Rect.MinMaxRect(rect.xMin + t, rect.yMin + t, rect.xMax - t, rect.yMax - t);
            float innerR = Mathf.Clamp(outerR - t, 0f, Mathf.Min(innerW, innerH) * 0.5f);

            int segmentCount = Mathf.Clamp(cornerSegments, 2, 24);
            int count = 4 * (segmentCount + 1);
            for (int i = 0; i < count; i++)
            {
                Vector2 outerPoint = GetRoundedRectPerimeterPoint(rect, outerR, i, segmentCount);
                Vector2 innerPoint = GetRoundedRectPerimeterPoint(inner, innerR, i, segmentCount);
                AddVertex(vh, outerPoint);
                AddVertex(vh, innerPoint);
            }

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int outerA = i * 2;
                int innerA = outerA + 1;
                int outerB = next * 2;
                int innerB = outerB + 1;
                vh.AddTriangle(outerA, innerA, innerB);
                vh.AddTriangle(outerA, innerB, outerB);
            }
        }

        private void AddVertex(VertexHelper vh, Vector2 position)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = position;
            vh.AddVert(vertex);
        }

        private static Vector2 GetRoundedRectPerimeterPoint(Rect rect, float radius, int index, int segments)
        {
            int corner = index / (segments + 1);
            int step = index - corner * (segments + 1);
            float startAngle;
            float cx;
            float cy;
            switch (corner)
            {
                case 0:
                    startAngle = 90f;
                    cx = rect.xMax - radius;
                    cy = rect.yMax - radius;
                    break;
                case 1:
                    startAngle = 0f;
                    cx = rect.xMax - radius;
                    cy = rect.yMin + radius;
                    break;
                case 2:
                    startAngle = -90f;
                    cx = rect.xMin + radius;
                    cy = rect.yMin + radius;
                    break;
                default:
                    startAngle = -180f;
                    cx = rect.xMin + radius;
                    cy = rect.yMax - radius;
                    break;
            }
            float angle = (startAngle - 90f * step / segments) * Mathf.Deg2Rad;
            return new Vector2(cx + Mathf.Cos(angle) * radius, cy + Mathf.Sin(angle) * radius);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            cornerRadius = Mathf.Max(0f, cornerRadius);
            borderThickness = Mathf.Max(0.5f, borderThickness);
            cornerSegments = Mathf.Clamp(cornerSegments, 2, 24);
            SetVerticesDirty();
        }
#endif
    }
}
