using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Parcel delivery / unboxing burst used by the Library screen.</summary>
    public static class L0V14Parcel
    {
        public static void Show(L0DemoContext ctx, RectTransform parent, int unit, Action onDone = null)
        {
            var overlay = L0UI.Full(parent, "ParcelOverlay");
            L0UI.FullImg(overlay, "Dim", new Color(0.16f, 0.21f, 0.17f, 0.55f));

            var card = L0UI.Node(overlay, "Parcel", 362f, 244f, 300f, 280f);
            L0UI.FullImg(card, "Box", new Color(0.78f, 0.62f, 0.44f, 1f), "ui.rounded.18", true);
            var lid = L0UI.FullImg(card, "Lid", new Color(0.72f, 0.55f, 0.38f, 1f), "ui.rounded.18", true).rectTransform;
            lid.anchorMin = new Vector2(0f, 0.62f);
            lid.anchorMax = Vector2.one;
            lid.offsetMin = Vector2.zero;
            lid.offsetMax = Vector2.zero;
            var tape = L0UI.FullImg(card, "Tape", new Color(0.93f, 0.87f, 0.72f, 1f)).rectTransform;
            tape.anchorMin = new Vector2(0.42f, 0f);
            tape.anchorMax = new Vector2(0.58f, 1f);
            tape.offsetMin = Vector2.zero;
            tape.offsetMax = Vector2.zero;

            var label = L0UI.LTxt(card, "Label", ctx.Text("Tap to open", "点一下打开"), 0f, 300f, 300f, 40f, 20f, L0Colors.Ink, TextAlignmentOptions.Center, true);

            var btn = overlay.gameObject.GetOrAdd<UIButtonSuper>();
            btn.transition = Selectable.Transition.None;
            var dim = overlay.Find("Dim") as RectTransform;
            if (dim != null) btn.targetGraphic = dim.GetComponent<Image>();

            bool opened = false;
            btn.onClick.AddListener(() =>
            {
                if (opened) return;
                opened = true;
                card.DOKill();
                card.DOShakePosition(0.35f, 12f, 18, 90f, false, true)
                    .OnComplete(() => Burst(ctx, overlay, card, label, unit, onDone));
            });
            card.DOShakeRotation(0.6f, new Vector3(0f, 0f, 2.2f), 8, 90f).SetLoops(-1);
        }

        private static void Burst(L0DemoContext ctx, RectTransform overlay, RectTransform card, TMP_Text label, int unit, Action onDone)
        {
            card.DOKill();
            if (label != null) label.text = ctx.Text("Surprise!", "惊喜！");

            var burst = L0UI.Node(overlay, "Burst", 362f, 244f, 300f, 280f);
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI * 2f / 10f;
                var star = L0UI.LImg(burst, "Star" + i, 140f, 130f, 26f, 26f, L0Colors.GoldBright, "ui.icon.star", false, true);
                var rt = (RectTransform)star.transform;
                rt.DOAnchorPos(new Vector2(Mathf.Cos(angle) * 150f, Mathf.Sin(angle) * 130f), 0.55f).SetEase(Ease.OutQuad);
                star.DOFade(0f, 0.55f).SetEase(Ease.InQuad);
            }
            card.DOScale(1.15f, 0.18f).SetEase(Ease.OutBack);
            card.gameObject.GetOrAdd<CanvasGroup>().DOFade(0f, 0.4f).SetDelay(0.25f);

            if (ctx.State != null)
            {
                if (ctx.State.parcelOpened == null || unit < 0 || unit >= ctx.State.parcelOpened.Length)
                    ctx.State.parcelOpened = new bool[L0Data.UnitCount];
                ctx.State.parcelOpened[unit] = true;
                ctx.State.totalStars += 1;
                if (ctx.State.unitStars != null && unit >= 0 && unit < ctx.State.unitStars.Length)
                    ctx.State.unitStars[unit] = Mathf.Min(10, ctx.State.unitStars[unit] + 1);
                ctx.Save();
            }

            overlay.DOScale(1f, 0.01f).OnComplete(() =>
            {
                UnityEngine.Object.Destroy(overlay.gameObject);
                onDone?.Invoke();
            });
        }
    }
}
