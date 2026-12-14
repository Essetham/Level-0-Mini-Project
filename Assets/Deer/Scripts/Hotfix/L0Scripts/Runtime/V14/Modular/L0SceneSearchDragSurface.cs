using UnityEngine;
using UnityEngine.EventSystems;

namespace L0Demo.V14
{
    /// <summary>
    /// Drag surface for the scene-search magnifier dock handle. Owns a single pointer
    /// (mouse-left or first touch), no drag threshold — forwarding starts immediately.
    /// </summary>
    public class L0SceneSearchDragSurface : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public L0PopupSceneSearchModule module;

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (module == null) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;
            module.HandleSearchPointerDown(eventData.pointerId, eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (module == null) return;
            module.HandleSearchDrag(eventData.pointerId, eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (module == null) return;
            module.HandleSearchPointerUp(eventData.pointerId);
        }

        private void OnDisable()
        {
            if (module != null) module.CancelSearchInteraction();
        }
    }
}
