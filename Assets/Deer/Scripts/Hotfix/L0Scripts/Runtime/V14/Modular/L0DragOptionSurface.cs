using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    public interface IL0OptionDragModule
    {
        bool isActiveAndEnabled { get; }
        bool CanDragOption(int optionIndex);
        void HandleOptionPointerDown(int optionIndex, Vector2 screenPosition, Camera eventCamera);
        void HandleOptionDrag(int optionIndex, Vector2 screenPosition, Camera eventCamera);
        void HandleOptionPointerUp(int optionIndex, Vector2 screenPosition, Camera eventCamera);
        void CancelDrag(int optionIndex);
    }

    public class L0DragOptionSurface : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public L0PopupDragControllerModule module;
        public int optionIndex;

        private IL0OptionDragModule _dragOwner;
        private const int NoActivePointer = -9999;
        private int _activePointerId = NoActivePointer;

        public void SetDragOwner(IL0OptionDragModule owner, int index)
        {
            _dragOwner = owner;
            optionIndex = index;
        }

        private IL0OptionDragModule ResolveOwner()
        {
            if (_dragOwner != null) return _dragOwner;
            if (module != null) return module;
            module = GetComponentInParent<L0PopupDragControllerModule>();
            if (module != null) return module;
            _dragOwner = GetComponentInParent<IL0OptionDragModule>();
            return _dragOwner;
        }

        private void Awake()
        {
            ResolveOwner();
        }

        private void OnDisable()
        {
            CancelActivePointer();
            var owner = ResolveOwner();
            if (owner != null) owner.CancelDrag(optionIndex);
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
            var owner = ResolveOwner();
            if (owner == null || !owner.isActiveAndEnabled || !CanUsePointer(eventData) || _activePointerId != NoActivePointer) return;
            if (!owner.CanDragOption(optionIndex)) return;
            _activePointerId = eventData.pointerId;
            owner.HandleOptionPointerDown(optionIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            var owner = ResolveOwner();
            if (owner == null || eventData == null || eventData.pointerId != _activePointerId) return;
            owner.HandleOptionDrag(optionIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            var owner = ResolveOwner();
            if (owner == null || eventData == null || eventData.pointerId != _activePointerId) return;
            owner.HandleOptionPointerUp(optionIndex, eventData.position, eventData.pressEventCamera);
            _activePointerId = NoActivePointer;
        }

        private static bool CanUsePointer(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return false;
            return eventData.pointerId == -1 || eventData.pointerId >= 0;
        }
    }
}
