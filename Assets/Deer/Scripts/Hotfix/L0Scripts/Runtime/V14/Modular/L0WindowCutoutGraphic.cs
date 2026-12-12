using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace L0Demo.V14
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class L0WindowCutoutGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        public RectTransform windowTarget;
        public L0WindowBorderGraphic syncFromBorder;
        [Min(0f)] public float innerCornerRadius = 24f;
        [Min(0f)] public float outerCornerRadius = 0f;
        [Range(2, 24)] public int cornerSegments = 12;
        public bool allowClicksThroughWindow = true;
        public Sprite sourceSprite;
        [Min(0.01f)] public float pixelsPerUnitMultiplier = 1f;
        public bool autoFindWindowModuleInParent = true;

        private readonly Vector3[] _worldCorners = new Vector3[4];
        private Rect _cachedOuter;
        private Rect _cachedInner;
        private bool _cachedHasInner;
        private float _cachedInnerR = -1f;
        private float _cachedOuterR = -1f;
        private bool _hasCache;

        public override Texture mainTexture => sourceSprite != null ? sourceSprite.texture : base.mainTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            Canvas.willRenderCanvases += SyncWindowBounds;
            _hasCache = false;
            SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            Canvas.willRenderCanvases -= SyncWindowBounds;
            base.OnDisable();
        }

        private bool ResolveEffectiveTarget(out RectTransform target, out float innerRadius, out bool clickThrough)
        {
            target = null;
            innerRadius = Mathf.Max(0f, innerCornerRadius);
            clickThrough = allowClicksThroughWindow;

            if (windowTarget != null && windowTarget.gameObject.activeInHierarchy)
            {
                target = windowTarget;
                innerRadius = syncFromBorder != null ? Mathf.Max(0f, syncFromBorder.cornerRadius) : Mathf.Max(0f, innerCornerRadius);
                return true;
            }

            if (!autoFindWindowModuleInParent) return false;

            var host = GetComponentInParent<L0PopupTemplateController>();
            if (host == null) return false;
            Transform searchRoot = host.contentRoot != null ? host.contentRoot : host.transform;
            var modules = searchRoot.GetComponentsInChildren<L0PopupWindowModule>(false);
            for (int i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (module == null || !module.isActiveAndEnabled) continue;
                target = module.WindowTargetRect;
                innerRadius = module.EffectiveCornerRadius;
                clickThrough = allowClicksThroughWindow && module.AllowClicksThroughWindow;
                return target != null && target.gameObject.activeInHierarchy;
            }
            return false;
        }

        private void SyncWindowBounds()
        {
            if (!isActiveAndEnabled) return;
            Rect outer = rectTransform.rect;
            ResolveEffectiveTarget(out RectTransform target, out float rIn, out bool _);
            Rect inner = default;
            bool hasInner = target != null && TryGetClampedInnerRect(outer, target, out inner);
            float rOut = Mathf.Max(0f, outerCornerRadius);
            if (_hasCache &&
                Approximately(_cachedOuter, outer) &&
                _cachedHasInner == hasInner &&
                (!_cachedHasInner || Approximately(_cachedInner, inner)) &&
                Mathf.Abs(_cachedInnerR - rIn) <= 0.05f &&
                Mathf.Abs(_cachedOuterR - rOut) <= 0.05f)
                return;

            _cachedOuter = outer;
            _cachedInner = inner;
            _cachedHasInner = hasInner;
            _cachedInnerR = rIn;
            _cachedOuterR = rOut;
            _hasCache = true;
            SetVerticesDirty();
        }

        private bool TryGetClampedInnerRect(Rect outer, RectTransform target, out Rect clamped)
        {
            clamped = default;
            if (target == null || !target.gameObject.activeInHierarchy) return false;

            target.GetWorldCorners(_worldCorners);
            Vector3 first = rectTransform.InverseTransformPoint(_worldCorners[0]);
            float minX = first.x;
            float maxX = first.x;
            float minY = first.y;
            float maxY = first.y;
            for (int i = 1; i < 4; i++)
            {
                Vector3 local = rectTransform.InverseTransformPoint(_worldCorners[i]);
                minX = Mathf.Min(minX, local.x);
                maxX = Mathf.Max(maxX, local.x);
                minY = Mathf.Min(minY, local.y);
                maxY = Mathf.Max(maxY, local.y);
            }

            minX = Mathf.Max(minX, outer.xMin);
            maxX = Mathf.Min(maxX, outer.xMax);
            minY = Mathf.Max(minY, outer.yMin);
            maxY = Mathf.Min(maxY, outer.yMax);
            clamped = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return clamped.width > 0.5f && clamped.height > 0.5f;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect outer = sourceSprite != null ? GetDrawingRect() : rectTransform.rect;
            if (outer.width <= 0.01f || outer.height <= 0.01f) return;

            ResolveEffectiveTarget(out RectTransform target, out float configuredInnerRadius, out bool _);
            Rect inner = default;
            bool hasInner = target != null && TryGetClampedInnerRect(outer, target, out inner);
            float innerR = hasInner ? Mathf.Clamp(configuredInnerRadius, 0f, Mathf.Min(inner.width, inner.height) * 0.5f) : 0f;

            if (sourceSprite != null)
            {
                PopulateSlicedSprite(vh, outer, hasInner, inner, innerR);
                return;
            }

            PopulateSolidCutout(vh, outer, hasInner, inner, innerR);
        }

        private Rect GetDrawingRect()
        {
            var c = canvas;
            if (c != null && c.pixelPerfect)
                return RectTransformUtility.PixelAdjustRect(rectTransform, c);
            return rectTransform.rect;
        }

        private void PopulateSolidCutout(VertexHelper vh, Rect outer, bool hasInner, Rect inner, float innerR)
        {
            int segments = Mathf.Clamp(cornerSegments, 2, 24);
            int count = 4 * (segments + 1);
            float outerR = Mathf.Clamp(outerCornerRadius, 0f, Mathf.Min(outer.width, outer.height) * 0.5f);
            if (!hasInner)
            {
                AddSolidRoundedRect(vh, outer, outerR, segments, count);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Vector2 outerPoint = GetRoundedRectPerimeterPoint(outer, outerR, i, segments);
                Vector2 innerPoint = GetRoundedRectPerimeterPoint(inner, innerR, i, segments);
                if (outerR > 0f) innerPoint = ClampInsideRoundedRect(innerPoint, outer, outerR);
                AddVertex(vh, outerPoint, Vector2.zero);
                AddVertex(vh, innerPoint, Vector2.zero);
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

        private void PopulateSlicedSprite(VertexHelper vh, Rect outer, bool hasInner, Rect inner, float innerR)
        {
            Vector4 outerUV = DataUtility.GetOuterUV(sourceSprite);
            Vector4 innerUV = DataUtility.GetInnerUV(sourceSprite);
            float referencePixelsPerUnit = canvas != null ? canvas.referencePixelsPerUnit : 100f;
            float multipliedPpu = (sourceSprite.pixelsPerUnit / Mathf.Max(0.01f, referencePixelsPerUnit)) * Mathf.Max(0.01f, pixelsPerUnitMultiplier);
            Vector4 border = GetAdjustedBorders(sourceSprite.border / Mathf.Max(0.01f, multipliedPpu), outer);

            float[] xs =
            {
                outer.xMin,
                outer.xMin + border.x,
                outer.xMax - border.z,
                outer.xMax
            };
            float[] ys =
            {
                outer.yMin,
                outer.yMin + border.y,
                outer.yMax - border.w,
                outer.yMax
            };
            float[] us = { outerUV.x, innerUV.x, innerUV.z, outerUV.z };
            float[] vs = { outerUV.y, innerUV.y, innerUV.w, outerUV.w };

            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    Rect cellRect = Rect.MinMaxRect(xs[x], ys[y], xs[x + 1], ys[y + 1]);
                    Rect cellUV = Rect.MinMaxRect(us[x], vs[y], us[x + 1], vs[y + 1]);
                    EmitSlicedCell(vh, cellRect, cellUV, hasInner, inner, innerR);
                }
            }
        }

        private static Vector4 GetAdjustedBorders(Vector4 border, Rect rect)
        {
            if (border.x + border.z > rect.width)
            {
                float scale = rect.width / Mathf.Max(0.0001f, border.x + border.z);
                border.x *= scale;
                border.z *= scale;
            }
            if (border.y + border.w > rect.height)
            {
                float scale = rect.height / Mathf.Max(0.0001f, border.y + border.w);
                border.y *= scale;
                border.w *= scale;
            }
            return border;
        }

        private void EmitSlicedCell(VertexHelper vh, Rect cellRect, Rect cellUV, bool hasInner, Rect inner, float innerR)
        {
            if (cellRect.width <= 0.001f || cellRect.height <= 0.001f) return;
            if (!hasInner || !RectsOverlap(cellRect, inner))
            {
                EmitUvQuad(vh, cellRect, cellRect, cellUV);
                return;
            }

            Rect hole = Intersect(cellRect, inner);

            EmitUvQuad(vh, Rect.MinMaxRect(cellRect.xMin, cellRect.yMin, hole.xMin, cellRect.yMax), cellRect, cellUV);
            EmitUvQuad(vh, Rect.MinMaxRect(hole.xMax, cellRect.yMin, cellRect.xMax, cellRect.yMax), cellRect, cellUV);
            EmitUvQuad(vh, Rect.MinMaxRect(hole.xMin, cellRect.yMin, hole.xMax, hole.yMin), cellRect, cellUV);
            EmitUvQuad(vh, Rect.MinMaxRect(hole.xMin, hole.yMax, hole.xMax, cellRect.yMax), cellRect, cellUV);

            if (innerR > 0.01f)
            {
                int segments = Mathf.Clamp(cornerSegments, 2, 24);
                for (int corner = 0; corner < 4; corner++)
                    EmitCornerSpandrels(vh, cellRect, cellUV, inner, innerR, corner, segments);
            }
        }

        private void EmitCornerSpandrels(VertexHelper vh, Rect cellRect, Rect cellUV, Rect inner, float radius, int corner, int segments)
        {
            GetCornerArc(inner, radius, corner, out Vector2 sharpCorner, out Vector2 center, out float startAngle, out float endAngle);
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.Lerp(startAngle, endAngle, i / (float)segments) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(startAngle, endAngle, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                var triangle = new List<Vector2> { sharpCorner, p0, p1 };
                var clipped = ClipPolygonToRect(triangle, cellRect);
                if (clipped.Count < 3) continue;
                for (int t = 1; t < clipped.Count - 1; t++)
                    AddUvTriangle(vh, clipped[0], clipped[t], clipped[t + 1], cellRect, cellUV);
            }
        }

        private static void GetCornerArc(Rect inner, float radius, int corner, out Vector2 sharpCorner, out Vector2 center, out float startAngle, out float endAngle)
        {
            switch (corner)
            {
                case 0:
                    sharpCorner = new Vector2(inner.xMax, inner.yMax);
                    center = new Vector2(inner.xMax - radius, inner.yMax - radius);
                    startAngle = 90f;
                    endAngle = 0f;
                    break;
                case 1:
                    sharpCorner = new Vector2(inner.xMax, inner.yMin);
                    center = new Vector2(inner.xMax - radius, inner.yMin + radius);
                    startAngle = 0f;
                    endAngle = -90f;
                    break;
                case 2:
                    sharpCorner = new Vector2(inner.xMin, inner.yMin);
                    center = new Vector2(inner.xMin + radius, inner.yMin + radius);
                    startAngle = -90f;
                    endAngle = -180f;
                    break;
                default:
                    sharpCorner = new Vector2(inner.xMin, inner.yMax);
                    center = new Vector2(inner.xMin + radius, inner.yMax - radius);
                    startAngle = 180f;
                    endAngle = 90f;
                    break;
            }
        }

        private void EmitUvQuad(VertexHelper vh, Rect quadRect, Rect cellRect, Rect cellUV)
        {
            if (quadRect.width <= 0.001f || quadRect.height <= 0.001f) return;
            int start = vh.currentVertCount;
            AddVertex(vh, new Vector2(quadRect.xMin, quadRect.yMin), UvFor(cellRect, cellUV, new Vector2(quadRect.xMin, quadRect.yMin)));
            AddVertex(vh, new Vector2(quadRect.xMax, quadRect.yMin), UvFor(cellRect, cellUV, new Vector2(quadRect.xMax, quadRect.yMin)));
            AddVertex(vh, new Vector2(quadRect.xMax, quadRect.yMax), UvFor(cellRect, cellUV, new Vector2(quadRect.xMax, quadRect.yMax)));
            AddVertex(vh, new Vector2(quadRect.xMin, quadRect.yMax), UvFor(cellRect, cellUV, new Vector2(quadRect.xMin, quadRect.yMax)));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private void AddUvTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Rect cellRect, Rect cellUV)
        {
            int start = vh.currentVertCount;
            AddVertex(vh, a, UvFor(cellRect, cellUV, a));
            AddVertex(vh, b, UvFor(cellRect, cellUV, b));
            AddVertex(vh, c, UvFor(cellRect, cellUV, c));
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static Vector2 UvFor(Rect cellRect, Rect cellUV, Vector2 point)
        {
            float tx = cellRect.width > 0.0001f ? Mathf.InverseLerp(cellRect.xMin, cellRect.xMax, point.x) : 0f;
            float ty = cellRect.height > 0.0001f ? Mathf.InverseLerp(cellRect.yMin, cellRect.yMax, point.y) : 0f;
            return new Vector2(Mathf.Lerp(cellUV.xMin, cellUV.xMax, tx), Mathf.Lerp(cellUV.yMin, cellUV.yMax, ty));
        }

        private static List<Vector2> ClipPolygonToRect(List<Vector2> input, Rect rect)
        {
            List<Vector2> output = input;
            output = ClipPolygonEdge(output, rect, 0);
            output = ClipPolygonEdge(output, rect, 1);
            output = ClipPolygonEdge(output, rect, 2);
            output = ClipPolygonEdge(output, rect, 3);
            return output;
        }

        private static List<Vector2> ClipPolygonEdge(List<Vector2> input, Rect rect, int edge)
        {
            var output = new List<Vector2>();
            if (input == null || input.Count == 0) return output;
            for (int i = 0; i < input.Count; i++)
            {
                Vector2 current = input[i];
                Vector2 previous = input[(i + input.Count - 1) % input.Count];
                bool currentInside = IsInsideClipEdge(current, rect, edge);
                bool previousInside = IsInsideClipEdge(previous, rect, edge);
                if (currentInside != previousInside)
                    output.Add(IntersectClipEdge(previous, current, rect, edge));
                if (currentInside)
                    output.Add(current);
            }
            return output;
        }

        private static bool IsInsideClipEdge(Vector2 p, Rect rect, int edge)
        {
            const float eps = 0.0001f;
            switch (edge)
            {
                case 0: return p.x >= rect.xMin - eps;
                case 1: return p.x <= rect.xMax + eps;
                case 2: return p.y >= rect.yMin - eps;
                default: return p.y <= rect.yMax + eps;
            }
        }

        private static Vector2 IntersectClipEdge(Vector2 a, Vector2 b, Rect rect, int edge)
        {
            float denominator;
            switch (edge)
            {
                case 0:
                case 1:
                    denominator = b.x - a.x;
                    if (Mathf.Abs(denominator) <= 0.000001f) return a;
                    float tx = ((edge == 0 ? rect.xMin : rect.xMax) - a.x) / denominator;
                    return Vector2.LerpUnclamped(a, b, Mathf.Clamp01(tx));
                default:
                    denominator = b.y - a.y;
                    if (Mathf.Abs(denominator) <= 0.000001f) return a;
                    float ty = ((edge == 2 ? rect.yMin : rect.yMax) - a.y) / denominator;
                    return Vector2.LerpUnclamped(a, b, Mathf.Clamp01(ty));
            }
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            ResolveEffectiveTarget(out RectTransform target, out float radius, out bool clickThrough);
            if (!clickThrough || target == null) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, eventCamera, out Vector2 local)) return true;
            if (!TryGetClampedInnerRect(rectTransform.rect, target, out Rect inner)) return true;
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(inner.width, inner.height) * 0.5f);
            return !IsPointInsideRoundedRect(local, inner, radius);
        }

        private void AddSolidRoundedRect(VertexHelper vh, Rect rect, float radius, int segments, int count)
        {
            Vector2 center = rect.center;
            AddVertex(vh, center, Vector2.zero);
            for (int i = 0; i < count; i++)
                AddVertex(vh, GetRoundedRectPerimeterPoint(rect, radius, i, segments), Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vh.AddTriangle(0, i + 1, next + 1);
            }
        }

        private void AddVertex(VertexHelper vh, Vector2 position, Vector2 uv)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = position;
            vertex.uv0 = uv;
            vh.AddVert(vertex);
        }

        private static bool RectsOverlap(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.001f && a.xMax > b.xMin + 0.001f &&
                   a.yMin < b.yMax - 0.001f && a.yMax > b.yMin + 0.001f;
        }

        private static Rect Intersect(Rect a, Rect b)
        {
            return Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
                                   Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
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

        private static Vector2 ClampInsideRoundedRect(Vector2 point, Rect rect, float radius)
        {
            point.x = Mathf.Clamp(point.x, rect.xMin, rect.xMax);
            point.y = Mathf.Clamp(point.y, rect.yMin, rect.yMax);
            if (radius <= 0.001f) return point;
            float cx = Mathf.Clamp(point.x, rect.xMin + radius, rect.xMax - radius);
            float cy = Mathf.Clamp(point.y, rect.yMin + radius, rect.yMax - radius);
            Vector2 delta = point - new Vector2(cx, cy);
            float distance = delta.magnitude;
            if (distance <= radius) return point;
            return new Vector2(cx, cy) + delta / distance * radius;
        }

        private static bool IsPointInsideRoundedRect(Vector2 point, Rect rect, float radius)
        {
            if (!rect.Contains(point)) return false;
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (radius <= 0.001f) return true;
            float cx = Mathf.Clamp(point.x, rect.xMin + radius, rect.xMax - radius);
            float cy = Mathf.Clamp(point.y, rect.yMin + radius, rect.yMax - radius);
            Vector2 delta = point - new Vector2(cx, cy);
            return delta.sqrMagnitude <= radius * radius + 0.0001f;
        }

        private static bool Approximately(Rect a, Rect b)
        {
            return Mathf.Abs(a.xMin - b.xMin) <= 0.05f &&
                   Mathf.Abs(a.yMin - b.yMin) <= 0.05f &&
                   Mathf.Abs(a.xMax - b.xMax) <= 0.05f &&
                   Mathf.Abs(a.yMax - b.yMax) <= 0.05f;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            innerCornerRadius = Mathf.Max(0f, innerCornerRadius);
            outerCornerRadius = Mathf.Max(0f, outerCornerRadius);
            cornerSegments = Mathf.Clamp(cornerSegments, 2, 24);
            pixelsPerUnitMultiplier = Mathf.Max(0.01f, pixelsPerUnitMultiplier);
            SetVerticesDirty();
        }
#endif
    }
}
