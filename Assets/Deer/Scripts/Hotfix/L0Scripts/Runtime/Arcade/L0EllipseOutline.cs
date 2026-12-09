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
    public class L0EllipseOutline : MaskableGraphic
    {
        public bool Dashed { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 96;
            var rect = rectTransform.rect;
            float rx = rect.width * .5f, ry = rect.height * .5f;
            float thick = 1f * L0UI.Scale;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + new Vector2(dir.x * rx, dir.y * ry), color, Vector2.zero);
                mesh.AddVert(rect.center + new Vector2(dir.x * (rx - thick), dir.y * (ry - thick)), color, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                if (Dashed && (i / 3) % 2 != 0) continue;
                int next = (i + 1) % segments;
                mesh.AddTriangle(i * 2, next * 2, i * 2 + 1);
                mesh.AddTriangle(next * 2, next * 2 + 1, i * 2 + 1);
            }
        }
    }
}
