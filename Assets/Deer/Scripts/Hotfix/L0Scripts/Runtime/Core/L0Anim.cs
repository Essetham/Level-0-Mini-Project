using UnityEngine;

namespace L0Demo
{
    public static class L0Anim
    {
        public static Animator Play(GameObject go, RuntimeAnimatorController controller)
        {
            if (go == null || controller == null) return null;
            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.applyRootMotion = false;
            animator.Play(0, 0, 0f);
            return animator;
        }
    }
}
