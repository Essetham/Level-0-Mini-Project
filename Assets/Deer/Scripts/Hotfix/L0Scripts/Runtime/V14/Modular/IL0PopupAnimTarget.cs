using UnityEngine;

namespace L0Demo.V14
{
    public interface IL0PopupAnimTarget
    {
        GameObject TargetGameObject { get; }
        RectTransform TargetRectTransform { get; }
        AudioClip DefaultAudio { get; }
        L0PopupControllerModuleBase LastController { get; }
        bool IsTriggered { get; }

        void SetAnimationProgress(float normalizedProgress, L0PopupControllerModuleBase source = null);
        void SetAnimationFrameFloat(float frameFloat, L0PopupControllerModuleBase source = null);
        void SetAnimationFrame(int frameIndex, L0PopupControllerModuleBase source = null);
        void PlayFrameRange(int startFrame, int endFrame, float durationSeconds, L0PopupControllerModuleBase source = null);
        void PlayFullAnimationOnce(L0PopupControllerModuleBase source = null);
        void PlayAudio(AudioClip overrideClip = null, L0PopupControllerModuleBase source = null);
        void StopAudio();
        void SetTriggeredState(bool triggered, L0PopupControllerModuleBase source = null);
    }
}
