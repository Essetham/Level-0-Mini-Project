using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14
{
    /// <summary>Scene-authored 1.4 Mini World player.</summary>
    public class L0V14MiniWorldPlayer : MonoBehaviour
    {
        private const string SaveKey = "l0v14.miniworld";
        [Header("Stage")] public RectTransform stageViewport;
        public RectTransform stageContent;
        public Image roomBackground;
        public L0V14MwHotspotView[] hotspots = new L0V14MwHotspotView[24];
        [Header("Header")] public Button homeButton;
        public TMP_Text roomTitle;
        public Button pocketButton;
        public TMP_Text pocketCount;
        public Button soundButton;
        public SVGImage soundIcon;
        public Sprite soundOnIcon;
        public Sprite soundMutedIcon;
        public Button pauseButton;
        [Header("Zoom")] public Button zoomOutButton;
        public Button zoomResetButton;
        public Button zoomInButton;
        public TMP_Text zoomLabel;
        [Header("Meter")] public Image meterFill;
        public TMP_Text meterCount;
        public Image[] meterStars = new Image[2];
        [Header("Word Rail")] public L0V14MwRailSlot[] railSlots = new L0V14MwRailSlot[24];
        [Header("Hint")] public RectTransform hintRoot;
        public Button hintSpeakButton;
        public TMP_Text hintText;
        public Button hintCloseButton;
        [Header("Caption")] public RectTransform captionRoot;
        public TMP_Text captionText;
        [Header("Popups")] public RectTransform overlayMount;
        public GameObject challengePrefab;
        public GameObject cardFocusPrefab;
        public GameObject milestonePrefab;
        public GameObject albumPrefab;
        public GameObject pausePrefab;
        [Header("Art")] public L0V14MwArtBank artBank;

        private L0V14MwConfig _config;
        private readonly List<L0V14MwWordItem> _words = new List<L0V14MwWordItem>();
        private readonly HashSet<string> _collected = new HashSet<string>();
        private L0DemoState _state;
        private L0V14AudioLibrary _audioLib;
        private AudioSource _voice;
        private AudioSource _sfx;
        private bool English => _state == null || _state.IsEnglish;
        private int _zoomIndex;
        private static readonly float[] Zooms = { 1f, 1.25f, 1.5f };
        private L0V14MwChallengePopup _challenge;
        private L0V14MwCardFocusPopup _cardFocus;
        private L0V14MwMilestonePopup _milestone;
        private L0V14MwAlbumPopup _album;
        private L0V14PausePopup _pause;

        private void Awake()
        {
            _config = L0V14MwConfig.Load();
            if (_config != null && _config.words != null) _words.AddRange(_config.words);
            _state = L0SaveService.Load();
            _audioLib = Resources.Load<L0V14AudioLibrary>("L0V14/L0V14Audio");
            _voice = gameObject.AddComponent<AudioSource>();
            _sfx = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = _sfx.playOnAwake = false;
            LoadCollected();
            BindStaticUi();
            BindWords();
            SetZoom(0);
            if (hintRoot != null) hintRoot.gameObject.SetActive(false);
            if (captionRoot != null) captionRoot.gameObject.SetActive(false);
            RefreshAll();
        }

        private void BindStaticUi()
        {
            if (roomTitle != null) roomTitle.text = English ? "LUNA'S MINI WORLD" : "Luna 的迷你屋";
            if (homeButton != null) homeButton.onClick.AddListener(GoBack);
            if (pocketButton != null) pocketButton.onClick.AddListener(OpenAlbum);
            if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
            if (pauseButton != null) pauseButton.onClick.AddListener(OpenPause);
            if (zoomOutButton != null) zoomOutButton.onClick.AddListener(() => SetZoom(Mathf.Max(0, _zoomIndex - 1)));
            if (zoomResetButton != null) zoomResetButton.onClick.AddListener(() => SetZoom(0));
            if (zoomInButton != null) zoomInButton.onClick.AddListener(() => SetZoom(Mathf.Min(Zooms.Length - 1, _zoomIndex + 1)));
            if (hintCloseButton != null) hintCloseButton.onClick.AddListener(HideHint);
        }

        private void BindWords()
        {
            for (int i = 0; i < hotspots.Length && i < _words.Count; i++)
            {
                int index = i;
                hotspots[i].Bind(_words[i].word, _words[i].anchor, _ => OpenHotspot(index));
            }
            for (int i = 0; i < railSlots.Length && i < _words.Count; i++)
            {
                int index = i;
                railSlots[i].Bind(index, _words[i].word, OpenRailSlot);
            }
        }

        private void LoadCollected()
        {
            _collected.Clear();
            var valid = new HashSet<string>();
            foreach (var word in _words) if (word != null) valid.Add(word.word);
            var raw = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(raw))
                foreach (var id in raw.Split(',')) if (!string.IsNullOrEmpty(id) && valid.Contains(id)) _collected.Add(id);
            if (_state != null && _state.collectedWords != null)
                foreach (var id in _state.collectedWords) if (!string.IsNullOrEmpty(id) && valid.Contains(id)) _collected.Add(id);
        }

        private void SaveCollected()
        {
            PlayerPrefs.SetString(SaveKey, string.Join(",", new List<string>(_collected)));
            PlayerPrefs.Save();
        }

        private void RefreshAll()
        {
            int total = Mathf.Max(1, _words.Count);
            int count = 0;
            for (int i = 0; i < _words.Count; i++)
            {
                bool owned = _collected.Contains(_words[i].word);
                if (owned) count++;
                if (i < hotspots.Length && hotspots[i] != null) hotspots[i].SetDone(owned);
                if (i < railSlots.Length && railSlots[i] != null)
                {
                    var slot = railSlots[i];
                    if (slot.label != null) slot.label.text = English ? _words[i].titleEn : _words[i].titleZh;
                    if (slot.art != null)
                    {
                        slot.art.sprite = ResolveArt(_words[i].artKey);
                        slot.art.color = owned ? Color.white : new Color(0.32f, 0.39f, 0.34f, 0.42f);
                    }
                    if (slot.background != null) slot.background.color = owned ? Color.white : new Color(1f, 1f, 1f, 0.48f);
                    if (slot.collectedMark != null) slot.collectedMark.gameObject.SetActive(owned);
                }
            }
            if (pocketCount != null) pocketCount.text = count + "/" + _words.Count;
            if (meterCount != null) meterCount.text = count + " / " + _words.Count;
            if (meterFill != null) meterFill.fillAmount = count / (float)total;
            for (int i = 0; i < meterStars.Length; i++)
                if (meterStars[i] != null)
                    meterStars[i].color = count >= (i == 0 ? 12 : 24) ? new Color(1f, 0.72f, 0.18f) : new Color(0.65f, 0.72f, 0.59f);
            ApplySoundIcon();
        }

        private void OpenHotspot(int index)
        {
            if (index < 0 || index >= _words.Count) return;
            if (_collected.Contains(_words[index].word)) OpenCardFocus(index);
            else OpenChallenge(index);
        }

        private void OpenRailSlot(int index)
        {
            if (index < 0 || index >= _words.Count) return;
            if (_collected.Contains(_words[index].word)) OpenCardFocus(index);
            else ShowHint(index);
        }

        private void OpenChallenge(int index)
        {
            var item = _words[index];
            var popup = ChallengeInstance();
            if (popup == null) return;
            popup.Show(item, English, ResolveArt, () => PlayVoice(item.audioEn),
                () => { Collect(item); popup.Close(); }, () => { });
            PlayVoice(item.audioEn);
        }

        private void OpenCardFocus(int index)
        {
            var item = _words[index];
            var popup = CardFocusInstance();
            if (popup == null) return;
            popup.Show(item, English, ResolveArt(item.artKey), () => PlayVoice(item.audioEn), () => { });
            PlayVoice(item.audioEn);
        }

        private void OpenAlbum()
        {
            var popup = AlbumInstance();
            if (popup == null) return;
            popup.Show(_words, _collected, English, ResolveArt,
                item => { popup.Close(); int index = _words.IndexOf(item); if (index >= 0) OpenCardFocus(index); },
                item => { int index = _words.IndexOf(item); if (index >= 0) ShowHint(index); },
                () => { });
        }

        private void OpenMilestone()
        {
            var popup = MilestoneInstance();
            if (popup == null) return;
            int count = _collected.Count;
            int stars = count >= 24 ? 3 : count >= 12 ? 2 : count > 0 ? 1 : 0;
            popup.Show(count, _words.Count, stars, English, GoBack, () => { });
        }

        private void OpenPause()
        {
            var popup = PauseInstance();
            if (popup == null) return;
            popup.Open(English, !_state.soundMuted, Mathf.RoundToInt(Zooms[_zoomIndex] * 100f),
                () => popup.Close(),
                on => { _state.soundMuted = !on; L0SaveService.Save(_state); ApplySoundIcon(); },
                z => SetZoomValue(z));
        }

        private void Collect(L0V14MwWordItem item)
        {
            bool newly = !_collected.Contains(item.word);
            if (newly)
            {
                _collected.Add(item.word);
                SaveCollected();
                if (L0Data.Word(item.word) != null)
                {
                    L0V14Link.AddWord(_state, item.word);
                    _state = L0SaveService.Load();
                }
                PlaySfx("ui_success.wav");
                ShowCaption(Tr("Collected " + item.titleEn + "!", "收集到 " + item.titleZh + "！"));
            }
            RefreshAll();
            if (newly && (_collected.Count == 12 || _collected.Count == 24)) OpenMilestone();
        }

        private void ShowHint(int index)
        {
            var item = _words[index];
            if (hintRoot != null) hintRoot.gameObject.SetActive(true);
            if (hintText != null) hintText.text = Tr(item.hintEn, item.hintZh);
            if (hintSpeakButton != null)
            {
                hintSpeakButton.onClick.RemoveAllListeners();
                hintSpeakButton.onClick.AddListener(() => PlayVoice(item.audioEn));
            }
            foreach (var h in hotspots) if (h != null) h.SetHighlighted(false);
            if (index < hotspots.Length && hotspots[index] != null) hotspots[index].SetHighlighted(true);
        }

        private void HideHint()
        {
            if (hintRoot != null) hintRoot.gameObject.SetActive(false);
            foreach (var h in hotspots) if (h != null) h.SetHighlighted(false);
        }

        private void ShowCaption(string text)
        {
            if (captionRoot != null) captionRoot.gameObject.SetActive(true);
            if (captionText != null) captionText.text = text;
            CancelInvoke(nameof(HideCaption));
            Invoke(nameof(HideCaption), 2f);
        }

        private void HideCaption()
        {
            if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        }

        private void SetZoom(int index)
        {
            _zoomIndex = Mathf.Clamp(index, 0, Zooms.Length - 1);
            float z = Zooms[_zoomIndex];
            if (stageContent != null) stageContent.localScale = new Vector3(z, z, 1f);
            if (zoomLabel != null) zoomLabel.text = Mathf.RoundToInt(z * 100f) + "%";
        }

        private void SetZoomValue(int percent)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < Zooms.Length; i++)
            {
                float d = Mathf.Abs(Zooms[i] * 100f - percent);
                if (d < best) { best = d; nearest = i; }
            }
            SetZoom(nearest);
        }

        private void ToggleSound()
        {
            _state.soundMuted = !_state.soundMuted;
            L0SaveService.Save(_state);
            ApplySoundIcon();
        }

        private void ApplySoundIcon()
        {
            bool muted = _state != null && _state.soundMuted;
            if (soundIcon != null) soundIcon.sprite = muted ? soundMutedIcon : soundOnIcon;
            if (_voice != null) _voice.mute = muted;
            if (_sfx != null) _sfx.mute = muted;
        }

        private void GoBack()
        {
            if (L0StorySceneHost.IsStorySceneLoaded) L0StorySceneHost.ReturnToBook();
            else SceneManager.LoadScene("L0Demo");
        }

        private Sprite ResolveArt(string key)
        {
            var sprite = artBank != null ? artBank.Resolve(key) : null;
            if (sprite == null && L0DemoContext.Current != null) sprite = L0DemoContext.Current.Sprite(key);
            return sprite;
        }

        private void PlayVoice(string file)
        {
            var clip = _audioLib != null ? _audioLib.Get(file) : null;
            _voice.Stop();
            if (clip == null) return;
            _voice.clip = clip;
            _voice.Play();
        }

        private void PlaySfx(string key)
        {
            var clip = _audioLib != null ? _audioLib.Get(key) : null;
            if (clip != null) _sfx.PlayOneShot(clip, 0.7f);
        }

        private string Tr(string en, string zh) => English || string.IsNullOrEmpty(zh) ? en : zh;

        private T InstantiatePopup<T>(GameObject prefab, ref T cache) where T : L0V14PopupBase
        {
            if (cache != null) return cache;
            if (prefab == null || overlayMount == null) return null;
            var go = Instantiate(prefab, overlayMount);
            go.name = prefab.name;
            cache = go.GetComponent<T>();
            if (cache != null) cache.gameObject.SetActive(false);
            return cache;
        }

        private L0V14MwChallengePopup ChallengeInstance() => InstantiatePopup(challengePrefab, ref _challenge);
        private L0V14MwCardFocusPopup CardFocusInstance() => InstantiatePopup(cardFocusPrefab, ref _cardFocus);
        private L0V14MwMilestonePopup MilestoneInstance() => InstantiatePopup(milestonePrefab, ref _milestone);
        private L0V14MwAlbumPopup AlbumInstance() => InstantiatePopup(albumPrefab, ref _album);
        private L0V14PausePopup PauseInstance() => InstantiatePopup(pausePrefab, ref _pause);

        public void DebugOpenChallenge(int index) => OpenChallenge(Mathf.Clamp(index, 0, _words.Count - 1));
        public void DebugOpenCardFocus(int index) => OpenCardFocus(Mathf.Clamp(index, 0, _words.Count - 1));
        public void DebugOpenAlbum() => OpenAlbum();
        public void DebugOpenMilestone() => OpenMilestone();
        public void DebugOpenPause() => OpenPause();
    }
}
