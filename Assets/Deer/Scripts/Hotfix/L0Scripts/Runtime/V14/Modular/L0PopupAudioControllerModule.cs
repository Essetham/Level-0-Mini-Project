using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0PopupAudioControllerModule : L0PopupControllerModuleBase
    {
        [Header("Config")]
        public L0AudioControllerSettings config = new L0AudioControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override bool ContributesToLayout => false;
        public override float PreferredWidth => 0f;
        public override float PreferredHeight => 0f;
        public override bool IsPassed => true;

        [Header("Bindings")]
        public Button actionButton;
        public SVGImage iconImage;

        private void Reset()
        {
            layout.preferredWidth = 0f;
            layout.preferredHeight = 0f;
        }

        private void Awake()
        {
            BindButton();
        }

        private void OnEnable()
        {
            BindButton();
            if (Application.isPlaying)
            {
                Canvas.willRenderCanvases += SyncRuntimeAttachment;
                SyncRuntimeAttachment();
            }
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= SyncRuntimeAttachment;
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0AudioControllerSettings s)
            {
                config = (L0AudioControllerSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        public override void ApplyInspectorToView()
        {
            AlignToAboveViewImage();
        }

        public void AlignToAboveViewImage()
        {
            var layoutElement = GetComponent<LayoutElement>();
            if (layoutElement == null && Application.isPlaying) layoutElement = gameObject.AddComponent<LayoutElement>();
            if (layoutElement != null) layoutElement.ignoreLayout = true;

            var above = FindAboveTarget();
            if (above == null) return;
            var aboveRt = above.TargetRectTransform;
            var rt = transform as RectTransform;
            if (aboveRt == null || rt == null) return;

            Rect rect = aboveRt.rect;
            Vector2 offset = config != null ? config.attachBottomRightOffset : new Vector2(-32f, 32f);
            Vector3 local = new Vector3(rect.xMax + offset.x, rect.yMin + offset.y, 0f);
            Vector3 world = aboveRt.TransformPoint(local);
            world.z = aboveRt.position.z;
            rt.position = world;
        }

        private void SyncRuntimeAttachment()
        {
            if (!isActiveAndEnabled) return;
            AlignToAboveViewImage();
        }

        private void BindButton()
        {
            if (actionButton == null) actionButton = GetComponent<Button>();
            if (actionButton == null) return;
            actionButton.onClick.RemoveListener(HandleActionClick);
            actionButton.onClick.AddListener(HandleActionClick);
        }

        private void HandleActionClick()
        {
            if (!ConsumeClick(actionButton)) return;
            SetTargetsTriggered(true);
            DriveTargetsFullAnimationOnce();
            TriggerTargetsAudio();
        }
    }
}
