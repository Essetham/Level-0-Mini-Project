using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public sealed class L0GameMagic : L0ArcadeGameBase
    {
        private enum Phase { Prepared, Change, Listen, Entrance, Cut, Demo, Play, Acting, PhraseHit, Exit, Finale, Curtain }

        private static readonly Color Ink = L0Colors.Hex("#49344c");
        private static readonly Color Cream = L0Colors.Hex("#fff1ce");
        private static readonly string[] Words = { "walk", "run", "stop", "sit", "stand", "open", "close" };
        private static readonly int[] ActionBeats = { 3, 2, 2, 3, 2, 3, 2 };
        private readonly Button[] _keys = new Button[7];
        private readonly Image[] _actLights = new Image[3];
        private readonly Image[] _tickets = new Image[3];
        private readonly Image[] _shells = new Image[4];
        private readonly Image[] _script = new Image[5];
        private readonly Image[] _instructionSlots = new Image[5];
        private readonly TextMeshProUGUI[] _instructionText = new TextMeshProUGUI[5];
        private readonly Image[] _instructionStars = new Image[5];
        private readonly bool[] _cut = new bool[7];
        private readonly bool[] _keyAnimating = new bool[7];
        private readonly Vector2[] _keyRestPositions = new Vector2[7];
        private readonly List<string> _queue = new List<string>();
        private RectTransform _keyRoot;
        private RectTransform _stageClip;
        private RectTransform _director;
        private RectTransform _raisedCard;
        private TextMeshProUGUI _raisedText;
        private Button _replay;
        private Button _coachReplay;
        private CanvasGroup _replayGroup;
        private Image _replayIcon;
        private TextMeshProUGUI _cueText;
        private Image _phaseIcon;
        private Image _lobbySound;
        private L0MagicStageView _stage;
        private bool _scoreStarted;
        private float _vanishUntil;
        private L0ArcadeBeatClock _clock;
        private IDisposable _nextBeat;
        private Sequence _raiseSequence;
        private L0MagicRound[][] _rounds;
        private Phase _phase;
        private int _practiceIndex;
        private int _act;
        private int _round;
        private int _entered;
        private int _performed;
        private int _successful;
        private int _mistakes;
        private int _audience = 3;
        private int _listenGeneration;
        private bool _prepared;
        private bool _begun;
        private bool _performing;
        private bool _pendingMistake;
        private bool _appPaused;
        private bool _restartAfterVisibility;
        private bool _rewardAwarded;
        private bool _rewardRecorded;
        private string _expected;
        private string _failedWord;
        private string _assistWord;
        private float _elapsed;

        public override string Title => "Magic Moves";
        public override string ResultDetail => _successful + " / 11" +
            (string.IsNullOrEmpty(_failedWord) ? "" : "\n" + _failedWord);
        public bool RewardRecorded => _rewardRecorded;

        private L0MagicRound CurrentRound =>
            _rounds != null && _act >= 0 && _act < _rounds.Length && _round >= 0 && _round < _rounds[_act].Length
                ? _rounds[_act][_round] : null;

        public override void Prepare(bool challenge)
        {
            if (_prepared) return;
            Challenge = challenge;
            Ctx?.Audio?.StopVoice();
            Ctx?.Audio?.SetMusicSuppressed(this, true);
            BuildUI();
            _stage.Contact += OnStageContact;
            _phase = Phase.Prepared;
            _prepared = true;
            RefreshKeys();
        }

        public override void Begin(bool challenge)
        {
            if (!_prepared) Prepare(challenge);
            if (_begun) return;
            _begun = true;
            Challenge = challenge;
            _stage.StartStage();
            if (!challenge)
            {
                int saved = Ctx.State.GamePracticeCount(3);
                _practiceIndex = _assistWord != null ? Array.IndexOf(Words, _assistWord) :
                    saved < Words.Length ? Mathf.Clamp(saved, 0, Words.Length - 1) : 0;
                Preposition(Words[_practiceIndex]);
                StartPracticeWord();
                return;
            }
            _rounds = L0MagicRoundFactory.Create(() => UnityEngine.Random.value);
            _act = _round = _successful = 0;
            _audience = 3;
            _clock = new L0ArcadeBeatClock();
            _clock.Beat += _stage.Pulse;
            _scoreStarted = true;
            _clock.Start(1);
            _stage.SetAudience(3);
            SetAct(1);
            _phase = Phase.Change;
            RefreshUI();
            Later(.4f, () => BeginRound(0f));
        }

        private void BuildUI()
        {
            for (int i = 0; i < 4; i++)
            {
                _shells[i] = L0UI.LocalPng(Root, "Shell" + i, 0, -77, 1024, 768, "png.native.magic.stage.shell_" + i);
                _shells[i].preserveAspect = false;
                _shells[i].gameObject.SetActive(i == 0);
            }
            for (int i = 0; i < 3; i++)
            {
                _actLights[i] = L0UI.LImg(Root, "ActLight" + i, 45f + i * 14f, 34.5f, 8.2f, 8.2f,
                    new Color(.94f, .84f, .76f, .23f), "ui.rounded.12", true);
                _actLights[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
                _tickets[i] = Native(Root, "Ticket" + i, 891f + i * 28f, 30f, 26f, 18f, "ticket");
                _tickets[i].gameObject.SetActive(false);
            }
            _replay = L0UI.LBtn(Root, "ReplayCue", 474f, 12f, 76f, 54f, L0Colors.Hex("#f4c484"), 27f,
                "ui.rounded.48", Replay);
            ((RectTransform)_replay.transform).pivot = new Vector2(.5f, .5f);
            ((RectTransform)_replay.transform).anchoredPosition = new Vector2(512f, -39f) * L0UI.Scale;
            _replayGroup = _replay.gameObject.GetOrAdd<CanvasGroup>();
            _replayIcon = Native(_replay.transform, "Icon", 23f, 12f, 30f, 30f, "icon_sound");
            _replayIcon.color = L0Colors.Hex("#6a3d2a");
            _cueText = L0UI.LTxt(_replay.transform, "Word", "", 47, 0, 75, 54, 25, Ink,
                TextAlignmentOptions.Center, true, false);
            ApplyMagicFace(_cueText, Ctx.Config.magicCommandFont, -2.5f);
            _phaseIcon = Native(Root, "PhaseIcon", 460f, 27f, 20f, 20f, "icon_eye");
            _phaseIcon.color = L0Colors.Hex("#f8d6a4");
            _phaseIcon.gameObject.SetActive(false);
            for (int i = 0; i < _script.Length; i++)
            {
                _script[i] = L0UI.LImg(Root, "Script" + i, 470f + i * 17f, 66f, 10f, 10f,
                    L0Colors.Hex("#6f505b"), "ui.rounded.12", true);
                _script[i].gameObject.SetActive(false);
            }
            L0UI.LImg(Root, "StageShadow", 34.8125f, 82.125f, 954.375f, 479.25f,
                new Color(.055f, .027f, .055f, .7f), "ui.rounded.32", true);
            L0UI.LImg(Root, "StageBorder", 34.8125f, 78.125f, 954.375f, 479.25f,
                L0Colors.Hex("#a97870"), "ui.rounded.32", true);
            _stageClip = L0UI.Local(Root, "Stage", 35.8125f, 79.125f, 952.375f, 477.25f);
            _stageClip.gameObject.GetOrAdd<CanvasRenderer>();
            var clipGraphic = _stageClip.gameObject.GetOrAdd<L0RoundedMask>();
            clipGraphic.Radius = 22.55f * L0UI.Scale;
            clipGraphic.raycastTarget = false;
            var clip = _stageClip.gameObject.GetOrAdd<Mask>();
            clip.showMaskGraphic = false;
            _stage = _stageClip.gameObject.GetOrAdd<L0MagicStageView>();
            _stage.Initialize(Ctx, _stageClip);
            BuildDirector();
            for (int i = 0; i < _instructionSlots.Length; i++)
            {
                _instructionSlots[i] = L0UI.LImg(_stageClip, "Instruction" + i, 808f, 40f + i * 57f, 128f, 48f,
                    new Color(.19f, .11f, .22f, .66f), "ui.rounded.12", true);
                _instructionText[i] = L0UI.LTxt(_instructionSlots[i].transform, "Word", "", 0, 0, 128, 48,
                    23, Ink, TextAlignmentOptions.Center, true, false);
                ApplyMagicFace(_instructionText[i], Ctx.Config.magicCommandFont, -2.5f);
                _instructionStars[i] = Native(_instructionSlots[i].transform, "Queued", 55.8f, 15.8f, 16.4f, 16.4f, "icon_sparkle");
                _instructionStars[i].color = L0Colors.Hex("#ffe3a7");
                _instructionStars[i].gameObject.SetActive(false);
                _instructionSlots[i].gameObject.SetActive(false);
            }
            _keyRoot = L0UI.Local(Root, "Keys", 0, 580.40625f, 1024, 98.296875f);
            for (int i = 0; i < Words.Length; i++)
            {
                var word = Words[i];
                var shadow = L0UI.LImg(_keyRoot, "KeyShadow_" + word, 0, 4, 127.56f, 98.3f,
                    L0Colors.Hex("#120b1b"), "ui.rounded.12", true);
                var face = L0UI.LImg(shadow.transform, "Key_" + word, 0, -4, 127.56f, 98.3f,
                    Cream, "ui.rounded.12", true);
                _keys[i] = L0UI.MakeButton(face.rectTransform, face, () => Choose(word));
                var label = L0UI.LTxt(face.transform, "Label", word, 0, 0, 127.56f, 98.3f, 33.28f,
                    L0Colors.Hex("#3f2845"), TextAlignmentOptions.Center, true, false);
                ApplyMagicFace(label, Ctx.Config.magicCommandFont, -2.5f);
            }
        }

        private void BuildDirector()
        {
            _director = L0UI.Local(_stageClip, "Director", 373f, 352f, 225.3f, 161.2f);
            Native(_director, "Body", 0, 0, 225.3f, 161.2f, "director");
            _raisedCard = L0UI.Local(_director, "RaisedCard", 54f, -56f, 131f, 77f);
            L0UI.LFullImg(_raisedCard, "Border", L0Colors.Hex("#fff4c6"), "ui.rounded.12");
            L0UI.LImg(_raisedCard, "Face", 2f, 2f, 127f, 73f, L0Colors.Hex("#f9e3a6"), "ui.rounded.12", true);
            _raisedText = L0UI.LTxt(_raisedCard, "Word", "", 0, 0, 131, 77, 35,
                L0Colors.Hex("#4a3046"), TextAlignmentOptions.Center, true, false);
            ApplyMagicFace(_raisedText, Ctx.Config.magicCommandFont, -2.5f);
            _director.gameObject.SetActive(false);
        }

        private static Image Native(Transform parent, string name, float x, float y, float w, float h, string part)
        {
            var image = L0UI.LocalPng(parent, name, x, y, w, h, "png.native.magic.stage." + part);
            if (image.sprite == null) throw new InvalidOperationException("Missing Magic native layer " + part);
            return image;
        }

        private static void ApplyMagicFace(TextMeshProUGUI text, TMP_FontAsset font, float spacing)
        {
            if (font != null) text.font = font;
            text.fontStyle = FontStyles.Normal;
            text.fontWeight = FontWeight.Regular;
            text.characterSpacing = spacing;
        }

        public override void PopulateLobby(RectTransform parent, Action practice, Action challenge)
        {
            bool ready = Ctx.State.GamePracticeCount(3) >= Words.Length;
            var dim = L0UI.LFullImg(parent, "Dim", L0Colors.Hex("#2811204d"));
            dim.raycastTarget = true;
            var surface = Native(parent, "IntroSurface", 94.5625f, 75.890625f, 835, 617, "intro_surface");
            surface.preserveAspect = false;
            var panel = L0UI.Local(parent, "Intro", 194.5625f, 175.890625f, 634.875f, 416.21875f);
            var art = L0UI.Local(panel, "IntroArt", 158.75f, 30.7f, 317.4f, 192f);
            var hatRabbit = Native(art, "HatRabbit", 0, 0, 317.4f, 192f, "intro_hat_rabbit");
            hatRabbit.rectTransform.pivot = new Vector2(.5f, .5f);
            hatRabbit.rectTransform.anchoredPosition += new Vector2(317.4f / 2f, -192f / 2f) * L0UI.Scale;
            if (!ready)
            {
                var card = L0UI.Local(art, "IntroCard", 230f, 80f, 66.65f, 83.3f);
                card.localRotation = Quaternion.Euler(0, 0, -9f);
                L0UI.LImg(card, "Shadow", 0, 4.5f, 66.65f, 83.3f, new Color(.67f, .47f, .34f, .35f), "ui.rounded.12", true);
                L0UI.LImg(card, "Border", 0, 0, 66.65f, 83.3f, L0Colors.Hex("#ac7858"), "ui.rounded.12", true);
                L0UI.LImg(card, "Face", 2, 2, 62.65f, 79.3f, L0Colors.Hex("#fff0cb"), "ui.rounded.12", true);
                var sparkle = Native(card, "Sparkle", 14, 18, 38, 48, "icon_sparkle");
                sparkle.color = L0Colors.Hex("#885c62");
                var hand = Native(card, "Hand", 47, 57, 48, 60, "icon_hand");
                hand.rectTransform.localRotation = Quaternion.Euler(0, 0, 22f);
            }
            if (!ready)
            {
                var title = L0UI.LTxt(panel, "Title", "Magic Moves", 20, 230, 595, 76, 61.44f,
                    L0Colors.Hex("#5c3328"), TextAlignmentOptions.Center, true, false);
                ApplyMagicFace(title, Ctx.Config.magicDisplayFont, -3f);
            }
            var primary = L0UI.LBtn(panel, "Primary", 194.5f, ready ? 280f : 309f, 246, 72,
                L0Colors.Hex("#31644e"), 36, "ui.rounded.48", ready ? challenge : practice);
            var play = Native(primary.transform, "Play", 39, 21, 25, 25, "icon_play");
            play.color = L0Colors.Hex("#fffdf0");
            L0UI.LTxt(primary.transform, "Label", ready ? Ctx.Text("Start challenge", "开始挑战") : Ctx.Text("Start practice", "开始练习"), 70, 0, 145, 70, 29,
                L0Colors.Hex("#fffdf0"), TextAlignmentOptions.Center, true, false);
            if (ready)
            {
                var replay = L0UI.LBtn(panel, "Practice", 214, 362, 205, 44, Color.clear, 0, null, practice);
                L0UI.LTxt(replay.transform, "Label", Ctx.Text("Practice", "练习一下"), 0, 0, 205, 44, 20,
                    L0Colors.Hex("#415d4e"), TextAlignmentOptions.Center, true, false);
            }
            var back = L0UI.LBtn(panel, "Back", 24, 23, 54, 54, L0Colors.Hex("#fff5e2"),
                27, "ui.rounded.48", Screen.ExitArcade);
            var backIcon = Native(back.transform, "Icon", 13, 13, 28, 28, "icon_back");
            backIcon.color = L0Colors.Hex("#23483a");
            var sound = L0UI.LBtn(panel, "Sound", 557, 23, 54, 54, L0Colors.Hex("#fff5e2"),
                27, "ui.rounded.48", Screen.ToggleArcadeSound);
            _lobbySound = Native(sound.transform, "Icon", 13, 13, 28, 28, Ctx.State.soundMuted ? "icon_mute" : "icon_sound");
            _lobbySound.color = L0Colors.Hex("#573e32");
        }

        public override void OnSoundChanged()
        {
            if (_coachReplay != null) _coachReplay.interactable = !Ctx.State.soundMuted;
            if (_lobbySound != null)
                L0UI.SetPng(_lobbySound, "png.native.magic.stage.icon_" + (Ctx.State.soundMuted ? "mute" : "sound"));
            if (!_begun || Stopped || FinishedOnce) return;
            if (Challenge && _phase == Phase.Listen) StartListening();
            else if (!Challenge && _phase == Phase.Play && !Ctx.State.soundMuted) SpeakWord(_expected);
            RefreshUI();
        }

        private float SpeakWord(string word) => Ctx?.Audio?.PlayVoice("magic.voice." + word) ?? 0f;

        private void PlayAction(string id, bool demonstration = false)
        {
            Ctx?.Audio?.PlaySfx("magic.action." + id, demonstration ? .62f : 1f);
        }

        private void PlayAccept(int index)
        {
            if (index < 0) return;
            index = Math.Min(index / 7, 2) * 7 + index % 7;
            Ctx?.Audio?.PlaySfx("magic.accept." + index);
        }

        private void PlayReact(string reaction, float crowd)
        {
            crowd = Mathf.Clamp01(crowd);
            if (reaction == "leave") { Ctx?.Audio?.PlaySfx("magic.leave", .58f + .42f * crowd); return; }
            if (crowd <= 0f) return;
            float scale = .2f + .8f * crowd;
            if (reaction == "approve") Ctx?.Audio?.PlaySfx("magic.crowd.approve", .47f * scale);
            else if (reaction == "cheer") Ctx?.Audio?.PlaySfx("magic.crowd.cheer", (.81f + .07f * (_act + 1)) * scale);
            else if (reaction == "boo") Ctx?.Audio?.PlaySfx("magic.crowd.boo", .84f * scale);
        }

        private void PlayPhrase(L0BeatInfo beat, float crowd)
        {
            Ctx?.Audio?.PlaySfx("magic.phrase." + (int)((beat.beat - 1) / 4 % 4));
            crowd = Mathf.Clamp01(crowd);
            if (crowd > 0f) Ctx?.Audio?.PlaySfx("magic.crowd.phrase", 1.05f * (.2f + .8f * crowd));
        }

        private void OnStageContact(string contact)
        {
            if (Stopped || FinishedOnce || (!Challenge && _phase != Phase.Acting)) return;
            PlayAction(contact, _phase == Phase.Demo);
        }

        public void ConfigureAssist(string word)
        {
            if (Array.IndexOf(Words, word) < 0) throw new ArgumentException("Unknown Magic assist action.", nameof(word));
            if (_begun) throw new InvalidOperationException("Magic assist must be configured before Begin.");
            _assistWord = word;
        }

        public void SetRewardAwarded(bool awarded)
        {
            _rewardRecorded = true;
            _rewardAwarded = awarded;
        }

        private void Preposition(string word)
        {
            if (word == "stand") _stage.Command("sit");
            else if (word == "close") _stage.Command("open");
            else if (word == "stop") _stage.Command("walk");
        }

        private void StartPracticeWord()
        {
            if (Stopped || FinishedOnce) return;
            _expected = Words[_practiceIndex];
            _phase = Phase.Play;
            RefreshUI();
            if (!Ctx.State.soundMuted) SpeakWord(_expected);
        }

        private void BeginRound(float delay)
        {
            if (Stopped || FinishedOnce) return;
            _listenGeneration++;
            _queue.Clear();
            Array.Clear(_cut, 0, _cut.Length);
            for (int i = 0; i < _instructionSlots.Length; i++)
            {
                _instructionSlots[i].color = new Color(.19f, .11f, .22f, .66f);
                _instructionText[i].text = "";
                _instructionStars[i].gameObject.SetActive(false);
            }
            _entered = _performed = 0;
            _performing = _pendingMistake = false;
            _expected = null;
            _stage.ResetScene(true);
            _stage.SetSolo(_act == 2 && Array.IndexOf(CurrentRound.spoken, "open") < 0 &&
                Array.IndexOf(CurrentRound.spoken, "close") < 0);
            _stage.SetBlindfold(false);
            _phase = _act == 2 ? Phase.Cut : Phase.Change;
            RefreshUI();
            Later(delay, () =>
            {
                if (_act == 2) StartCoroutine(CutKeys());
                else if (_act == 1) StartDemo();
                else if (CurrentRound.setUp.Length > 0)
                    NextBeat(beat =>
                    {
                        foreach (var action in CurrentRound.setUp)
                        {
                            PlayAction(action);
                            _stage.Command(action, performance: true, beat: beat);
                        }
                        StartListening();
                    });
                else StartListening();
            });
        }

        private void StartListening()
        {
            if (CurrentRound == null || _act != 0) return;
            int generation = ++_listenGeneration;
            _phase = Phase.Listen;
            StartCoroutine(ListenWords(generation));
        }

        private IEnumerator ListenWords(int generation)
        {
            var words = CurrentRound.spoken;
            _expected = words[0];
            for (int i = 0; i < words.Length; i++)
            {
                if (generation != _listenGeneration || Stopped || FinishedOnce) yield break;
                _cueText.text = Ctx.State.soundMuted ? words[i] : "";
                RefreshUI(i);
                float length = Ctx.State.soundMuted ? .82f : SpeakWord(words[i]);
                yield return WaitGameSeconds(length > 0f ? length : .82f);
                if (i + 1 < words.Length) yield return WaitGameSeconds(.145f);
            }
            if (generation != _listenGeneration || Stopped || FinishedOnce) yield break;
            _phase = Phase.Play;
            RefreshUI();
        }

        private IEnumerator CutKeys()
        {
            _stage.SetBlindfold(true);
            _phase = Phase.Cut;
            RefreshUI();
            yield return WaitGameSeconds(.29f);
            var removed = CurrentRound.removed;
            for (int wave = 0; wave < 2; wave++)
            {
                int first = wave == 0 ? 0 : 3;
                int count = wave == 0 ? 3 : 4;
                bool released = false;
                _stage.ThrowCard(() =>
                {
                    Ctx?.Audio?.PlaySfx("magic.throw.card");
                    for (int i = 0; i < count; i++)
                    {
                        string word = removed[first + i];
                        if (i == 0) ThrowAt(word);
                        else Later(i * .054f, () => ThrowAt(word));
                    }
                    released = true;
                });
                while (!released && !Stopped && !FinishedOnce) yield return null;
                if (Stopped || FinishedOnce) yield break;
                yield return WaitGameSeconds(.195f + (count - 1) * .054f + .145f + (wave == 0 ? .09f : .185f));
            }
            if (!Stopped && !FinishedOnce) StartDemo();
        }

        private void ThrowAt(string word)
        {
            int index = Array.IndexOf(Words, word);
            if (index < 0 || _keys[index] == null) return;
            var target = _keys[index].transform.parent as RectTransform;
            Vector2 from = _stage.ThrowOrigin(Root);
            var origin = L0UI.Local(Root, "Thrown_" + word, 0f, 0f, 72f, 24.5f);
            origin.pivot = new Vector2(.5f, .5f);
            origin.anchoredPosition = from;
            Native(origin, "Art", 0, 0, 72f, 24.5f, "thrown_prop");
            var group = origin.gameObject.GetOrAdd<CanvasGroup>();
            Vector2 destination = Root.InverseTransformPoint(target.TransformPoint(target.rect.center));
            Vector2 middle = Vector2.LerpUnclamped(from, destination, .47f) + Vector2.up * (18f * L0UI.Scale);
            float angle = Mathf.Atan2(destination.y - from.y, destination.x - from.x) * Mathf.Rad2Deg;
            float progress = 0f;
            DOTween.To(() => progress, value =>
            {
                progress = value;
                float t = L0MagicStageView.Bezier(value, .19f, .66f, .38f, 1f);
                float part = t <= .46f ? t / .46f : (t - .46f) / .54f;
                origin.anchoredPosition = t <= .46f
                    ? Vector2.LerpUnclamped(from, middle, part) : Vector2.LerpUnclamped(middle, destination, part);
                float rotation = t <= .46f ? Mathf.LerpUnclamped(angle + 25f, angle - 145f, part) :
                    Mathf.LerpUnclamped(angle - 145f, angle - 340f, part);
                float scale = t <= .46f ? Mathf.LerpUnclamped(.74f, 1f, part) : Mathf.LerpUnclamped(1f, .88f, part);
                origin.localRotation = Quaternion.Euler(0, 0, rotation);
                origin.localScale = Vector3.one * scale;
                group.alpha = t <= .46f ? part : 1f;
            }, 1f, .195f).SetEase(Ease.Linear).SetId(this).SetLink(gameObject).SetUpdate(true).OnComplete(() =>
            {
                Destroy(origin.gameObject);
                if (Stopped || FinishedOnce) return;
                PlayAction("cardCut");
                var fade = BeginKeyAnimation(index);
                Vector2 initial = target.anchoredPosition;
                float keyProgress = 0f;
                DOTween.To(() => keyProgress, value =>
                {
                    keyProgress = value;
                    float t = L0MagicStageView.Bezier(value, 0f, 0f, .58f, 1f);
                    float part = t <= .27f ? t / .27f : (t - .27f) / .73f;
                    float y = t <= .27f ? Mathf.LerpUnclamped(0f, 3f, part) : Mathf.LerpUnclamped(3f, 13f, part);
                    float rotation = t <= .27f ? Mathf.LerpUnclamped(0f, 8f, part) : Mathf.LerpUnclamped(8f, 14f, part);
                    float scale = t <= .27f ? Mathf.LerpUnclamped(1f, .9f, part) : Mathf.LerpUnclamped(.9f, .74f, part);
                    fade.alpha = t <= .27f ? Mathf.LerpUnclamped(1f, .94f, part) : Mathf.LerpUnclamped(.94f, 0f, part);
                    target.anchoredPosition = initial + Vector2.down * (y * L0UI.Scale);
                    target.localRotation = Quaternion.Euler(0, 0, -rotation);
                    target.localScale = Vector3.one * scale;
                }, 1f, .145f).SetEase(Ease.Linear).SetId(this).SetLink(gameObject).SetUpdate(true).OnComplete(() =>
                {
                    _cut[index] = true;
                    EndKeyAnimation(index, fade);
                    RefreshKeys();
                });
            });
        }

        private void StartDemo()
        {
            if (Stopped || FinishedOnce) return;
            _phase = Phase.Change;
            RefreshUI();
            if (_act == 2)
            {
                PlayAction("flourish");
                float flourish = _stage.PrepareDemonstration();
                Later(flourish, StartDemoOnBeat);
            }
            else StartDemoOnBeat();
        }

        private void StartDemoOnBeat()
        {
            _phase = Phase.Demo;
            _stage.SetDemoSpotlight(false);
            RefreshUI();
            NextBeat(beat => Demonstrate(0, beat));
        }

        private void Demonstrate(int index, L0BeatInfo beat)
        {
            var words = CurrentRound.spoken;
            string word = words[index];
            _expected = word;
            _stage.SetDemoSpotlight(true, word);
            PlayAction(word, true);
            _stage.Command(word, phrase: true);
            if (!Ctx.State.soundMuted) SpeakWord(word);
            RefreshUI(index);
            NextBeat(actionEnd =>
            {
                _stage.SetDemoSpotlight(false);
                _expected = null;
                RefreshUI();
                NextBeat(gapEnd =>
                {
                    if (index + 1 < words.Length) Demonstrate(index + 1, gapEnd);
                    else
                    {
                        _stage.ResetScene(true);
                        _stage.SetBlindfold(_act == 2);
                        _expected = words[0];
                        _phase = Phase.Play;
                        if (_act == 2) Array.Clear(_cut, 0, _cut.Length);
                        RefreshUI();
                        if (_act == 2) AnimateKeyReentry();
                    }
                }, actionEnd.section, actionEnd.beat + 2);
            }, beat.section, beat.beat + 2);
        }

        private void Choose(string word)
        {
            if (_phase != Phase.Play || Paused || Stopped || FinishedOnce) return;
            if (!Challenge)
            {
                Ctx?.Audio?.StopVoice();
                RaiseCard(word);
                if (word != _expected)
                {
                    _phase = Phase.Change;
                    RefreshUI();
                    Later(.4f, StartPracticeWord);
                    return;
                }
                _phase = Phase.Acting;
                PlayAction(word);
                _stage.Command(word);
                RefreshUI();
                Later(word == "sit" ? .63f : .54f, () =>
                {
                    if (_assistWord != null) { Finish(true, _elapsed); return; }
                    Screen.CompletePracticeUnit(_practiceIndex + 1);
                    _practiceIndex++;
                    if (_practiceIndex >= Words.Length) Finish(true, _elapsed);
                    else StartPracticeWord();
                });
                return;
            }
            var words = CurrentRound.spoken;
            PlayAccept(_entered);
            RaiseCard(word);
            if (_act != 2 && word != _expected)
            {
                if (_performing)
                {
                    _pendingMistake = true;
                    _phase = Phase.Acting;
                    RefreshUI();
                }
                else FailRound();
                return;
            }
            bool start = _entered == _performed && !_performing;
            _queue.Add(word);
            _entered++;
            if (_act == 2) QueueInstruction(_entered - 1);
            else
            {
                ConfirmInstruction(_entered - 1, word);
                _stage.React("approve");
                PlayReact("approve", _audience / 3f);
            }
            _expected = _entered < words.Length ? words[_entered] : null;
            if (_entered == words.Length) _phase = Phase.Acting;
            RefreshUI();
            if (_act == 2)
            {
                if (_entered == words.Length) NextBeat(PerformQueued);
            }
            else if (start) NextBeat(PerformQueued);
        }

        private void PerformQueued(L0BeatInfo beat)
        {
            if (_performed >= _queue.Count || Stopped || FinishedOnce) return;
            string word = _queue[_performed];
            if (_act == 2 && word != CurrentRound.spoken[_performed])
            {
                _expected = CurrentRound.spoken[_performed];
                FailRound();
                return;
            }
            _performing = true;
            PlayAction(word);
            _stage.Command(word, phrase: true, performance: true, beat: beat);
            _performed++;
            if (_act == 2)
            {
                ConfirmInstruction(_performed - 1, word);
                if (_performed < CurrentRound.spoken.Length)
                {
                    _stage.React("approve");
                    PlayReact("approve", _audience / 3f);
                }
            }
            RefreshUI();
            int count = ActionBeats[Array.IndexOf(Words, word)];
            NextBeat(end =>
            {
                _performing = false;
                if (_pendingMistake) { FailRound(); return; }
                if (_performed == CurrentRound.spoken.Length) CompletePhrase(end);
                else if (_performed < _queue.Count) PerformQueued(end);
            }, beat.section, beat.beat + count);
        }

        private void CompletePhrase(L0BeatInfo beat)
        {
            _successful++;
            bool closing = _act == 2 && _round == _rounds[2].Length - 1;
            _phase = closing ? Phase.Finale : Phase.PhraseHit;
            if (_act == 2)
            {
                _stage.HitPhrase(closing);
                if (!closing) PlayPhrase(beat, _audience / 3f);
            }
            else
            {
                _stage.React("cheer");
                PlayReact("cheer", _audience / 3f);
            }
            RefreshUI();
            if (closing)
            {
                SetRewardAwarded(Screen.AwardMagicChallenge());
                var schedule = L0ArcadeBeatClock.CurtainCall(beat);
                NextBeat(entry =>
                {
                    _phase = Phase.Curtain;
                    _stage.Bow(entry, schedule.bowBeat);
                    RefreshUI();
                    NextBeat(applause =>
                    {
                        float crowd = Mathf.Clamp01(_audience / 3f);
                        Ctx?.Audio?.StopMusic(this);
                        if (crowd > 0f) Ctx?.Audio?.PlaySfx("magic.crowd.finale", 1.15f * (.2f + .8f * crowd));
                        _stage.React("finale");
                        NextBeat(_ => Finish(true, _elapsed), beat.section, schedule.resultBeat);
                    }, beat.section, schedule.applauseBeat);
                }, beat.section, schedule.entryBeat);
            }
            else NextBeat(_ => AdvanceRound(), beat.section, beat.beat + 2);
        }

        private void AdvanceRound()
        {
            _round++;
            if (_round < _rounds[_act].Length) { BeginRound(.22f); return; }
            int next = _act + 2;
            _clock.SetSection(next);
            NextBeat(beat =>
            {
                _act++;
                _round = 0;
                SetAct(next);
                _stage.SetSolo(_act == 2 && Array.IndexOf(CurrentRound.spoken, "open") < 0 &&
                    Array.IndexOf(CurrentRound.spoken, "close") < 0);
                if (_act == 1)
                {
                    _phase = Phase.Entrance;
                    RefreshUI();
                    _vanishUntil = Time.unscaledTime + 5f;
                    Ctx?.Audio?.PlaySfx("magic.vanish.stage");
                    float duration = _stage.VanishCue(StartCueVanish);
                    Later(duration, () => BeginRound(0f));
                }
                else Later(.78125f, () => BeginRound(0f));
            }, next);
        }

        private void FailRound()
        {
            _failedWord = _expected;
            _listenGeneration++;
            _nextBeat?.Dispose();
            _nextBeat = null;
            _phase = Phase.Exit;
            _performing = _pendingMistake = false;
            _mistakes++;
            Ctx?.Audio?.StopVoice();
            PlayReact("boo", _audience / 3f);
            PlayReact("leave", _audience / 3f);
            _audience--;
            _stage.React("boo");
            _stage.SetAudience(_audience);
            RefreshUI();
            if (_audience <= 0) Later(1.25f, () => Finish(false, _elapsed));
            else Later(1.1f, () => BeginRound(.3f));
        }

        private void Replay()
        {
            if (_phase != Phase.Play || Paused || Stopped || FinishedOnce) return;
            if (!Challenge) { if (!Ctx.State.soundMuted) SpeakWord(_expected); return; }
            if (_act == 0 && _entered == 0) StartListening();
        }

        private void NextBeat(Action<L0BeatInfo> callback, int section = 0, long minBeat = 0)
        {
            _nextBeat?.Dispose();
            _nextBeat = _clock.OnNextBeat(beat =>
            {
                _nextBeat = null;
                if (!Stopped && !FinishedOnce) callback(beat);
            }, section, minBeat);
        }

        private void SetAct(int act)
        {
            if (_scoreStarted) Ctx?.Audio?.PlayMusic("magic.score." + act, this);
            _stage.SetAct(act);
            for (int i = 0; i < _shells.Length; i++) _shells[i].gameObject.SetActive(i == act);
            RefreshUI();
        }

        private void RefreshUI(int listening = -1)
        {
            if (!_prepared && _phase != Phase.Prepared) return;
            for (int i = 0; i < _actLights.Length; i++)
                _actLights[i].color = Challenge && i <= _act ? L0Colors.Hex("#f5bb66") :
                    new Color(.94f, .84f, .76f, .23f);
            for (int i = 0; i < _tickets.Length; i++)
            {
                _tickets[i].gameObject.SetActive(Challenge);
                if (!Challenge) continue;
                bool spent = i >= _audience;
                L0UI.SetPng(_tickets[i], "png.native.magic.stage." + (spent ? "ticket_spent" : "ticket"));
                _tickets[i].color = new Color(1f, 1f, 1f, spent ? .45f : 1f);
            }
            bool showReplay = !Challenge || (_act == 0 && _entered == 0 && (_phase == Phase.Play || _phase == Phase.Listen)) ||
                (_act == 1 && _phase == Phase.Entrance);
            _replay.gameObject.SetActive(_begun && showReplay);
            _replay.interactable = _phase == Phase.Play;
            _phaseIcon.gameObject.SetActive(Challenge && (_phase == Phase.Demo || _phase == Phase.Play));
            if (_phaseIcon.gameObject.activeSelf)
                L0UI.SetPng(_phaseIcon, "png.native.magic.stage.icon_" + (_phase == Phase.Play ? "hand" : "eye"));
            bool showWord = Ctx.State.soundMuted && !string.IsNullOrEmpty(_expected);
            _cueText.text = showWord ? _expected : "";
            float cueWidth = showWord ? 122f : 76f;
            ((RectTransform)_replay.transform).sizeDelta = new Vector2(cueWidth * L0UI.Scale, 54f * L0UI.Scale);
            ((RectTransform)_replay.transform).anchoredPosition = new Vector2(512f, -39f) * L0UI.Scale;
            _replayIcon.rectTransform.anchoredPosition = new Vector2((showWord ? 13f : 23f) * L0UI.Scale, -12f * L0UI.Scale);
            for (int i = 0; i < _script.Length; i++)
            {
                bool visible = Challenge && CurrentRound != null && i < CurrentRound.spoken.Length &&
                    (_phase == Phase.Listen || _phase == Phase.Demo || _phase == Phase.Play || _phase == Phase.Acting);
                _script[i].gameObject.SetActive(visible);
                if (visible) _script[i].color = i < _performed ? L0Colors.Hex("#f7c875") :
                    i == listening ? L0Colors.Hex("#fff3c8") : L0Colors.Hex("#6f505b");
                bool slotVisible = Challenge && CurrentRound != null && i < CurrentRound.spoken.Length &&
                    (_phase == Phase.Play || _phase == Phase.Acting || _phase == Phase.PhraseHit ||
                     _phase == Phase.Exit || _phase == Phase.Finale);
                _instructionSlots[i].gameObject.SetActive(slotVisible);
            }
            RefreshKeys();
        }

        private void RefreshKeys()
        {
            int count = !_begun ? 7 : Challenge ? (_act == 0 ? 3 : 7) :
                _practiceIndex < 3 ? 3 : 7;
            float width = count == 3 ? 130.390625f : 127.5625f;
            float gap = count == 3 ? 10.234375f : 10.234375f;
            float start = (1024f - count * width - (count - 1) * gap) * .5f;
            for (int i = 0; i < _keys.Length; i++)
            {
                var key = _keys[i];
                if (key == null) continue;
                var shadow = (RectTransform)key.transform.parent;
                bool visible = i < count && !_cut[i] && _phase != Phase.Curtain;
                shadow.gameObject.SetActive(visible);
                if (!visible) continue;
                if (!_keyAnimating[i])
                    shadow.anchoredPosition = new Vector2((start + i * (width + gap)) * L0UI.Scale, -4f * L0UI.Scale);
                shadow.sizeDelta = new Vector2(width * L0UI.Scale, 98.296875f * L0UI.Scale);
                var face = (RectTransform)key.transform;
                face.sizeDelta = shadow.sizeDelta;
                var label = face.Find("Label") as RectTransform;
                if (label != null) label.sizeDelta = shadow.sizeDelta;
                key.interactable = _phase == Phase.Play && !Paused;
                key.image.color = !Challenge && _phase == Phase.Play && Words[i] == _expected
                    ? L0Colors.Hex("#fff1bb") : Cream;
            }
        }

        private void RaiseCard(string word)
        {
            _raisedText.text = word;
            _director.gameObject.SetActive(true);
            _raiseSequence?.Kill();
            _director.localScale = Vector3.one;
            _raisedCard.localScale = Vector3.one * .72f;
            _raisedCard.localRotation = Quaternion.Euler(0, 0, 10f);
            _raiseSequence = DOTween.Sequence().SetId(this).SetLink(gameObject).SetUpdate(true);
            _raiseSequence.Append(_raisedCard.DOScale(1.08f, .1386f).SetEase(Ease.OutCubic));
            _raiseSequence.Join(_raisedCard.DOLocalRotate(new Vector3(0, 0, 4f), .1386f));
            _raiseSequence.Append(_raisedCard.DOScale(1f, .0594f));
            _raiseSequence.Join(_raisedCard.DOLocalRotate(Vector3.zero, .0594f));
            _raiseSequence.AppendInterval(.51f);
            _raiseSequence.Append(_director.DOScaleY(.85f, .21f));
            _raiseSequence.OnComplete(() => { _director.gameObject.SetActive(false); _raiseSequence = null; });
        }

        private void StartCueVanish()
        {
            Ctx?.Audio?.PlaySfx(Time.unscaledTime < _vanishUntil ? "magic.vanish.cue.active" : "magic.vanish.cue.quiet");
            var cue = (RectTransform)_replay.transform;
            Vector2 start = cue.anchoredPosition;
            float progress = 0f;
            DOTween.To(() => progress, value =>
            {
                progress = value;
                float t = L0MagicStageView.Bezier(value, .42f, 0f, 1f, 1f);
                float part = t <= .21f ? t / .21f : (t - .21f) / .79f;
                float scale = t <= .21f ? Mathf.LerpUnclamped(1f, 1.26f, part) : Mathf.LerpUnclamped(1.26f, .12f, part);
                cue.localScale = Vector3.one * scale;
                cue.anchoredPosition = start + Vector2.up * (t <= .21f ? 0f : 18f * part * L0UI.Scale);
                cue.localRotation = Quaternion.Euler(0, 0, t <= .21f ? 0f : 15f * part);
                _replayGroup.alpha = t <= .21f ? 1f : 1f - part;
            }, 1f, .375f).SetEase(Ease.Linear).SetId(this).SetLink(gameObject).SetUpdate(true)
                .OnComplete(() => _replay.gameObject.SetActive(false));
            var offsets = new[] { new Vector2(-30f, -21f), new Vector2(21f, -30f), new Vector2(30f, 12f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                var spark = Native(Root, "CueSpark" + i, 503.8f, 29.8f, 16.4f, 16.4f, "icon_sparkle");
                spark.color = L0Colors.Hex("#ffeab2");
                var rect = spark.rectTransform;
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(512f, -38f) * L0UI.Scale;
                Vector2 target = rect.anchoredPosition + new Vector2(offsets[i].x + 8.2f, -offsets[i].y - 8.2f) * L0UI.Scale;
                Vector2 initial = rect.anchoredPosition;
                float sparkProgress = 0f;
                DOTween.To(() => sparkProgress, value =>
                {
                    sparkProgress = value;
                    float t = L0MagicStageView.Bezier(value, 0f, 0f, .58f, 1f);
                    rect.anchoredPosition = Vector2.LerpUnclamped(initial, target, t);
                    rect.localRotation = Quaternion.Euler(0, 0, -32f * t);
                    rect.localScale = Vector3.one * Mathf.LerpUnclamped(.19f, .64f, t);
                    float alpha = t <= .4f ? t / .4f : (1f - t) / .6f;
                    spark.color = new Color(1f, .918f, .698f, alpha);
                }, 1f, .38f).SetEase(Ease.Linear).SetId(this).SetLink(gameObject).SetUpdate(true)
                    .OnComplete(() => Destroy(spark.gameObject));
            }
        }

        private void ConfirmInstruction(int index, string word)
        {
            if (index < 0 || index >= _instructionSlots.Length) return;
            _instructionSlots[index].color = L0Colors.Hex("#f7dfa3");
            _instructionText[index].text = word;
            _instructionStars[index].gameObject.SetActive(false);
        }

        private void QueueInstruction(int index)
        {
            if (index < 0 || index >= _instructionSlots.Length) return;
            _instructionSlots[index].color = L0Colors.Hex("#8f658c");
            _instructionText[index].text = "";
            _instructionStars[index].gameObject.SetActive(true);
        }

        private CanvasGroup BeginKeyAnimation(int index)
        {
            var target = (RectTransform)_keys[index].transform.parent;
            _keyAnimating[index] = true;
            _keyRestPositions[index] = target.anchoredPosition;
            target.pivot = new Vector2(.5f, .5f);
            target.anchoredPosition = _keyRestPositions[index] +
                new Vector2(target.rect.width * .5f, -target.rect.height * .5f);
            return target.GetComponent<CanvasGroup>() ?? target.gameObject.GetOrAdd<CanvasGroup>();
        }

        private void EndKeyAnimation(int index, CanvasGroup group)
        {
            var target = (RectTransform)_keys[index].transform.parent;
            target.pivot = new Vector2(0f, 1f);
            target.anchoredPosition = _keyRestPositions[index];
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;
            group.alpha = 1f;
            _keyAnimating[index] = false;
        }

        private void AnimateKeyReentry()
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                int index = i;
                var target = (RectTransform)_keys[i].transform.parent;
                var group = BeginKeyAnimation(i);
                Vector2 initial = target.anchoredPosition;
                target.anchoredPosition = initial + Vector2.down * (17f * L0UI.Scale);
                target.localRotation = Quaternion.Euler(0, 0, 7f);
                target.localScale = Vector3.one * .85f;
                group.alpha = 0f;
                float progress = 0f;
                DOTween.To(() => progress, value =>
                {
                    progress = value;
                    float t = L0MagicStageView.Bezier(value, .2f, .64f, .29f, 1f);
                    float part = t <= .64f ? t / .64f : (t - .64f) / .36f;
                    float y = t <= .64f ? Mathf.LerpUnclamped(17f, -5f, part) : Mathf.LerpUnclamped(-5f, 0f, part);
                    float angle = t <= .64f ? Mathf.LerpUnclamped(-7f, 1f, part) : Mathf.LerpUnclamped(1f, 0f, part);
                    float scale = t <= .64f ? Mathf.LerpUnclamped(.85f, 1.026f, part) : Mathf.LerpUnclamped(1.026f, 1f, part);
                    target.anchoredPosition = initial + Vector2.down * (y * L0UI.Scale);
                    target.localRotation = Quaternion.Euler(0, 0, -angle);
                    target.localScale = Vector3.one * scale;
                    group.alpha = t <= .64f ? part : 1f;
                }, 1f, .29f).SetDelay(i * .034f).SetEase(Ease.Linear).SetId(this).SetLink(gameObject).SetUpdate(true)
                    .OnComplete(() => EndKeyAnimation(index, group));
            }
        }

        public override void PopulateResult(RectTransform parent, bool success)
        {
            L0UI.LImg(parent, "Shadow", 0, 20, 676, success ? 368 : 480,
                new Color(.11f, .22f, .16f, .24f), "ui.rounded.48", true);
            L0UI.LFullImg(parent, "Border", L0Colors.Hex("#fffdf4"), "ui.rounded.48");
            L0UI.LImg(parent, "Surface", 5.3f, 5.3f, 665.4f, success ? 357.4f : 469.4f,
                success ? L0Colors.Hex("#fff9e9") : L0Colors.Hex("#fff9eb"), "ui.rounded.48", true);
            if (success)
            {
                var art = L0UI.Local(parent, "Art", 98, 35, 480, 210);
                L0ArcadeResultArt.Create(art, true);
                var outcome = art.Find("Outcome");
                if (outcome != null) outcome.gameObject.SetActive(_rewardAwarded);
                if (_rewardAwarded)
                    L0UI.LTxt(art, "RewardCount", "+1", 400, 62, 56, 27, 21,
                        L0Colors.Hex("#986c27"), TextAlignmentOptions.Center, true, false);
                var collect = L0UI.LBtn(parent, "Collect", 215, 260, 246, 73,
                    L0Colors.Hex("#33674e"), 36.5f, "ui.rounded.48", Screen.ExitArcade);
                var back = Native(collect.transform, "Icon", 38, 21, 31, 31, "icon_back");
                back.color = L0Colors.Hex("#fffdf0");
                L0UI.LTxt(collect.transform, "Label", Ctx.Text("Back", "返回"), 70, 0, 140, 73, 32,
                    L0Colors.Hex("#fffdf0"), TextAlignmentOptions.Center, true, false);
            }
            else
            {
                string word = string.IsNullOrEmpty(_failedWord) ? "walk" : _failedWord;
                var exit = L0UI.LBtn(parent, "Exit", 22, 20, 54, 54, L0Colors.Hex("#fff5e2"),
                    27, "ui.rounded.48", Screen.ExitArcade);
                var back = Native(exit.transform, "Icon", 13, 13, 28, 28, "icon_back");
                back.color = L0Colors.Hex("#23483a");
                _coachReplay = L0UI.LBtn(parent, "CoachReplay", 177, 94, 84, 84, L0Colors.Hex("#ffdb80"),
                    42, "ui.rounded.48", () => { if (!Ctx.State.soundMuted) SpeakWord(word); });
                var sound = Native(_coachReplay.transform, "Icon", 21, 21, 42, 42, "icon_sound");
                sound.color = L0Colors.Hex("#634e25");
                _coachReplay.interactable = !Ctx.State.soundMuted;
                bool offerPractice = _successful * 5 < (_successful + _mistakes) * 3;
                var coach = L0UI.LBtn(parent, "Coach", 318, 64, 164, 138, L0Colors.Hex("#f5d38b"),
                    21, "ui.rounded.32", () => Screen.PracticeMagicFailure(word));
                coach.interactable = offerPractice;
                Native(coach.transform, "Art", 9, 10, 146, 119, "result_" + word);
                if (offerPractice)
                {
                    var hand = Native(coach.transform, "Hand", 137, 86, 44, 44, "icon_hand");
                    hand.rectTransform.localRotation = Quaternion.Euler(0, 0, 13f);
                    L0UI.LTxt(coach.transform, "Caption", Ctx.Text("Practice", "练一练"), 27, 110, 110, 32, 16,
                        L0Colors.Hex("#69491f"), TextAlignmentOptions.Center, true, false);
                }
                L0UI.LTxt(parent, "Title", Ctx.Text("The audience went home!", "观众都走啦！"), 38, 224, 600, 58, 43.5f,
                    L0Colors.Hex("#23483a"), TextAlignmentOptions.Center, true, false);
                for (int i = 0; i < 11; i++)
                {
                    float extra = i >= 8 ? 18.4f : i >= 4 ? 9.2f : 0f;
                    var progress = L0UI.LImg(parent, "Progress" + i, 179f + i * 28f + extra, 293f, 17.4f, 21.5f,
                        i < _successful ? L0Colors.Hex("#a9b977") : i == _successful ? L0Colors.Hex("#c87563") :
                        L0Colors.Hex("#ded4c1"), "ui.rounded.12", true);
                    progress.raycastTarget = false;
                    progress.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
                }
                var retry = L0UI.LBtn(parent, "Retry", 215, 356, 246, 73,
                    L0Colors.Hex("#33674e"), 36.5f, "ui.rounded.48", () => Screen.PracticeMagicFailure(word));
                L0UI.LTxt(retry.transform, "Label", Ctx.Text("Try again", "再试一次"), 22, 0, 202, 73, 32,
                    L0Colors.Hex("#fffdf0"), TextAlignmentOptions.Center, true, false);
            }
            if (!Ctx.State.soundMuted) SpeakWord(success ? "success" : "retry");
        }

        public override void DebugStep()
        {
            if (_phase != Phase.Play || Paused || Stopped || FinishedOnce) return;
            if (!Challenge) Choose(_expected);
            else if (CurrentRound != null && _entered < CurrentRound.spoken.Length) Choose(CurrentRound.spoken[_entered]);
        }

        public override void SetPaused(bool paused)
        {
            if (Stopped || FinishedOnce || Paused == paused) return;
            base.SetPaused(paused);
            _clock?.SetPaused(paused);
            _stage?.SetPaused(paused);
            if (!paused && _restartAfterVisibility)
            {
                _restartAfterVisibility = false;
                if (Challenge && _phase == Phase.Listen && _act == 0) StartListening();
                else if (!Challenge && _phase == Phase.Play && !Ctx.State.soundMuted) SpeakWord(_expected);
            }
            RefreshKeys();
        }

        public override void Stop()
        {
            if (Stopped) return;
            _listenGeneration++;
            _nextBeat?.Dispose();
            _nextBeat = null;
            _clock?.Stop();
            if (_stage != null) _stage.Contact -= OnStageContact;
            _stage?.Stop();
            Ctx?.Audio?.ReleaseMusic(this);
            Ctx?.Audio?.SetMusicSuppressed(this, false);
            base.Stop();
        }

        private void OnDestroy()
        {
            if (_stage != null) _stage.Contact -= OnStageContact;
            Ctx?.Audio?.ReleaseMusic(this);
            Ctx?.Audio?.SetMusicSuppressed(this, false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _listenGeneration++;
                Ctx?.Audio?.StopVoice();
            }
            if (!_begun || Stopped || FinishedOnce) return;
            if (paused)
            {
                _restartAfterVisibility = (Challenge && _phase == Phase.Listen && _act == 0) ||
                    (!Challenge && _phase == Phase.Play);
                _appPaused = !Paused;
                if (_appPaused) SetPaused(true);
            }
            else if (_appPaused)
            {
                _appPaused = false;
                SetPaused(false);
            }
        }

        private void Update()
        {
            if (!_begun || Paused || Stopped || FinishedOnce) return;
            float delta = Time.unscaledDeltaTime;
            _elapsed += delta;
            _clock?.Advance(delta);
        }
    }
}
