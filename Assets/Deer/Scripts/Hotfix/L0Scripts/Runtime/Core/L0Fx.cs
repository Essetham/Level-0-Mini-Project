using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    /// <summary>Scripted interaction effects shared by the L0 screens.</summary>
    public static class L0Fx
    {
        public static void Ripple(RectTransform parent, Vector2 screenPos, Color color)
        {
            var ctx = L0DemoContext.Current;
            var canvas = parent.GetComponentInParent<Canvas>();
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPos,
                    canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out local))
                local = Vector2.zero;

            var go = new GameObject("Ripple", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
            rt.sizeDelta = new Vector2(36f, 36f);
            var img = go.AddComponent<Unity.VectorGraphics.SVGImage>();
            img.sprite = ctx?.Vector("ui.circle");
            img.color = new Color(color.r, color.g, color.b, 0.32f);
            img.raycastTarget = false;
            rt.DOSizeDelta(new Vector2(220f, 220f), 0.45f).SetEase(Ease.OutQuad);
            img.DOFade(0f, 0.45f).SetEase(Ease.OutQuad).OnComplete(() => UnityEngine.Object.Destroy(go));
        }

        public static void GoldBurst(RectTransform parent, Vector2 localPos, int count)
        {
            var ctx = L0DemoContext.Current;
            var flash = new GameObject("GoldFlash", typeof(RectTransform));
            var frt = (RectTransform)flash.transform;
            frt.SetParent(parent, false);
            frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.anchoredPosition = localPos;
            frt.sizeDelta = new Vector2(80f, 80f);
            var fimg = flash.AddComponent<Unity.VectorGraphics.SVGImage>();
            fimg.sprite = ctx?.Vector("ui.circle");
            fimg.color = new Color(1f, 0.86f, 0.4f, 0.45f);
            fimg.raycastTarget = false;
            frt.DOSizeDelta(new Vector2(320f, 320f), 0.5f).SetEase(Ease.OutQuad);
            fimg.DOFade(0f, 0.5f).OnComplete(() => UnityEngine.Object.Destroy(flash));

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("GoldStar", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = localPos;
                rt.sizeDelta = new Vector2(34f, 34f);
                var img = go.AddComponent<Image>();
                img.sprite = ctx?.Sprite("ui.star");
                img.color = new Color(1f, 0.87f, 0.42f, 1f);
                img.raycastTarget = false;
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float dist = UnityEngine.Random.Range(80f, 170f);
                var target = localPos + new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
                float delay = i * 0.02f;
                rt.DOScale(0.35f, 0.55f).SetDelay(delay);
                img.DOFade(0f, 0.55f).SetDelay(delay).OnComplete(() => UnityEngine.Object.Destroy(go));
                rt.DOAnchorPos(target, 0.55f).SetDelay(delay).SetEase(Ease.OutCubic);
            }
        }

        public static void Flip(RectTransform turner, GameObject front, GameObject back, bool showBack,
                                float duration, Action onComplete = null)
        {
            turner.DOKill();
            var seq = DOTween.Sequence();
            seq.Append(turner.DOScaleX(0.02f, duration * 0.5f).SetEase(Ease.InQuad));
            seq.AppendCallback(() =>
            {
                front.SetActive(!showBack);
                back.SetActive(showBack);
            });
            seq.Append(turner.DOScaleX(1f, duration * 0.5f).SetEase(Ease.OutQuad));
            seq.Join(turner.DORotate(new Vector3(0f, 0f, showBack ? 3f : -3f), duration * 0.5f).SetLoops(2, LoopType.Yoyo));
            seq.OnComplete(() => onComplete?.Invoke());
        }

        public static void Fly(RectTransform rt, Vector2 from, Vector2 to, float fromScale, float toScale,
                               float duration, Action onComplete = null)
        {
            rt.DOKill();
            rt.anchoredPosition = from;
            rt.localScale = Vector3.one * fromScale;
            rt.DORotate(new Vector3(0f, 0f, -5f), duration * 0.35f).SetEase(Ease.OutQuad);
            rt.DOAnchorPos(to, duration).SetEase(Ease.OutCubic);
            rt.DOScale(toScale, duration).SetEase(Ease.OutCubic)
              .OnComplete(() => { rt.localRotation = Quaternion.identity; onComplete?.Invoke(); });
        }
    }

}
