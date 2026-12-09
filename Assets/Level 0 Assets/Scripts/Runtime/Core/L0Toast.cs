using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0Toast : MonoBehaviour
    {
        private CanvasGroup _group;
        private TextMeshProUGUI _text;
        private RectTransform _rt;
        private Sequence _seq;

        public static L0Toast Create(Transform parent, TMP_FontAsset font)
        {
            var rt = L0UI.Node(parent, "Toast", 312, 672, 400, 52);
            var go = rt.gameObject;
            var bg = go.GetOrAdd<Image>();
            var sprite = L0DemoContext.Current?.Sprite("ui.rounded.18");
            if (sprite != null)
            {
                bg.sprite = sprite;
                bg.type = Image.Type.Sliced;
            }
            bg.color = new Color(0.16f, 0.22f, 0.16f, 0.92f);
            bg.raycastTarget = false;
            var group = L0UI.Group(go);
            group.alpha = 0;
            group.blocksRaycasts = false;
            group.interactable = false;
            var text = L0UI.FullTxt(rt, "Text", "", 13, new Color(1f, 0.97f, 0.86f), TextAlignmentOptions.Center, false, true);
            text.rectTransform.offsetMin = new Vector2(16, 0);
            text.rectTransform.offsetMax = new Vector2(-16, 0);
            var toast = go.GetOrAdd<L0Toast>();
            toast._group = group;
            toast._text = text;
            toast._rt = rt;
            return toast;
        }

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _text.text = message;
            _seq?.Kill();
            _group.alpha = 0;
            _rt.anchoredPosition = new Vector2(_rt.anchoredPosition.x, (672 + 26 - 384) * L0UI.Scale - 24);
            _seq = DOTween.Sequence();
            _seq.Append(_group.DOFade(1f, 0.18f));
            _seq.Join(_rt.DOAnchorPosY(_rt.anchoredPosition.y + 24, 0.22f).SetEase(Ease.OutQuad));
            _seq.AppendInterval(1.5f);
            _seq.Append(_group.DOFade(0f, 0.22f));
        }
    }
}
