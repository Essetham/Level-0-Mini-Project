using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0ToyDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public L0GameTeddy game;
        public string toyId;

        private RectTransform _rt;
        private RectTransform _dragLayer;
        private Canvas _canvas;
        private Vector2 _home;
        private Vector3 _grabOffset;

        public RectTransform Rect => _rt;
        public Vector2 Home => _home;
        public bool IsDragging { get; private set; }

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
        }

        public void SetHome(Vector2 home) => _home = home;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (game != null && game.CanDrag(toyId)) game.OnToyPointerDown(toyId);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (game == null || !game.CanDrag(toyId)) return;
            IsDragging = true;
            game.OnToyPointerDown(toyId);
            if (_rt == null) _rt = (RectTransform)transform;
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>();
            _dragLayer = game.DragLayer;
            _rt.SetParent(_dragLayer, true);
            _rt.SetAsLastSibling();
            var cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, eventData.position, cam, out var world))
                _grabOffset = _rt.position - world;
            _rt.DOScale(1.08f, 0.12f).SetLink(gameObject);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (game == null || !game.CanDrag(toyId)) return;
            var cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, eventData.position, cam, out var world))
                _rt.position = world + _grabOffset;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            IsDragging = false;
            if (game == null) return;
            if (!game.CanDrag(toyId))
            {
                if (_dragLayer != null)
                {
                    _rt.SetParent(_dragLayer, true);
                    _rt.anchoredPosition = _home;
                    _rt.localScale = Vector3.one;
                }
                return;
            }
            _rt.DOScale(1f, 0.1f).SetLink(gameObject);
            game.OnToyDropped(this, eventData.position);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (game != null) game.SelectToy(this);
        }

        public void ReturnHome()
        {
            if (_dragLayer == null && game != null) _dragLayer = game.DragLayer;
            if (_dragLayer == null) return;
            _rt.SetParent(_dragLayer, true);
            _rt.DOAnchorPos(_home, 0.22f).SetEase(Ease.OutCubic).SetLink(gameObject);
            _rt.DOScale(1f, 0.18f).SetLink(gameObject);
        }
    }
}
