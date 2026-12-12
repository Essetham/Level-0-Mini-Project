using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace L0Demo.V14
{
    [Serializable]
    public class L0V14StripItem
    {
        public RectTransform root;
        public Image background;
        public TMP_Text word;
        public TMP_Text count;
    }

    /// <summary>
    /// 1.4 lesson player: scene-authored chrome (header / title / narration / word strip / footer)
    /// plus the five 1.4 popup prefabs.
    /// </summary>
    public class L0V14StoryPlayer : MonoBehaviour
    {
        [Header("Story")]
        public string StoryId = "lesson1";
        public string TitleEn = "A Very Sleepy Luna";
        public string TitleZh = "睡不醒的 Luna";

        [Header("Stage")]
        public Image stage;
        public TMP_Text storyTitle;

        [Header("Header")]
        public Button languageButton;
        public TMP_Text languageLabel;
        public Button musicButton;
        public TMP_Text musicLabel;
        public Button soundButton;
        public TMP_Text soundLabel;
        public Unity.VectorGraphics.SVGImage soundIcon;
        public Sprite soundOnIcon;
        public Sprite soundMutedIcon;
        public Button pauseButton;
        public Button homeButton;

        [Header("Zoom")]
        public Button zoomOutButton;
        public Button zoomResetButton;
        public Button zoomInButton;
        public TMP_Text zoomLabel;

        [Header("Narration")]
        public RectTransform narration;
        public Button replayButton;
        public TMP_Text captionPrimary;
        public TMP_Text captionSecondary;
        public Button helpButton;

        [Header("Word strip")]
        public L0V14StripItem[] stripItems = new L0V14StripItem[4];

        [Header("Footer")]
        public TMP_Text footer;

        [Header("Baked UI")]
        public Sprite stripActiveSprite;
        public Sprite hoverSprite;

        [Header("Popups")]
        public RectTransform overlayMount;
        public GameObject speechPrefab;
        public GameObject choicePrefab;
        public GameObject pausePrefab;
        public GameObject endingPrefab;
        public GameObject glossPrefab;
        public GameObject replayContinuePrefab;

        private L0V14Content _content;
        private L0V14Story _story;
        private L0V14StoryLinesConfig _lines;
        private L0V14StoryPopupsConfig _popups;
        private L0DemoState _state;
        private L0V14AudioLibrary _audioLib;
        private L0V14ArtLibrary _artLib;
        private AudioSource _voice;
        private AudioSource _sfx;
        private AudioSource _bgm;
        private int _index;
        private bool _busy;
        private bool _skip;
        private bool _done;
        private bool _paused;
        private int _zoom = 100;
        private bool _musicOn;
        private Coroutine _beatRoutine;
        private L0V14ReplayContinuePopup _activeNavPopup;
        private GameObject _activeNavGo;
        private GameObject _hoverLabel;
        private RectTransform _hotspotRoot;
        private Button _hotspotButton;
        private Image _hotspotIcon;
        private TMP_Text _hotspotText;
        private bool _hotspotClicked;

        private sealed class ShelfWord
        {
            public string id;
            public string label;
            public string[] forms;
        }

        private ShelfWord[] _shelfWords = new ShelfWord[0];
        private int[] _shelfCounts = new int[0];
        private readonly HashSet<int> _observedBeats = new HashSet<int>();
        private readonly HashSet<int> _completedInteractions = new HashSet<int>();
        private Regex _shelfRegex;
        private Dictionary<string, int> _formToSlot = new Dictionary<string, int>();

        private bool English => _state != null && _state.IsEnglish;
        private string SaveKey => "l0v14.story." + StoryId;

        private void Awake()
        {
            _state = L0SaveService.Load();
            _content = L0V14Content.Load();
            _audioLib = Resources.Load<L0V14AudioLibrary>("L0V14/L0V14Audio");
            _artLib = Resources.Load<L0V14ArtLibrary>("L0V14/L0V14Art");
            _story = _content.Story(StoryId);
            _lines = L0V14StoryConfigs.LoadLines(StoryId);
            _popups = L0V14StoryConfigs.LoadPopups(StoryId);
            ApplyStoryConfig();

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.playOnAwake = false;
            _bgm.loop = true;
            _bgm.volume = 0.22f;

            _musicOn = _state.musicEnabled;
            if (captionPrimary != null)
            {
                captionPrimary.raycastTarget = true;
                captionPrimary.richText = true;
                var links = captionPrimary.gameObject.GetOrAdd<L0V14CaptionLinkHandler>();
                links.text = captionPrimary;
                links.onWordClick = OpenGlossForWord;
            }

            if (storyTitle != null) storyTitle.text = HeaderTitle();
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (musicButton != null) musicButton.onClick.AddListener(ToggleMusic);
            if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
            if (pauseButton != null) pauseButton.onClick.AddListener(OpenPause);
            if (homeButton != null) homeButton.onClick.AddListener(GoBack);
            if (zoomOutButton != null) zoomOutButton.onClick.AddListener(() => SetZoom(_zoom - 10));
            if (zoomResetButton != null) zoomResetButton.onClick.AddListener(() => SetZoom(100));
            if (zoomInButton != null) zoomInButton.onClick.AddListener(() => SetZoom(_zoom + 10));
            if (replayButton != null) replayButton.onClick.AddListener(() => PlayBeat(_index, true));
            if (helpButton != null) helpButton.onClick.AddListener(OpenGloss);

            var stageButton = stage.gameObject.GetOrAdd<UIButtonSuper>();
            stageButton.transition = Selectable.Transition.None;
            stageButton.onClick.AddListener(OnStageTap);

            BuildHoverLabel();
            ApplyStoryboard(null);
            RefreshHeader();
            SetZoom(_zoom);

            if (_story == null || _story.beats.Length == 0)
            {
                if (captionPrimary != null) captionPrimary.text = "No content extracted for " + StoryId;
                return;
            }

            if (!string.IsNullOrEmpty(_story.bgm))
            {
                _bgm.clip = Clip(_story.bgm);
                if (_bgm.clip != null && _musicOn) _bgm.Play();
            }
            SyncAudioState();

            _done = PlayerPrefs.GetInt(SaveKey + ".done", 0) == 1;
            _index = _done ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 0), 0, _story.beats.Length - 1);
            ResetShelf(_index);
            PlayBeat(_index, false);
        }

        // ------------------------------------------------------------ scripted config
        private void ApplyStoryConfig()
        {
            if (_story == null) return;
            if (_lines != null)
            {
                if (!string.IsNullOrEmpty(_lines.titleEn)) _story.titleEn = _lines.titleEn;
                if (!string.IsNullOrEmpty(_lines.titleZh)) _story.titleZh = _lines.titleZh;
                if (!string.IsNullOrEmpty(_lines.endingEn)) _story.endingEn = _lines.endingEn;
                if (!string.IsNullOrEmpty(_lines.endingZh)) _story.endingZh = _lines.endingZh;
                if (_story.beats != null)
                    foreach (var beat in _story.beats)
                    {
                        var line = _lines.Get(beat.id);
                        if (line == null) continue;
                        if (!string.IsNullOrEmpty(line.en)) beat.en = line.en;
                        if (!string.IsNullOrEmpty(line.zh)) beat.zh = line.zh;
                        if (!string.IsNullOrEmpty(line.audioEn)) beat.audioEn = line.audioEn;
                        if (!string.IsNullOrEmpty(line.audioZh)) beat.audioZh = line.audioZh;
                        if (!string.IsNullOrEmpty(line.speaker)) beat.speaker = line.speaker;
                    }
            }
            if (_popups != null && _story.beats != null)
                foreach (var beat in _story.beats)
                {
                    var popup = _popups.Get(beat.id);
                    if (popup == null) continue;
                    if (!string.IsNullOrEmpty(popup.promptEn)) beat.promptEn = popup.promptEn;
                    if (!string.IsNullOrEmpty(popup.promptZh)) beat.promptZh = popup.promptZh;
                    if (!string.IsNullOrEmpty(popup.promptAudioEn)) beat.promptAudioEn = popup.promptAudioEn;
                    if (!string.IsNullOrEmpty(popup.promptAudioZh)) beat.promptAudioZh = popup.promptAudioZh;
                    if (!string.IsNullOrEmpty(popup.correctEn)) beat.correctEn = popup.correctEn;
                    if (!string.IsNullOrEmpty(popup.correctZh)) beat.correctZh = popup.correctZh;
                    if (!string.IsNullOrEmpty(popup.correctAudioEn)) beat.correctAudioEn = popup.correctAudioEn;
                    if (!string.IsNullOrEmpty(popup.correctAudioZh)) beat.correctAudioZh = popup.correctAudioZh;
                    beat.choices = MergeChoices(beat.choices, popup.choices);
                }
        }

        private static L0V14ChoiceOption[] MergeChoices(L0V14ChoiceOption[] options, L0V14StoryPopupChoice[] config)
        {
            if (config == null || config.Length == 0) return options;
            if (options == null || options.Length == 0)
            {
                var created = new L0V14ChoiceOption[config.Length];
                for (int i = 0; i < config.Length; i++)
                    created[i] = new L0V14ChoiceOption { id = config[i].id, art = config[i].id };
                options = created;
            }
            for (int i = 0; i < options.Length; i++)
            {
                var option = options[i];
                if (option == null) continue;
                L0V14StoryPopupChoice entry = null;
                for (int c = 0; c < config.Length; c++)
                    if (config[c] != null && config[c].id == option.id) { entry = config[c]; break; }
                if (entry == null && i < config.Length) entry = config[i];
                if (entry == null) continue;
                if (!string.IsNullOrEmpty(entry.labelEn)) option.labelEn = entry.labelEn;
                if (!string.IsNullOrEmpty(entry.labelZh)) option.labelZh = entry.labelZh;
                option.audioEn = entry.audioEn;
                option.audioZh = entry.audioZh;
            }
            return options;
        }

        private string HeaderTitle()
        {
            if (_lines != null)
            {
                string title = Tr(_lines.headerTitleEn, _lines.headerTitleZh);
                if (!string.IsNullOrEmpty(title)) return title;
            }
            return StoryId == "lesson1" ? "LUNA'S ROOM" : TitleEn.Replace("’", "'").ToUpperInvariant();
        }

        private string ChoiceInstruction(L0V14Beat beat)
        {
            var popup = _popups != null && beat != null ? _popups.Get(beat.id) : null;
            if (popup != null && (!string.IsNullOrEmpty(popup.instructionEn) || !string.IsNullOrEmpty(popup.instructionZh)))
                return Tr(popup.instructionEn, popup.instructionZh);
            if (_popups == null) return Tr("Choose the right one", "选一张图");
            switch (beat != null ? beat.mode : null)
            {
                case "audio-to-text": return Tr(_popups.audioToTextInstructionEn, _popups.audioToTextInstructionZh);
                case "match": return Tr(_popups.matchInstructionEn, _popups.matchInstructionZh);
                default: return Tr(_popups.instructionEn, _popups.instructionZh);
            }
        }

        private string MatchInstruction()
        {
            return _popups != null
                ? Tr(_popups.matchInstructionEn, _popups.matchInstructionZh)
                : Tr("Tap the matching picture", "点出对应的图");
        }

        private string SpeechGoal(L0V14Beat beat)
        {
            var popup = _popups != null && beat != null ? _popups.Get(beat.id) : null;
            if (popup != null && (!string.IsNullOrEmpty(popup.speechGoalEn) || !string.IsNullOrEmpty(popup.speechGoalZh)))
                return Tr(popup.speechGoalEn, popup.speechGoalZh);
            return _popups != null ? Tr(_popups.speechGoalEn, _popups.speechGoalZh) : Tr("Say it", "说出来");
        }

        // ------------------------------------------------------------ chrome
        private void RefreshHeader()
        {
            if (languageLabel != null) languageLabel.text = English ? "ABC" : "双语 ABC";
            if (musicLabel != null) musicLabel.text = _musicOn
                ? (English ? "Music: On" : "音乐：开")
                : (English ? "Music: Off" : "音乐：关");
            if (soundLabel != null) soundLabel.text = "";
            if (soundIcon != null && soundMutedIcon != null && soundOnIcon != null)
                soundIcon.sprite = _state.soundMuted ? soundMutedIcon : soundOnIcon;
            if (footer != null) footer.text = "STORY " + StoryNumber() + "  ·  " + (_index + 1) + " / " + (_story != null ? _story.beats.Length : 0);
        }

        private string StoryNumber() => StoryId == "lesson1" ? "01" : StoryId == "lesson2" ? "02" : "03";

        private void ApplyStoryboard(string scene)
        {
            if (stage == null) return;
            string key = null;
            Color tint = Color.white;

            if (StoryId == "lesson1")
            {
                if (SceneIs(scene, "wake-morning", "wake-luna", "wake-sleepers", "wake-window")) key = "sb_lesson1_1_morning";
                else if (SceneIs(scene, "wake-sun-focus", "wake-sun-stretch")) key = "sb_lesson1_2_sun";
                else if (SceneIs(scene, "wake-toy-bear", "wake-bear-bird", "wake-bedside", "wake-toys-try", "wake-luna-hides", "wake-toys-stumped")) key = "sb_lesson1_3_toys";
                else if (SceneIs(scene, "wake-player-turn", "wake-response-two", "wake-finale")) key = "sb_lesson1_4_awake";
                if (key == null) key = "sb_lesson1_1_morning";
            }
            else if (StoryId == "lesson2")
            {
                if (SceneIs(scene, "relay-opening", "dog", "bear", "ball", "relay-ball-focus")) key = "sb_lesson2_1_opening";
                else if (SceneIs(scene, "relay-demo-walk", "relay-toy-back", "relay-demo-run", "relay-dog-practice", "pair", "relay-dog-rehearsal", "relay-bear-practice", "relay-lead", "relay-pass")) key = "sb_lesson2_2_play";
                else if (SceneIs(scene, "relay-player-turn", "overview", "relay-bear-return", "relay-luna-play")) key = "sb_lesson2_3_finale";
                if (key == null) key = "sb_lesson2_1_opening";
            }
            else if (StoryId == "story3")
            {
                if (SceneIs(scene, "curtains"))
                {
                    key = "sb_story3_1_evening";
                    tint = new Color(0.95f, 0.89f, 0.82f, 1f);
                }
                else if (SceneIs(scene, "bedtime-close-curtain", "pair", "bedtime-toy-rest", "bedtime-show-sleep", "overview", "bedtime-bear-invites", "bedtime-luna-bed", "bedtime-goodnight-demo"))
                {
                    key = "sb_story3_2_closed";
                    tint = new Color(0.76f, 0.78f, 0.88f, 1f);
                }
                else if (SceneIs(scene, "bedtime-your-turn", "bedtime-goodnight-toy", "bedtime-goodnight-bear", "bedtime-goodnight"))
                {
                    key = "sb_story3_3_sleep";
                    tint = new Color(0.62f, 0.67f, 0.82f, 1f);
                }
                if (key == null)
                {
                    key = "sb_story3_1_evening";
                    tint = new Color(0.95f, 0.89f, 0.82f, 1f);
                }
            }

            Sprite art = _artLib != null ? _artLib.Get(key) : null;
            if (art == null)
            {
                var ctx = L0DemoContext.Current;
                if (ctx != null) art = ctx.Sprite("world.01");
                if (art == null && ctx != null) art = ctx.Sprite("unit.luna.poster");
                tint = Color.white;
            }
            stage.sprite = art;
            stage.color = art != null ? tint : L0V14Spec.Paper;
            stage.preserveAspect = false;
            var fitter = stage.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.aspectRatio = 4f / 3f;
        }

        private static bool SceneIs(string scene, params string[] names)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            for (int i = 0; i < names.Length; i++) if (scene == names[i]) return true;
            return false;
        }

        private void ToggleLanguage()
        {
            _state.language = English ? "zh" : "en";
            L0SaveService.Save(_state);
            RefreshHeader();
            if (_activeNavPopup != null && _activeNavPopup.gameObject.activeSelf)
            {
                _activeNavPopup.SetLanguage(English);
                if (_story != null && _index >= 0 && _index < _story.beats.Length)
                    UpdateCaptions(_story.beats[_index]);
                return;
            }
            if (_story != null && _index >= 0 && _index < _story.beats.Length)
                PlayBeat(_index, true);
        }

        private void ToggleMusic()
        {
            _musicOn = !_musicOn;
            _state.musicEnabled = _musicOn;
            L0SaveService.Save(_state);
            SyncAudioState();
            RefreshHeader();
        }

        private void ToggleSound()
        {
            _state.soundMuted = !_state.soundMuted;
            L0SaveService.Save(_state);
            SyncAudioState();
            RefreshHeader();
        }

        private void Update()
        {
            if (_bgm != null)
            {
                float target = _voice != null && _voice.isPlaying ? 0.09f : 0.22f;
                _bgm.volume = Mathf.MoveTowards(_bgm.volume, target, Time.unscaledDeltaTime * 0.35f);
            }
            if (_hotspotRoot != null && _hotspotRoot.gameObject.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.035f;
                _hotspotRoot.localScale = new Vector3(pulse, pulse, 1f);
            }
            if (_paused || _story == null || _index < 0 || _index >= _story.beats.Length) return;
            if (_activeNavPopup != null && _activeNavPopup.gameObject.activeSelf)
            {
                if (_activeNavPopup.IsTurning) return;
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Space)) DebugTriggerContinue();
                else if (Input.GetKeyDown(KeyCode.LeftArrow)) DebugTriggerReplay();
                return;
            }
            if (PopupOpen()) return;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Space)) _skip = true;
            else if (Input.GetKeyDown(KeyCode.LeftArrow) && _index > 0) PlayBeat(_index - 1, false);
        }

        private bool PopupOpen()
        {
            if (overlayMount == null) return false;
            for (int i = 0; i < overlayMount.childCount; i++)
                if (overlayMount.GetChild(i).gameObject.activeSelf) return true;
            return false;
        }

        private void SetZoom(int value)
        {
            _zoom = Mathf.Clamp(value, 50, 160);
            if (zoomLabel != null) zoomLabel.text = _zoom + "%";
            if (stage != null) stage.rectTransform.localScale = Vector3.one * (_zoom / 100f);
        }

        private void GoBack()
        {
            if (L0StorySceneHost.IsStorySceneLoaded) L0StorySceneHost.ReturnToBook();
            else SceneManager.LoadScene("L0Demo");
        }

        // ------------------------------------------------------------ beats
        private void PlayBeat(int index, bool replay)
        {
            if (_story == null || index < 0 || index >= _story.beats.Length) return;
            ClearReplayContinuePopup();
            if (_beatRoutine != null) StopCoroutine(_beatRoutine);
            _index = index;
            _skip = false;
            PlayerPrefs.SetInt(SaveKey, index);
            PlayerPrefs.Save();
            _beatRoutine = StartCoroutine(RunBeat(_story.beats[index], replay));
        }

        private IEnumerator RunBeat(L0V14Beat beat, bool replay)
        {
            _busy = true;
            ApplyStoryboard(beat.scene);
            UpdateCaptions(beat);
            UpdateStrip(beat);
            RefreshHeader();
            HideHotspot();

            string voiceFile = VoiceFor(beat.audioEn, beat.audioZh);
            switch (beat.kind)
            {
                case "speak":
                    yield return SpeakStep(beat);
                    break;
                case "choose":
                case "choice":
                    PlayVoice(voiceFile, beat.audioEn);
                    yield return ChoiceStep(beat);
                    break;
                case "click":
                case "tap":
                    PlayVoice(voiceFile, beat.audioEn);
                    yield return ClickStep(beat);
                    break;
                default:
                    PlayVoice(voiceFile, beat.audioEn);
                    float wait = _voice.clip != null ? _voice.clip.length + 0.35f : 2.2f;
                    yield return WaitUntilSkipped(wait);
                    int navigationChoice = 0;
                    yield return WaitForReplayOrContinue(choice => navigationChoice = choice);
                    if (navigationChoice == 1)
                    {
                        PlayBeat(_index, true);
                        yield break;
                    }
                    break;
            }

            _busy = false;
            if (_index >= _story.beats.Length - 1) yield return Finish();
            else PlayBeat(_index + 1, false);
        }

        private IEnumerator WaitForReplayOrContinue(Action<int> onDone)
        {
            if (replayContinuePrefab == null || overlayMount == null)
            {
                onDone?.Invoke(2);
                yield break;
            }

            ClearReplayContinuePopup();
            _activeNavGo = Instantiate(replayContinuePrefab, overlayMount, false);
            _activeNavPopup = _activeNavGo.GetComponent<L0V14ReplayContinuePopup>();
            if (_activeNavPopup == null)
            {
                Destroy(_activeNavGo);
                _activeNavGo = null;
                onDone?.Invoke(2);
                yield break;
            }

            bool complete = false;
            int choice = 0;
            _activeNavPopup.Open(English,
                () =>
                {
                    PlaySfx("sfx_cloth1.wav");
                    _activeNavPopup.PlayBackwardTurnAndClose(() =>
                    {
                        choice = 1;
                        complete = true;
                    });
                },
                () =>
                {
                    PlaySfx("sfx_cloth1.wav");
                    _activeNavPopup.PlayForwardTurnAndClose(() =>
                    {
                        choice = 2;
                        complete = true;
                    });
                });

            while (!complete)
            {
                if (_activeNavPopup == null || _activeNavGo == null) yield break;
                yield return null;
            }

            ClearReplayContinuePopup();
            onDone?.Invoke(choice == 0 ? 2 : choice);
        }

        private void ClearReplayContinuePopup()
        {
            if (_activeNavGo != null) Destroy(_activeNavGo);
            _activeNavGo = null;
            _activeNavPopup = null;
        }

        public bool DebugIsReplayContinueOpen() => _activeNavPopup != null && _activeNavPopup.gameObject.activeSelf;

        public int DebugCurrentIndex() => _index;

        public void DebugTriggerReplay()
        {
            if (_activeNavPopup != null && _activeNavPopup.replayButton != null)
                _activeNavPopup.replayButton.onClick.Invoke();
        }

        public void DebugTriggerContinue()
        {
            if (_activeNavPopup != null && _activeNavPopup.continueButton != null)
                _activeNavPopup.continueButton.onClick.Invoke();
        }

        private IEnumerator WaitUntilSkipped(float seconds)
        {
            float elapsed = 0f;
            while (!_skip && elapsed < seconds)
            {
                if (!_paused) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            while (_paused) yield return null;
            _skip = false;
        }

        private void OnStageTap()
        {
            if (!_busy || _story == null || _index < 0 || _index >= _story.beats.Length) return;
            string kind = _story.beats[_index].kind;
            if (kind == "line" || kind == "click" || kind == "tap" || string.IsNullOrEmpty(kind)) _skip = true;
        }

        private IEnumerator ClickStep(L0V14Beat beat)
        {
            ShowClickHotspot(beat);
            while (!_hotspotClicked && !_skip) yield return null;
            HideHotspot();
            _skip = false;
        }

        private void ShowClickHotspot(L0V14Beat beat)
        {
            if (_hotspotRoot == null || beat == null) return;
            Vector2 pos = HotspotPosition(beat.target);
            _hotspotRoot.anchoredPosition = new Vector2((pos.x - 512f) * L0UI.Scale, -(pos.y - 384f) * L0UI.Scale);
            if (_hotspotText != null) _hotspotText.text = Tr(beat.en, beat.zh);
            if (_hotspotIcon != null)
            {
                Sprite icon = ResolveArt(beat.target, beat.target);
                _hotspotIcon.sprite = icon;
                _hotspotIcon.enabled = icon != null;
            }
            _hotspotClicked = false;
            _hotspotRoot.gameObject.SetActive(true);
        }

        private static Vector2 HotspotPosition(string target)
        {
            switch (target)
            {
                case "curtain": return new Vector2(512f, 235f);
                case "bear": return new Vector2(665f, 415f);
                case "toy": return new Vector2(415f, 470f);
                case "ball": return new Vector2(435f, 525f);
                case "dog": return new Vector2(330f, 420f);
                case "phone": return new Vector2(600f, 375f);
                default: return new Vector2(512f, 390f);
            }
        }

        private void OnHotspotClick()
        {
            if (_hotspotRoot == null || !_hotspotRoot.gameObject.activeSelf) return;
            string target = _story != null && _index >= 0 && _index < _story.beats.Length ? _story.beats[_index].target : "";
            PlaySfx(target == "curtain" ? "sfx_cloth1.wav" : "sfx_soft1.wav");
            _hotspotClicked = true;
        }

        private void HideHotspot()
        {
            if (_hotspotRoot != null)
            {
                _hotspotRoot.gameObject.SetActive(false);
                _hotspotRoot.localScale = Vector3.one;
            }
            _hotspotClicked = false;
        }

        private IEnumerator SpeakStep(L0V14Beat beat)
        {
            if (speechPrefab == null || overlayMount == null) yield break;
            if (!string.IsNullOrEmpty(beat.promptEn))
            {
                SetCaptionText(beat.promptEn, beat.promptZh);
                PlayVoice(VoiceFor(beat.promptAudioEn, beat.promptAudioZh), beat.promptAudioEn);
            }

            var go = Instantiate(speechPrefab, overlayMount, false);
            var view = go.GetComponent<L0V14SpeechPopup>();
            bool done = false;
            Sprite art = ResolveArt(beat.art, beat.target);
            view.Open(art, beat.en, SpeechGoal(beat), English,
                () => PlayVoice(VoiceFor(beat.audioEn, beat.audioZh), beat.audioEn),
                () => { done = true; });
            while (!done) yield return null;
            PlaySfx(English ? "success" : "success-zh");
            view.Close();
            Destroy(go);
            ObserveInteraction(beat);
        }

        private IEnumerator ChoiceStep(L0V14Beat beat)
        {
            if (choicePrefab == null || overlayMount == null) yield break;
            var options = beat.choices;
            if (options == null || options.Length == 0)
            {
                options = new[]
                {
                    new L0V14ChoiceOption { id = beat.answer, art = beat.answer, label = beat.answer, labelEn = beat.answer, labelZh = beat.answer },
                    new L0V14ChoiceOption { id = "bear", art = "bear", label = "bear", labelEn = "bear", labelZh = "bear" }
                };
            }

            var sprites = new Sprite[options.Length];
            for (int i = 0; i < options.Length; i++)
                sprites[i] = ResolveArt(options[i] != null ? options[i].art : null, options[i] != null ? options[i].id : null);

            var go = Instantiate(choicePrefab, overlayMount, false);
            var view = go.GetComponent<L0V14ChoicePopup>();
            bool done = false;
            view.OpenMode(beat.mode, beat.en, ChoiceInstruction(beat), MatchInstruction(), options, sprites, beat.answer, English,
                () => PlayVoice(VoiceFor(beat.audioEn, beat.audioZh), beat.audioEn),
                (en, zh) => PlayVoice(VoiceFor(en, zh), en),
                ok => PlaySfx(ok ? (English ? "success" : "success-zh") : (English ? "retry-en" : "retry")),
                () => { done = true; });
            while (!done) yield return null;
            view.Close();
            Destroy(go);
            ObserveInteraction(beat);

            if (!string.IsNullOrEmpty(beat.correctEn))
            {
                SetCaptionText(beat.correctEn, beat.correctZh);
                PlayVoice(VoiceFor(beat.correctAudioEn, beat.correctAudioZh), beat.correctAudioEn);
                float correctWait = _voice.clip != null ? _voice.clip.length + 0.35f : 1.4f;
                yield return WaitUntilSkipped(correctWait);
            }
        }

        private void ObserveInteraction(L0V14Beat beat)
        {
            if (beat == null) return;
            AwardInteractionMatches((beat.en ?? "") + " " + (beat.answer ?? ""));
        }

        private IEnumerator Finish()
        {
            if (PlayerPrefs.GetInt(SaveKey + ".done", 0) == 0)
            {
                PlayerPrefs.SetInt(SaveKey + ".done", 1);
                PlayerPrefs.Save();
                L0V14Link.CompleteStory(_state, _content, StoryId);
                _state = L0SaveService.Load();
                RefreshHeader();
            }
            yield return ShowEnding();
        }

        private IEnumerator ShowEnding()
        {
            if (endingPrefab == null || overlayMount == null) yield break;
            var go = Instantiate(endingPrefab, overlayMount, false);
            var view = go.GetComponent<L0V14EndingPopup>();
            bool closed = false;
            string endingTitle = Tr(_story.endingEn, _story.endingZh);
            if (string.IsNullOrEmpty(endingTitle)) endingTitle = TitleEn;
            view.Open(ResolveArt(_story.endingArt, "sleep"), endingTitle, 1, English,
                () => { closed = true; GoBack(); },
                () => { closed = true; Destroy(go); ResetShelf(); PlayBeat(0, false); },
                _popups != null ? _popups.endingHomeEn : null,
                _popups != null ? _popups.endingHomeZh : null,
                _popups != null ? _popups.endingReplayEn : null,
                _popups != null ? _popups.endingReplayZh : null);
            while (!closed) yield return null;
        }

        private void OpenPause()
        {
            if (pausePrefab == null || overlayMount == null) return;
            var go = Instantiate(pausePrefab, overlayMount, false);
            var view = go.GetComponent<L0V14PausePopup>();
            _paused = true;
            if (_voice != null) _voice.Pause();
            SetChromeVisible(false);
            view.Open(English, _musicOn, _zoom,
                () =>
                {
                    view.Close();
                    Destroy(go);
                    _paused = false;
                    if (_voice != null) _voice.UnPause();
                    SetChromeVisible(true);
                },
                on => { _musicOn = on; _state.musicEnabled = on; L0SaveService.Save(_state); SyncAudioState(); RefreshHeader(); },
                SetZoom);
        }

        private void SetChromeVisible(bool visible)
        {
            if (narration != null) narration.gameObject.SetActive(visible);
            if (footer != null) footer.gameObject.SetActive(visible);
            var parent = narration != null ? narration.parent : null;
            if (parent != null)
            {
                var stripRoot = parent.Find("WordStripRoot");
                if (stripRoot != null) stripRoot.gameObject.SetActive(visible);
            }
            if (stripItems != null)
                foreach (var item in stripItems)
                    if (item != null && item.root != null) item.root.gameObject.SetActive(visible);
            if (_activeNavPopup != null) _activeNavPopup.SetButtonsVisible(visible);
        }

        private void OpenGloss()
        {
            if (_story == null || _index < 0 || _index >= _story.beats.Length) return;
            var beat = _story.beats[_index];
            var words = WordsIn((beat.en ?? "") + " " + (beat.zh ?? ""));
            string id = words.Count > 0 ? words[0] : (_shelfWords.Length > 0 ? _shelfWords[0].id : null);
            OpenGlossForWord(id);
        }

        private void OpenGlossForWord(string wordId)
        {
            if (glossPrefab == null || overlayMount == null || string.IsNullOrEmpty(wordId)) return;
            var word = L0Data.Word(wordId);
            if (word == null) return;
            string line = _story != null && _index >= 0 && _index < _story.beats.Length ? _story.beats[_index].en : word.id;

            var go = Instantiate(glossPrefab, overlayMount, false);
            var view = go.GetComponent<L0V14GlossPopup>();
            view.Open(ResolveArt(wordId, wordId), word.id, word.zh, line, English,
                () => PlayVoice("word-" + wordId + "_en.mp3", "word-" + wordId + ".mp3"),
                () => { view.Close(); Destroy(go); },
                () => { view.Close(); Destroy(go); GoBack(); });
        }

        // ------------------------------------------------------------ ui helpers
        private void UpdateCaptions(L0V14Beat beat)
        {
            SetCaptionText(beat.en, beat.zh);
        }

        private void SetCaptionText(string en, string zh)
        {
            if (captionPrimary != null)
            {
                captionPrimary.richText = true;
                captionPrimary.text = LinkifyCaption(en);
            }
            if (captionSecondary != null)
            {
                bool show = !English && !string.IsNullOrEmpty(zh);
                captionSecondary.gameObject.SetActive(show);
                captionSecondary.text = zh;
            }
            if (narration != null) narration.gameObject.SetActive(!string.IsNullOrEmpty(en));
        }

        private string LinkifyCaption(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var forms = new List<string>();
            var ids = new Dictionary<string, string>();
            for (int i = 0; i < _shelfWords.Length; i++)
            {
                foreach (var form in _shelfWords[i].forms)
                {
                    string key = form.ToLowerInvariant();
                    if (!ids.ContainsKey(key))
                    {
                        ids[key] = _shelfWords[i].id;
                        forms.Add(form);
                    }
                }
            }
            foreach (var word in L0Data.Words)
            {
                if (word == null || string.IsNullOrEmpty(word.id) || word.id.Length < 2) continue;
                string form = word.id.Replace("-", " ");
                string key = form.ToLowerInvariant();
                if (!ids.ContainsKey(key))
                {
                    ids[key] = word.id;
                    forms.Add(form);
                }
            }
            forms.Sort((a, b) => b.Length.CompareTo(a.Length));
            if (forms.Count == 0) return text;
            string pattern = string.Join("|", forms.ConvertAll(f => Regex.Escape(f)).ToArray());
            var regex = new Regex("(?<![A-Za-z0-9_])(" + pattern + ")(?![A-Za-z0-9_])", RegexOptions.IgnoreCase);
            return regex.Replace(text, match =>
            {
                string id;
                if (!ids.TryGetValue(match.Value.ToLowerInvariant(), out id)) return match.Value;
                return "<link=\"" + id + "\"><color=#6b3fa0><u>" + match.Value + "</u></color></link>";
            });
        }

        private void UpdateStrip(L0V14Beat beat)
        {
            if (stripItems == null || beat == null) return;
            int[] added = ScanShelf(beat.en);
            if (!_observedBeats.Contains(_index) && !string.IsNullOrWhiteSpace(beat.en))
            {
                _observedBeats.Add(_index);
                for (int i = 0; i < _shelfCounts.Length && i < added.Length; i++)
                    _shelfCounts[i] += added[i];
            }
            RenderShelf(added);
        }

        private static ShelfWord W(string id, string label, params string[] forms)
        {
            return new ShelfWord { id = id, label = label, forms = forms };
        }

        private static ShelfWord[] ShelfFor(string storyId)
        {
            if (storyId == "lesson2")
                return new[]
                {
                    W("ball", "ball", "ball", "balls"),
                    W("puppy", "puppy", "puppy", "puppies"),
                    W("walk", "walk", "walk", "walking", "walks"),
                    W("run", "run", "run", "running", "runs")
                };
            if (storyId == "story3")
                return new[]
                {
                    W("moon", "moon", "moon", "moons"),
                    W("open", "open", "open", "opens", "opened", "opening"),
                    W("close", "close", "close", "closes", "closed", "closing"),
                    W("good-night", "Good night!", "good night")
                };
            return new[]
            {
                W("bear", "bear", "bear", "bears"),
                W("sun", "sun", "sun"),
                W("sleep", "sleep", "sleep", "sleeping", "sleeps"),
                W("wake-up", "Wake up!", "wake up", "wakes up", "waking up", "woke up")
            };
        }

        private void ResetShelf(int preobserveBefore = 0)
        {
            _shelfWords = ShelfFor(StoryId);
            _shelfCounts = new int[_shelfWords.Length];
            _observedBeats.Clear();
            _completedInteractions.Clear();
            BuildShelfRegex();

            if (_story != null)
            {
                int limit = Mathf.Clamp(preobserveBefore, 0, _story.beats.Length);
                for (int i = 0; i < limit; i++) ObserveBeat(i, _story.beats[i].en);
            }
            RenderShelf(new int[_shelfWords.Length]);
        }

        private void BuildShelfRegex()
        {
            _formToSlot = new Dictionary<string, int>();
            var forms = new List<string>();
            for (int i = 0; i < _shelfWords.Length; i++)
                foreach (var form in _shelfWords[i].forms)
                {
                    string key = form.ToLowerInvariant();
                    if (_formToSlot.ContainsKey(key)) continue;
                    _formToSlot[key] = i;
                    forms.Add(form);
                }
            forms.Sort((a, b) => b.Length.CompareTo(a.Length));
            if (forms.Count == 0)
            {
                _shelfRegex = null;
                return;
            }
            string pattern = string.Join("|", forms.ConvertAll(f => Regex.Escape(f)).ToArray());
            _shelfRegex = new Regex("(?<![A-Za-z0-9_])(" + pattern + ")(?![A-Za-z0-9_])", RegexOptions.IgnoreCase);
        }

        private int[] ScanShelf(string text)
        {
            var counts = new int[_shelfWords.Length];
            if (_shelfRegex == null || string.IsNullOrEmpty(text)) return counts;
            foreach (Match match in _shelfRegex.Matches(text))
            {
                int slot;
                if (_formToSlot.TryGetValue(match.Value.ToLowerInvariant(), out slot) && slot >= 0 && slot < counts.Length)
                    counts[slot]++;
            }
            return counts;
        }

        private void ObserveBeat(int beatIndex, string text)
        {
            if (_observedBeats.Contains(beatIndex) || string.IsNullOrWhiteSpace(text)) return;
            _observedBeats.Add(beatIndex);
            int[] added = ScanShelf(text);
            for (int i = 0; i < _shelfCounts.Length && i < added.Length; i++) _shelfCounts[i] += added[i];
        }

        private void RenderShelf(int[] activeCounts)
        {
            if (stripItems == null) return;
            for (int i = 0; i < stripItems.Length; i++)
            {
                var item = stripItems[i];
                if (item == null || item.root == null) continue;
                if (i >= _shelfWords.Length)
                {
                    item.root.gameObject.SetActive(false);
                    continue;
                }

                bool active = activeCounts != null && i < activeCounts.Length && activeCounts[i] > 0;
                item.root.gameObject.SetActive(true);
                if (item.word != null)
                {
                    item.word.text = _shelfWords[i].label;
                    item.word.color = active ? L0V14Spec.Purple : L0V14Spec.Hex("#5a6856");
                }
                if (item.count != null) item.count.text = _shelfCounts[i].ToString();
                if (item.background != null)
                {
                    item.background.sprite = active ? stripActiveSprite : null;
                    item.background.color = active ? Color.white : new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        private void RefreshShelfDisplay()
        {
            if (_story == null || _index < 0 || _index >= _story.beats.Length) return;
            RenderShelf(ScanShelf(_story.beats[_index].en));
        }

        private void AwardInteractionMatches(string text)
        {
            if (_completedInteractions.Contains(_index)) return;
            _completedInteractions.Add(_index);
            int[] matched = ScanShelf(text);
            for (int i = 0; i < _shelfCounts.Length && i < matched.Length; i++)
                if (matched[i] > 0) _shelfCounts[i]++;
            RefreshShelfDisplay();
        }

        private Sprite ArtFor(L0V14Beat beat)
        {
            var words = WordsIn(beat.en + " " + beat.zh);
            return words.Count > 0 ? ArtForWord(words[0]) : null;
        }

        private Sprite ArtForStory() => ArtForWord("sleep");

        private readonly System.Collections.Generic.Dictionary<string, Sprite> _wordArt =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        private Sprite ArtForWord(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_wordArt.TryGetValue(id, out var cached)) return cached;
            var ctx = L0DemoContext.Current;
            var sheet = ctx != null ? ctx.Sprite("word." + id) : null;
            if (sheet == null) { _wordArt[id] = null; return null; }
            var r = sheet.rect;
            var frame = new Rect(r.x, r.y + r.height * 0.5f, r.width * 0.5f, r.height * 0.5f);
            var sprite = Sprite.Create(sheet.texture, frame, new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "word_" + id + "_f0";
            _wordArt[id] = sprite;
            return sprite;
        }

        private Sprite ResolveArt(string primary, string fallback)
        {
            string[] keys = { primary, fallback };
            foreach (string original in keys)
            {
                string key = CanonicalArtKey(original);
                Sprite sprite = ArtForWord(key);
                if (sprite != null) return sprite;
                if (key != original)
                {
                    sprite = ArtForWord(original);
                    if (sprite != null) return sprite;
                }
            }
            if (_artLib != null)
            {
                foreach (string original in keys)
                {
                    string key = CanonicalArtKey(original);
                    Sprite sprite = _artLib.Get(key);
                    if (sprite != null) return sprite;
                    if (key != original)
                    {
                        sprite = _artLib.Get(original);
                        if (sprite != null) return sprite;
                    }
                }
            }
            return null;
        }

        private static string CanonicalArtKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            switch (key)
            {
                case "bear-awake": return "bear";
                case "day-puppy-run": return "run";
                case "bedtime-closed": return "close";
                case "bedtime-sleep": return "sleep";
                case "bedtime-toy-good-night": return "sleep";
                case "bedtime-luna-wakes-up": return "sun";
                case "awake": return "happy";
                case "morning-toy": return "play";
                case "moon": return "good-night";
                case "puppy": return "run";
                case "curtain": return "close";
                case "toy": return "play";
                case "phone": return "listen";
                case "dog": return "run";
                default: return key;
            }
        }

        private void BuildHoverLabel()
        {
            if (stage == null) return;
            var root = L0UI.Node(stage.transform.parent, "HoverLabel", 412f, 520f, 240f, 46f);
            _hotspotRoot = root;
            var bg = root.gameObject.GetOrAdd<Image>();
            bg.sprite = hoverSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 0.965f, 0.875f, 0.96f);
            bg.raycastTarget = true;
            _hotspotButton = root.gameObject.GetOrAdd<UIButtonSuper>();
            _hotspotButton.targetGraphic = bg;
            _hotspotButton.transition = Selectable.Transition.None;
            _hotspotButton.onClick.AddListener(OnHotspotClick);

            _hotspotIcon = L0UI.LImg(root, "Icon", 10f, 7f, 32f, 32f, Color.white, null, false, true);
            _hotspotIcon.enabled = false;
            _hotspotIcon.raycastTarget = false;
            _hotspotText = L0UI.LTxt(root, "Label", Tr("Tap here", "点这里"), 48f, 10f, 184f, 26f, 13f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, false);
            _hotspotText.raycastTarget = false;
            _hoverLabel = root.gameObject;
            _hoverLabel.SetActive(false);
        }

        // ------------------------------------------------------------ audio
        private void PlayVoice(string file, string fallback)
        {
            var clip = Clip(file) ?? Clip(fallback);
            _voice.Stop();
            _voice.clip = clip;
            if (clip == null) return;
            _voice.Play();
        }

        private string VoiceFor(string en, string zh)
        {
            return English ? en : (!string.IsNullOrEmpty(zh) ? zh : en);
        }

        private void PlaySfx(string key)
        {
            var clip = Clip(key);
            if (clip != null) _sfx.PlayOneShot(clip, 0.7f);
        }

        private void SyncAudioState()
        {
            bool muted = _state != null && _state.soundMuted;
            if (_voice != null) _voice.mute = muted;
            if (_sfx != null) _sfx.mute = muted;
            if (_bgm != null)
            {
                _bgm.mute = muted || !_musicOn;
                if (!_bgm.mute && _bgm.clip != null && !_bgm.isPlaying) _bgm.Play();
            }
        }

        private AudioClip Clip(string file)
        {
            return _audioLib != null ? _audioLib.Get(file) : null;
        }

        private string Tr(string en, string zh) => English || string.IsNullOrEmpty(zh) ? en : zh;

        private static List<string> WordsIn(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            string norm = text.ToLowerInvariant().Replace("-", " ").Replace("’", "'");
            foreach (var w in L0Data.Words)
            {
                string needle = w.id.ToLowerInvariant().Replace("-", " ");
                if (needle.Length < 2) continue;
                int at = norm.IndexOf(needle, StringComparison.Ordinal);
                if (at < 0) continue;
                bool leftOk = at == 0 || !char.IsLetter(norm[at - 1]);
                int end = at + needle.Length;
                bool rightOk = end >= norm.Length || !char.IsLetter(norm[end]);
                if (leftOk && rightOk && !list.Contains(w.id)) list.Add(w.id);
            }
            return list;
        }
    }
}
