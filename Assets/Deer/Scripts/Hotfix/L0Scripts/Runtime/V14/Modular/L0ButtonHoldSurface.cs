using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    public class L0ButtonHoldSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public L0PopupButtonControllerModule module;

        private const int NoActivePointer = -9999;
        private int _activePointerId = NoActivePointer;

        private void Awake()
        {
            if (module == null) module = GetComponentInParent<L0PopupButtonControllerModule>();
        }

        private void OnDisable()
        {
            CancelActivePointer();
            if (module != null) module.CancelPress();
        }

        public void CancelActivePointer()
        {
            _activePointerId = NoActivePointer;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (module == null) module = GetComponentInParent<L0PopupButtonControllerModule>();
            if (module == null || !module.isActiveAndEnabled || !CanUsePointer(eventData) || _activePointerId != NoActivePointer) return;
            _activePointerId = eventData.pointerId;
            module.HandleButtonPointerDown();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (module == null || eventData == null || eventData.pointerId != _activePointerId) return;
            module.HandleButtonPointerUp();
            _activePointerId = NoActivePointer;
        }

        private static bool CanUsePointer(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return false;
            return eventData.pointerId == -1 || eventData.pointerId >= 0;
        }
    }
}
