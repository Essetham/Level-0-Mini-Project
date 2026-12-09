using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo
{
    public class L0ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private Vector3 _base;
        private bool _hover;

        private void Awake() => _base = transform.localScale;

        public void OnPointerDown(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(_base * 0.965f, 0.08f).SetEase(Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(_base * (_hover ? 1.02f : 1f), 0.14f).SetEase(Ease.OutBack);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            transform.DOKill();
            transform.DOScale(_base * 1.02f, 0.12f).SetEase(Ease.OutQuad);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            transform.DOKill();
            transform.DOScale(_base, 0.12f).SetEase(Ease.OutQuad);
        }
    }
}
