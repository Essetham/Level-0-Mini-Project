using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    public class L0DragOptionSurface : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public L0PopupDragControllerModule module;
        public int optionIndex;

        private const int NoActivePointer = -9999;
        private int _activePointerId = NoActivePointer;

        private void Awake()
        {
            if (module == null) module = GetComponentInParent<L0PopupDragControllerModule>();
        }

        private void OnDisable()
        {
            CancelActivePointer();
            if (module != null) module.CancelDrag(optionIndex);
        }

        public void CancelActivePointer()
        {
            _activePointerId = NoActivePointer;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (!CanUsePointer(eventData)) return;
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (module == null) module = GetComponentInParent<L0PopupDragControllerModule>();
            if (module == null || !module.isActiveAndEnabled || !CanUsePointer(eventData) || _activePointerId != NoActivePointer) return;
            if (!module.CanDragOption(optionIndex)) return;
            _activePointerId = eventData.pointerId;
            module.HandleOptionPointerDown(optionIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (module == null || eventData == null || eventData.pointerId != _activePointerId) return;
            module.HandleOptionDrag(optionIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (module == null || eventData == null || eventData.pointerId != _activePointerId) return;
            module.HandleOptionPointerUp(optionIndex, eventData.position, eventData.pressEventCamera);
            _activePointerId = NoActivePointer;
        }

        private static bool CanUsePointer(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return false;
            return eventData.pointerId == -1 || eventData.pointerId >= 0;
        }
    }
}
