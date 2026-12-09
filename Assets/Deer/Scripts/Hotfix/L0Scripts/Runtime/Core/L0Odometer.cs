using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    /// <summary>Vertical rolling number used by the star pouch.</summary>
    public class L0Odometer : MonoBehaviour
    {
        private RectTransform _content;
        private float _lineHeight;

        public static L0Odometer Create(Transform parent, float x, float y, float w, float h)
        {
            var bg = L0UI.Img(parent, "Odometer", x, y, w, h, new Color(1f, 0.97f, 0.87f, 0.92f), "ui.rounded.24", true);
            var mask = L0UI.Local(bg.transform, "Mask", 0f, 0f, w, h);
            mask.gameObject.AddComponent<RectMask2D>();
            var content = L0UI.Local(mask, "Content", 0f, 0f, w, h);
            var od = bg.gameObject.AddComponent<L0Odometer>();
            od._content = content;
            od._lineHeight = h * L0UI.Scale;
            return od;
        }

        public void Play(int value)
        {
            _content.DOKill();
            foreach (Transform child in _content) Destroy(child.gameObject);
            int max = Mathf.Clamp(value, 0, 99);
            for (int i = 0; i <= max; i++)
                L0UI.LTxt(_content, "N" + i, i.ToString(), 0f, i * _lineHeight / L0UI.Scale, _content.sizeDelta.x / L0UI.Scale, _lineHeight / L0UI.Scale,
                          22f, L0Colors.Hex("#677b4c"), TextAlignmentOptions.Center, true, false);
            _content.anchoredPosition = Vector2.zero;
            _content.DOAnchorPosY(-max * _lineHeight, 0.9f).SetEase(Ease.OutCubic);
        }
    }
}
