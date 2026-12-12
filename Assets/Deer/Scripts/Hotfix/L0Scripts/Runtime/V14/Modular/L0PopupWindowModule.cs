using UnityEngine;

namespace L0Demo.V14
{
    public class L0PopupWindowModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0WindowModuleSettings config = new L0WindowModuleSettings();

        public override L0PopupModuleSettings Settings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public RectTransform windowFrame;
        public L0WindowBorderGraphic windowBorder;

        public override bool IsPassed => true;
        public RectTransform WindowTargetRect => windowFrame != null ? windowFrame : transform as RectTransform;
        public float EffectiveCornerRadius => windowBorder != null ? Mathf.Max(0f, windowBorder.cornerRadius) : (config != null ? Mathf.Max(0f, config.cornerRadius) : 24f);
        public bool AllowClicksThroughWindow => config == null || config.allowClicksThroughWindow;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 220f;
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0WindowModuleSettings s)
            {
                config = (L0WindowModuleSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        public override void ApplyInspectorToView()
        {
            if (windowBorder == null || config == null) return;
            windowBorder.cornerRadius = Mathf.Max(0f, config.cornerRadius);
            windowBorder.borderThickness = Mathf.Max(0.5f, config.borderThickness);
            windowBorder.color = config.borderColor;
            windowBorder.SetVerticesDirty();
        }

        protected override void OnValidate()
        {
            if (config != null)
            {
                config.cornerRadius = Mathf.Max(0f, config.cornerRadius);
                config.borderThickness = Mathf.Max(0.5f, config.borderThickness);
            }
            base.OnValidate();
        }
    }
}
