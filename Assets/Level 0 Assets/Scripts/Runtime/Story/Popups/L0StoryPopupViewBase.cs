using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace L0Demo.Story
{
    public class L0StoryPopupViewBase : MonoBehaviour
    {
        public event Action<L0StoryPopupViewBase> OnClosed;

        protected string language = "zh";

        public virtual void SetLanguage(string lang)
        {
            language = lang == "en" ? "en" : "zh";
            ApplyLanguage();
        }

        public virtual void Close()
        {
            OnClosed?.Invoke(this);
            gameObject.SetActive(false);
        }

        protected virtual void ApplyLanguage()
        {
        }

        protected string L10n(string zh, string en) => language == "zh" ? zh : en;

        protected static void Wire(Button button, UnityAction action)
        {
            if (button != null && action != null) button.onClick.AddListener(action);
        }

        protected static void SetText(TMP_Text label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
