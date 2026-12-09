using System;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14
{
    [ExecuteAlways]
    public class L0PopupViewImageModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0ViewImageSettings config = new L0ViewImageSettings();

        public override L0PopupModuleSettings Settings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);
        [Header("Bindings")]
        public L0SpriteSequencePlayer sequencePlayer;
        public Button replayButton;
        public SVGImage replayIcon;
        public AudioSource audioSource;

        private void Awake()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 156f;
            BindButtons();
            ApplyInspectorToView();
        }

        private void OnEnable()
        {
            BindButtons();
            ApplyInspectorToView();
        }

        private void BindButtons()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveAllListeners();
                replayButton.onClick.AddListener(PlayReplayAudio);
            }
        }

        public void PlayReplayAudio()
        {
            if (!Application.isPlaying) return;
            if (sequencePlayer != null) sequencePlayer.PlayOnce();
            if (config.replayAudio == null) return;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.Stop();
            audioSource.PlayOneShot(config.replayAudio);
        }

        public override void ResetModule()
        {
            if (audioSource != null) audioSource.Stop();
            if (sequencePlayer != null) sequencePlayer.StopAtFirstFrame();
        }

        public override void ApplyInspectorToView()
        {
            if (sequencePlayer != null)
                sequencePlayer.ApplyConfig(config.sprite, config.useSpriteSheetAnimation, config.columns, config.rows, config.fps, config.customFrames, false);
            if (replayButton != null)
                replayButton.gameObject.SetActive(config.showReplayButton);
        }
    }
}
