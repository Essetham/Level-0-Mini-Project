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
    public class L0DoorGuide : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float rx = r.width * .5f;
            float ry = Mathf.Min(rx, r.height * .5f);
            float centerY = r.yMax - ry;
            const int steps = 24;
            mesh.AddVert(new Vector2(r.center.x, r.yMin + r.height * .45f), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMin), color, Vector2.zero);
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI - i * Mathf.PI / steps;
                mesh.AddVert(new Vector2(r.center.x + Mathf.Cos(angle) * rx, centerY + Mathf.Sin(angle) * ry), color, Vector2.zero);
            }
            mesh.AddVert(new Vector2(r.xMax, r.yMin), color, Vector2.zero);
            int count = steps + 3;
            for (int i = 0; i < count; i++) mesh.AddTriangle(0, i + 1, (i + 1) % count + 1);
        }
    }
}
