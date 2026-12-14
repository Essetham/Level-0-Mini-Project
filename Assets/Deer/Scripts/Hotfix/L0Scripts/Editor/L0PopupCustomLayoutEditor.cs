using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    /// <summary>
    /// Edit-mode helpers for custom (free) popup layout: resize children with a pinned
    /// opposite corner and fit panel/content tightly around the union of direct children.
    /// </summary>
    public static class L0PopupCustomLayoutEditor
    {
        public const float MinChildSize = 16f;
        private const float Epsilon = 0.01f;

        public class ChildSnapshot
        {
            public RectTransform rt;
            public Vector3 worldPivot;
            public Vector2 sizeDelta;
            public Vector2 rectSize;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public Vector3[] corners = new Vector3[4];
        }

        public static List<ChildSnapshot> SnapshotChildren(RectTransform contentRoot)
        {
            var list = new List<ChildSnapshot>();
            if (contentRoot == null) return list;
            for (int i = 0; i < contentRoot.childCount; i++)
            {
                var childRt = contentRoot.GetChild(i) as RectTransform;
                if (childRt == null) continue;
                var snap = new ChildSnapshot
                {
                    rt = childRt,
                    worldPivot = childRt.position,
                    sizeDelta = childRt.sizeDelta,
                    rectSize = childRt.rect.size,
                    anchorMin = childRt.anchorMin,
                    anchorMax = childRt.anchorMax
                };
                childRt.GetWorldCorners(snap.corners);
                list.Add(snap);
            }
            return list;
        }

        /// <summary>
        /// Resize a child rect so the dragged corner follows the world delta while the
        /// opposite corner stays pinned in world space. Returns true when size changed.
        /// </summary>
        public static bool ResizeChildWithPinnedCorner(RectTransform childRt, int cornerIndex, Vector3 worldDelta)
        {
            if (childRt == null) return false;
            int opposite = (cornerIndex + 2) % 4;
            var before = new Vector3[4];
            childRt.GetWorldCorners(before);
            Vector3 pinnedWorld = before[opposite];

            // world delta in the child's own local basis (rotation/scale aware)
            Vector3 localDelta = childRt.worldToLocalMatrix.MultiplyVector(worldDelta);
            // GetWorldCorners order: 0=bottom-left, 1=top-left, 2=top-right, 3=bottom-right
            float signX = (cornerIndex == 0 || cornerIndex == 1) ? -1f : 1f;
            float signY = (cornerIndex == 0 || cornerIndex == 3) ? -1f : 1f;

            Rect rect = childRt.rect;
            float newW = Mathf.Max(MinChildSize, rect.width + signX * localDelta.x);
            float newH = Mathf.Max(MinChildSize, rect.height + signY * localDelta.y);
            if (Mathf.Abs(newW - rect.width) < Epsilon && Mathf.Abs(newH - rect.height) < Epsilon)
                return false;

            childRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, newW);
            childRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newH);

            // re-pin the opposite corner in world space via explicit anchored position delta
            var after = new Vector3[4];
            childRt.GetWorldCorners(after);
            Vector3 worldShift = pinnedWorld - after[opposite];
            var parent = childRt.parent as RectTransform;
            if (parent != null)
            {
                parent.ForceUpdateRectTransforms();
                Vector3 desiredWorld = childRt.position + worldShift;
                Vector3 targetLocal = parent.InverseTransformPoint(desiredWorld);
                Vector3 delta = targetLocal - childRt.localPosition;
                childRt.anchoredPosition3D += delta;
            }
            else childRt.position += worldShift;
            return true;
        }

        /// <summary>
        /// Fit panel + content around the union of active direct children of contentRoot.
        /// Children keep their world positions; panel grows/shrinks symmetrically about its
        /// pivot; content becomes the tight union rect. Returns true when anything changed.
        /// </summary>
        public static bool FitToChildren(L0PopupTemplateController ctrl)
        {
            if (ctrl == null || ctrl.panelRoot == null || ctrl.contentRoot == null) return false;
            if (ctrl.config == null || !ctrl.config.useCustomLayout) return false;

            var panel = ctrl.panelRoot;
            var content = ctrl.contentRoot;
            var layout = ctrl.layout;

            var snaps = SnapshotChildren(content);
            if (snaps.Count == 0) return false;

            // union of ACTIVE child world corners in panel-local space (inactive are
            // still snapshotted/restored so reactivation never loses placement)
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var snap in snaps)
            {
                if (!snap.rt.gameObject.activeSelf) continue;
                foreach (var c in snap.corners)
                {
                    Vector3 lp = panel.InverseTransformPoint(c);
                    minX = Mathf.Min(minX, lp.x); maxX = Mathf.Max(maxX, lp.x);
                    minY = Mathf.Min(minY, lp.y); maxY = Mathf.Max(maxY, lp.y);
                }
            }
            var unionMin = new Vector2(minX, minY);
            var unionMax = new Vector2(maxX, maxY);
            if (minX > maxX) return false; // no active children
            Vector2 unionSize = unionMax - unionMin;
            if (unionSize.x < 1f || unionSize.y < 1f) return false;

            // required panel size: union must fit inside the renderable area on each signed side
            float padX = layout.horizontalPadding;
            float padBottom = layout.bottomPadding;
            float chromeTop = layout.headerInset + layout.headerHeight + layout.waveHeight + layout.topContentPadding;
            Vector2 pivot = panel.pivot;

            float needW;
            if (pivot.x > 0.02f && pivot.x < 0.98f)
                needW = Mathf.Max((padX - unionMin.x) / pivot.x, (unionMax.x + padX) / (1f - pivot.x));
            else
                needW = unionSize.x + padX * 2f;
            float needH;
            if (pivot.y > 0.02f && pivot.y < 0.98f)
                needH = Mathf.Max((padBottom - unionMin.y) / pivot.y, (unionMax.y + chromeTop) / (1f - pivot.y));
            else
                needH = unionSize.y + padBottom + chromeTop;
            needW = Mathf.Max(needW, layout.minWidth, unionSize.x + padX * 2f);
            needH = Mathf.Max(needH, unionSize.y + padBottom + chromeTop);

            Vector2 curPanel = panel.rect.size;
            Vector2 curContent = content.rect.size;

            // content target: tight union rect in panel-local space
            Vector2 contentSize = new Vector2(Mathf.Max(10.1f, unionSize.x), Mathf.Max(10.1f, unionSize.y));
            Vector2 pivotLocal = unionMin + unionSize * content.pivot;
            Vector3 targetContentPos = panel.TransformPoint(new Vector3(pivotLocal.x, pivotLocal.y, 0f));

            // coalesce no-op fits: nothing written when panel/content already match
            bool panelChanged = Mathf.Abs(needW - curPanel.x) > Epsilon || Mathf.Abs(needH - curPanel.y) > Epsilon;
            bool contentChanged = Mathf.Abs(contentSize.x - curContent.x) > Epsilon || Mathf.Abs(contentSize.y - curContent.y) > Epsilon ||
                                  (targetContentPos - content.position).sqrMagnitude > Epsilon * Epsilon;
            if (!panelChanged && !contentChanged) return false;

            if (panelChanged)
            {
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, needW);
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, needH);
            }
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentSize.x);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentSize.y);
            panel.ForceUpdateRectTransforms();
            {
                Vector3 targetLocal = panel.InverseTransformPoint(targetContentPos);
                Vector3 cdelta = targetLocal - content.localPosition;
                content.anchoredPosition3D += cdelta;
            }

            // restore children: stretched anchors must not grow with the resized parent,
            // world pivots return to their snapshot positions (a common translation)
            foreach (var snap in snaps)
            {
                var childRt = snap.rt;
                if (childRt == null) continue;
                // stretched anchors: restore the old actual rect dimensions so children
                // don't grow with the resized content parent
                if (Mathf.Abs(snap.anchorMax.x - snap.anchorMin.x) > Epsilon)
                    childRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, snap.rectSize.x);
                if (Mathf.Abs(snap.anchorMax.y - snap.anchorMin.y) > Epsilon)
                    childRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, snap.rectSize.y);
                var parentRt = childRt.parent as RectTransform;
                if (parentRt != null)
                {
                    parentRt.ForceUpdateRectTransforms();
                    Vector3 targetLocal = parentRt.InverseTransformPoint(snap.worldPivot);
                    childRt.anchoredPosition3D += targetLocal - childRt.localPosition;
                }
                else childRt.position += snap.worldPivot - childRt.position;
            }

            return true;
        }

    }
}
