using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>1.4 `#speech-turn`: dark-green panel with model audio + mic (simulated).</summary>
    public class L0V14SpeechPopup : L0V14PopupBase
    {
        public Image art;
        public TMP_Text modelText;
        public TMP_Text goalText;
        public Button replayButton;
        public Button micButton;
        public RectTransform waveRoot;
        public RectTransform[] waveBars = new RectTransform[3];

        private Action _onReplay;
        private Action _onResult;
        private Coroutine _listen;

        private void Awake()
        {
            if (replayButton != null) replayButton.onClick.AddListener(() => _onReplay?.Invoke());
            if (micButton != null) micButton.onClick.AddListener(OnMic);
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);
        }

        public void Open(Sprite artSprite, string model, string goal, bool english,
                         Action onReplay, Action onResult)
        {
            _onReplay = onReplay;
            _onResult = onResult;
            English = english;
            if (art != null)
            {
                art.sprite = artSprite;
                art.enabled = artSprite != null;
            }
            if (modelText != null) modelText.text = model;
            if (goalText != null) goalText.text = goal;
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);
            ShowRoot();
        }

        private void OnMic()
        {
            if (_listen != null) StopCoroutine(_listen);
            _listen = StartCoroutine(ListenRoutine());
        }

        private IEnumerator ListenRoutine()
        {
            if (waveRoot != null) waveRoot.gameObject.SetActive(true);
            if (micButton != null) micButton.interactable = false;
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < waveBars.Length; i++)
                {
                    if (waveBars[i] == null) continue;
                    float h = 0.35f + Mathf.Abs(Mathf.Sin(t * 9f + i * 0.9f)) * 0.65f;
                    waveBars[i].localScale = new Vector3(1f, h, 1f);
                }
                yield return null;
            }
            if (micButton != null) micButton.interactable = true;
            if (waveRoot != null) waveRoot.gameObject.SetActive(false);
            _listen = null;
            _onResult?.Invoke();
        }

        public override void Close()
        {
            if (_listen != null) { StopCoroutine(_listen); _listen = null; }
            base.Close();
        }
    }
}
