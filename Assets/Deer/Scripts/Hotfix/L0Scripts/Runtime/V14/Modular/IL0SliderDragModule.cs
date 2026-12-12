using UnityEngine;

namespace L0Demo.V14
{
    public interface IL0SliderDragModule
    {
        bool IsSliderActiveAndEnabled { get; }
        float NormalizeTrackPositionRaw(Vector2 screenPosition, Camera eventCamera);
        float GetHandleNormalizedPosition();
        void HandleSliderPointerDown(float targetNormX, float rawNormX);
        void HandleSliderDrag(float targetNormX, float rawNormX);
        void HandleSliderPointerUp(float targetNormX);
        void CancelSliderInteraction();
    }
}
