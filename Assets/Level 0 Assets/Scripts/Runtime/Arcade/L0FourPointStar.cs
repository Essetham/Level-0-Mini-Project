using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0FourPointStar : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            mesh.AddVert(r.center, color, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.PI * .5f - i * Mathf.PI * .25f;
                float radius = i % 2 == 0 ? .5f : .15f;
                mesh.AddVert(r.center + new Vector2(Mathf.Cos(angle) * r.width * radius,
                    Mathf.Sin(angle) * r.height * radius), color, Vector2.zero);
            }
            for (int i = 0; i < 8; i++) mesh.AddTriangle(0, i + 1, (i + 1) % 8 + 1);
        }
    }
}
