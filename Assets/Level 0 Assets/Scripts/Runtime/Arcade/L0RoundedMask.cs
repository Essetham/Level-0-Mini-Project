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
    public class L0RoundedMask : MaskableGraphic
    {
        public float Radius { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(Radius, rect.width * .5f, rect.height * .5f);
            mesh.AddVert(rect.center, color, Vector2.zero);
            const int steps = 8;
            Vector2[] centers =
            {
                new Vector2(rect.xMax - radius, rect.yMax - radius),
                new Vector2(rect.xMax - radius, rect.yMin + radius),
                new Vector2(rect.xMin + radius, rect.yMin + radius),
                new Vector2(rect.xMin + radius, rect.yMax - radius)
            };
            for (int corner = 0; corner < 4; corner++)
            {
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (90f - corner * 90f - i * 90f / steps) * Mathf.Deg2Rad;
                    mesh.AddVert(centers[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                }
            }
            int count = 4 * (steps + 1);
            for (int i = 0; i < count; i++) mesh.AddTriangle(0, i + 1, (i + 1) % count + 1);
        }
    }
}
