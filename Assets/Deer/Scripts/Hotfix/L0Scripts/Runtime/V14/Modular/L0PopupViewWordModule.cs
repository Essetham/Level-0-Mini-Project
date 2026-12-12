using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14
{
    public class L0PopupViewWordModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0ViewWordSettings config = new L0ViewWordSettings();

        public override L0PopupModuleSettings Settings => config;

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0ViewWordSettings s)
            {
                config = (L0ViewWordSettings)s.Clone();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);
        [Header("Bindings")]
        public TMP_Text wordText;
        public Button replayButton;
        public SVGImage replayIcon;
        public AudioSource audioSource;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 76f;
        }

        private void Awake()
        {

            BindButtons();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            BindButtons();
            if (Application.isPlaying) ApplyInspectorToView();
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
            if (!ConsumeClick(replayButton)) return;
            if (!Application.isPlaying || config.replayAudio == null) return;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.Stop();
            audioSource.PlayOneShot(config.replayAudio);
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            if (audioSource != null) audioSource.Stop();
        }

        public override void ApplyInspectorToView()
        {
            bool hasWord = !string.IsNullOrWhiteSpace(config.word);
            if (wordText != null)
            {
                wordText.text = config.word ?? string.Empty;
                wordText.fontStyle = FontStyles.Bold;
                wordText.gameObject.SetActive(hasWord);
            }
            if (replayButton != null)
            {
                replayButton.gameObject.SetActive(config.showReplayButton);
                var rt = replayButton.transform as RectTransform;
                if (rt != null)
                {
                    if (hasWord)
                    {
                        rt.anchorMin = new Vector2(0f, 0.5f);
                        rt.anchorMax = new Vector2(0f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = new Vector2(34f, 0f);
                    }
                    else
                    {
                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                    }
                }
            }
        }
    }
}
