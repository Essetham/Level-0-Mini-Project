using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0ConcertRay : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            var bottom = color;
            bottom.a = 0f;
            mesh.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, .48f), r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, .52f), r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin, r.yMin), bottom, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}
