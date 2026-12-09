using UnityEngine;

namespace L0Demo
{
    [CreateAssetMenu(fileName = "L0AnimatorLibrary", menuName = "Level 0/Animator Library")]
    public class L0AnimatorLibrary : ScriptableObject
    {
        public RuntimeAnimatorController posterDrift;
        public RuntimeAnimatorController goWiggle;
        public RuntimeAnimatorController tileCurrent;
        public RuntimeAnimatorController pouchBreathe;
        public RuntimeAnimatorController newBadgePulse;
        public RuntimeAnimatorController starTwinkle;
    }
}
