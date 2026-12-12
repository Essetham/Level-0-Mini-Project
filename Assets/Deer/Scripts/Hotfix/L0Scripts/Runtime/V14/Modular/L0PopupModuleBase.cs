using UnityEngine;

namespace L0Demo.V14
{
    public abstract class L0PopupModuleBase : MonoBehaviour
    {
        [HideInInspector] public string sourcePrefabGuid;

        protected L0PopupTemplateController Host;

        private readonly System.Collections.Generic.Dictionary<object, float> _lastClickTimes = new System.Collections.Generic.Dictionary<object, float>();

        protected bool ConsumeClick(object key, float cooldown = 0.22f)
        {
            if (!Application.isPlaying) return false;
            key ??= this;
            float now = Time.unscaledTime;
            if (_lastClickTimes.TryGetValue(key, out float last) && now - last < cooldown)
                return false;
            _lastClickTimes[key] = now;
            return true;
        }

        protected void ClearClickCooldowns()
        {
            _lastClickTimes.Clear();
        }

        public abstract L0PopupModuleSettings Settings { get; }
        public abstract L0PopupModuleLayout Layout { get; }
        public abstract float PreferredWidth { get; }
        public abstract float PreferredHeight { get; }

        public virtual void BindHost(L0PopupTemplateController host)
        {
            Host = host;
            if (Application.isPlaying) ApplyInspectorToView();
        }

        public virtual void ApplyInspectorToView()
        {
        }

        public virtual void ApplySettings(L0PopupModuleSettings settings)
        {
        }

        public virtual void OnHelpRequested(int helpLevel)
        {
        }

        public virtual void ResetModule()
        {
        }

        public virtual bool IsPassed => true;

        public virtual void PlayCorrectFeedback()
        {
        }

        protected void NotifyPassStateChanged()
        {
            Host?.EvaluatePassCondition();
        }

        protected virtual void OnValidate()
        {
            ClampSettings();
        }


        protected void ClampSettings()
        {
            var layout = Layout;
            if (layout == null) return;
            layout.preferredWidth = Mathf.Max(120f, layout.preferredWidth);
            layout.preferredHeight = Mathf.Max(40f, layout.preferredHeight);
        }
    }
}
