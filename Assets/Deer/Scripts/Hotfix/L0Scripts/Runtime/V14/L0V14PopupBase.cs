using System;
using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>Shared base for the 1.4 popup prefabs (scene-instantiated).</summary>
    public class L0V14PopupBase : MonoBehaviour
    {
        public event Action Closed;

        public CanvasGroup group;
        protected bool English;

        public virtual void SetLanguage(bool english)
        {
            English = english;
            ApplyLanguage();
        }

        protected virtual void ApplyLanguage()
        {
        }

        public virtual void Close()
        {
            Closed?.Invoke();
            if (group != null) group.alpha = 0f;
            gameObject.SetActive(false);
        }

        protected void ShowRoot()
        {
            gameObject.SetActive(true);
            if (group != null) group.alpha = 1f;
        }

        protected string L10n(string en, string zh) => English || string.IsNullOrEmpty(zh) ? en : zh;
    }
}
