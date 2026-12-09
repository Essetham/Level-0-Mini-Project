using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0BalloonRing : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 48;
            float outer = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            float inner = Mathf.Max(0, outer - 5f * L0UI.Scale);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(direction * outer, color, Vector2.zero);
                mesh.AddVert(direction * inner, color, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                mesh.AddTriangle(i * 2, next * 2, i * 2 + 1);
                mesh.AddTriangle(next * 2, next * 2 + 1, i * 2 + 1);
            }
        }
    }
}
