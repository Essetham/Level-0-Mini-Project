using UnityEngine;

namespace L0Demo.V14
{
    public abstract class L0PopupModuleBase : MonoBehaviour
    {
        [HideInInspector] public string sourcePrefabGuid;

        protected L0PopupTemplateController Host;

        public abstract L0PopupModuleSettings Settings { get; }
        public abstract L0PopupModuleLayout Layout { get; }
        public abstract float PreferredWidth { get; }
        public abstract float PreferredHeight { get; }

        public virtual void BindHost(L0PopupTemplateController host)
        {
            Host = host;
            ApplyInspectorToView();
        }

        public virtual void ApplyInspectorToView()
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
            ApplyInspectorToView();
            if (Host == null) Host = GetComponentInParent<L0PopupTemplateController>();
            if (Host != null) Host.ScheduleLayoutRefresh();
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
