using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    public class L0SliderDragSurface : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public L0PopupSliderAnimModule module;
        public MonoBehaviour sliderModule;
        public RectTransform track;
        public RectTransform handle;

        private const int NoActivePointer = -9999;
        private int _activePointerId = NoActivePointer;
        private float _grabOffsetNorm;

        private void Awake()
        {
            if (module == null) module = GetComponentInParent<L0PopupSliderAnimModule>();
            if (sliderModule == null) sliderModule = GetComponentInParent<L0PopupSliderControllerModule>();
            if (track == null) track = transform as RectTransform;
        }

        private void OnDisable()
        {
            CancelActivePointer();
            var slider = ResolveSliderModule();
            if (slider != null) slider.CancelSliderInteraction();
        }

        public void CancelActivePointer()
        {
            _activePointerId = NoActivePointer;
            _grabOffsetNorm = 0f;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (!CanUsePointer(eventData)) return;
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var slider = ResolveSliderModule();
            if (slider == null || !slider.IsSliderActiveAndEnabled || !CanUsePointer(eventData) || _activePointerId != NoActivePointer) return;
            _activePointerId = eventData.pointerId;

            float rawNorm = slider.NormalizeTrackPositionRaw(eventData.position, eventData.pressEventCamera);
            float pointerNorm = Mathf.Clamp01(rawNorm);
            bool pressedHandle = IsHandlePress(eventData);
            if (pressedHandle)
            {
                float handleNorm = slider.GetHandleNormalizedPosition();
                _grabOffsetNorm = rawNorm - handleNorm;
            }
            else
            {
                _grabOffsetNorm = 0f;
            }

            float targetNorm = pressedHandle ? Mathf.Clamp01(rawNorm - _grabOffsetNorm) : pointerNorm;
            slider.HandleSliderPointerDown(targetNorm, rawNorm);
        }

        public void OnDrag(PointerEventData eventData)
        {
            var slider = ResolveSliderModule();
            if (slider == null || !IsActivePointer(eventData)) return;
            float rawNorm = slider.NormalizeTrackPositionRaw(eventData.position, eventData.pressEventCamera);
            float targetNorm = Mathf.Clamp01(rawNorm - _grabOffsetNorm);
            slider.HandleSliderDrag(targetNorm, rawNorm);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            var slider = ResolveSliderModule();
            if (slider == null || !IsActivePointer(eventData)) return;
            float rawNorm = slider.NormalizeTrackPositionRaw(eventData.position, eventData.pressEventCamera);
            float targetNorm = Mathf.Clamp01(rawNorm - _grabOffsetNorm);
            slider.HandleSliderPointerUp(targetNorm);
            _activePointerId = NoActivePointer;
            _grabOffsetNorm = 0f;
        }

        private IL0SliderDragModule ResolveSliderModule()
        {
            if (module != null) return module;
            if (sliderModule is IL0SliderDragModule typed) return typed;
            if (sliderModule == null) sliderModule = GetComponentInParent<L0PopupSliderControllerModule>();
            if (sliderModule is IL0SliderDragModule parentTyped) return parentTyped;
            if (module == null) module = GetComponentInParent<L0PopupSliderAnimModule>();
            return module;
        }

        private bool IsActivePointer(PointerEventData eventData)
        {
            return eventData != null && eventData.pointerId == _activePointerId;
        }

        private static bool CanUsePointer(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return false;
            return eventData.pointerId == -1 || eventData.pointerId >= 0;
        }

        private bool IsHandlePress(PointerEventData eventData)
        {
            if (handle == null || eventData == null) return false;
            GameObject pressed = eventData.pointerPressRaycast.gameObject;
            if (pressed == null) pressed = eventData.pointerCurrentRaycast.gameObject;
            return pressed != null && (pressed == handle.gameObject || pressed.transform.IsChildOf(handle));
        }
    }
}
