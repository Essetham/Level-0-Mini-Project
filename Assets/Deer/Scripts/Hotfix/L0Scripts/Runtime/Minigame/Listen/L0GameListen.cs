using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GameListen : L0ArcadeGameBase
    {
        private class Round
        {
            public string[] words;
            public string[] options;
            public int phrase;
            public int cluster;
            public float stagger;
            public float[] gaps;
            public string direction;
        }

        private class Balloon
        {
            public RectTransform rt;
            public RectTransform arrival;
            public RectTransform body;
            public RectTransform stringRect;
            public CanvasGroup group;
            public string word;
            public bool popped;
            public Tween bob;
        }

        public override string Title => "Listen & Pop";
        public override string ResultDetail => _failed ? Ctx.Text("Time’s up!", "时间到啦！") : "";

        private readonly List<Round> _rounds = new List<Round>();
        private readonly List<Balloon> _balloons = new List<Balloon>();
        private readonly List<L0ProgressLeaf> _dots = new List<L0ProgressLeaf>();
        private readonly List<L0ConcertRay> _rays = new List<L0ConcertRay>();
        private readonly List<Image> _beats = new List<Image>();
        private RectTransform _balloonRoot;
        private RectTransform _timerFill;
        private RectTransform _listenButton;
        private RectTransform _groundNear;
        private RectTransform _groundFar;
        private RectTransform _phraseBridge;
        private L0SpotlightWash _wash;
        private TextMeshProUGUI _warning;
        private TextMeshProUGUI _prompt;
        private int _roundIndex;
        private int _sequenceIndex;
        private bool _inputLocked;
        private bool _prepared;
        private bool _begun;
        private bool _roundPrepared;
        private bool _failed;
        private float _beatElapsed;
        private int _beat = -1;
        private float _startedAt;
        private float _timeLimit;
        private Coroutine _cueRoutine;
        private readonly System.Random _rng = new System.Random();

        private static readonly Color[] BalloonEdges =
        {
            L0Colors.Hex("#b68641"), L0Colors.Hex("#618f80"),
            L0Colors.Hex("#aa7789"), L0Colors.Hex("#7896be")
        };
        private static readonly Color Ink = L0Colors.Ink;
        private static readonly Color Muted = L0Colors.Hex("#63745c");
        private static readonly Color Green = L0Colors.Hex("#7a956a");
        private static readonly string[] PracticeWords = { "bear", "cat", "bird", "sun", "ball", "book" };

        public override void Prepare(bool challenge)
        {
            Challenge = challenge;
            int completed = Ctx.State.GamePracticeCount(0);
            _roundIndex = !challenge && completed < PracticeWords.Length ? completed : 0;
            _sequenceIndex = 0;
            _inputLocked = true;
            _timeLimit = 50f;
            BuildRounds();
            BuildUI();
            PrepareRound();
            _prepared = true;
        }

        public override void Begin(bool challenge)
        {
            if (!_prepared || challenge != Challenge) Prepare(challenge);
            _begun = true;
            _startedAt = Time.unscaledTime;
            StartRound();
        }

        public override void PopulateLobby(RectTransform parent, System.Action practice, System.Action challenge)
        {
            for (int i = 0; i < _balloons.Count; i++)
            {
                var balloon = _balloons[i];
                float tilt = i % 2 == 0 ? 4f : -4f;
                balloon.body.DOLocalRotate(new Vector3(0f, 0f, tilt), 1.4f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetId(this).SetLink(balloon.rt.gameObject);
            }
            var practiceButton = L0UI.LBtn(parent, "ListenPractice", 266f, 604f, 236f, 58f,
                L0Colors.Hex("#f8edcf"), 29f, "ui.rounded.48", practice);
            L0UI.LTxt(practiceButton.transform, "Label", Ctx.Text("Practice again", "再练一次"), 0f, 0f, 236f, 58f,
                18f, Ink, TextAlignmentOptions.Center, true, false);
            var challengeButton = L0UI.LBtn(parent, "ListenChallenge", 522f, 604f, 236f, 58f,
                L0Colors.Hex("#f4d47e"), 29f, "ui.rounded.48", challenge);
            L0UI.LTxt(challengeButton.transform, "Label", Ctx.Text("Start challenge", "开始挑战"), 0f, 0f, 236f, 58f,
                19f, Ink, TextAlignmentOptions.Center, true, false);
        }

        public override void DebugStep()
        {
            if (_inputLocked || Paused || Stopped || FinishedOnce || _roundIndex >= _rounds.Count) return;
            var round = _rounds[_roundIndex];
            if (_sequenceIndex >= round.words.Length) return;
            var target = round.words[_sequenceIndex];
            foreach (var b in _balloons)
                if (!b.popped && b.word == target) { OnBalloon(b); return; }
        }

        public override void OnSoundChanged()
        {
            if (_prompt == null || _inputLocked || FinishedOnce || _roundIndex >= _rounds.Count) return;
            _prompt.text = Ctx.State.soundMuted
                ? _rounds[_roundIndex].words[_sequenceIndex]
                : "";
            _prompt.gameObject.SetActive(Ctx.State.soundMuted);
        }

        public override void Stop()
        {
            CancelInvoke();
            if (_cueRoutine != null) StopCoroutine(_cueRoutine);
            foreach (var b in _balloons) b.bob?.Kill();
            _balloons.Clear();
            base.Stop();
        }

        protected override void OnResumed(float pausedSeconds) => _startedAt += pausedSeconds;

        private void BuildRounds()
        {
            _rounds.Clear();
            if (!Challenge)
            {
                for (int i = 0; i < PracticeWords.Length; i++)
                    _rounds.Add(MakeRound(new[] { PracticeWords[i] }, i < 2 ? 2 : 3));
            }
            else
            {
                string[] targets =
                {
                    "bear", "cat", "bird", "sun", "ball", "book", "cat", "bear",
                    "sun", "bird", "bear", "sun", "book", "bird", "cat", "ball"
                };
                int[] lengths = { 2, 2, 2, 2, 2, 3, 3 };
                float[] phaseGaps = { .440f, .300f, .760f, .380f };
                float[] arrivals = { 0f, .065f, .095f, .082f };
                int cursor = 0;
                for (int r = 0; r < lengths.Length; r++)
                {
                    var words = new string[lengths[r]];
                    for (int i = 0; i < words.Length; i++)
                        words[i] = targets[cursor++];
                    int phrase = r < 2 ? r : r < 5 ? 2 : 3;
                    int optionCount = r == 0 ? 3 : r < 5 ? 4 : 5;
                    var cluster = MakeRound(words, optionCount);
                    if (r < 2)
                    {
                        for (int i = 0; i < words.Length; i++)
                            _rounds.Add(new Round
                            {
                                words = new[] { words[i] }, options = (string[])cluster.options.Clone(),
                                phrase = phrase, cluster = r, stagger = i == 0 ? arrivals[phrase] : 0f,
                                gaps = new[] { i == 0 ? phaseGaps[phrase] : .560f }, direction = "left"
                            });
                    }
                    else
                    {
                        cluster.phrase = phrase;
                        cluster.cluster = r;
                        cluster.stagger = arrivals[phrase];
                        cluster.direction = "left";
                        cluster.gaps = new float[words.Length];
                        for (int i = 0; i < words.Length; i++) cluster.gaps[i] = i == 0 ? phaseGaps[phrase] : .360f;
                        _rounds.Add(cluster);
                    }
                }
            }
        }

        private Round MakeRound(string[] words, int optionCount)
        {
            var options = new List<string>(words);
            var pool = new List<string>(L0ArcadeData.ListenWords);
            foreach (var w in words) pool.Remove(w);
            Shuffle(pool);
            while (options.Count < optionCount && pool.Count > 0)
            {
                options.Add(pool[0]);
                pool.RemoveAt(0);
            }
            Shuffle(options);
            return new Round { words = words, options = options.ToArray() };
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void BuildUI()
        {
            L0UI.LFullImg(Root, "Background", L0Colors.Hex("#f5f2e7"));
            if (Challenge)
            {
                var washRect = L0UI.Local(Root, "SpotlightWash", 105f, 40f, 814f, 510f);
                _wash = washRect.gameObject.GetOrAdd<L0SpotlightWash>();
                _wash.raycastTarget = false;
                for (int i = 0; i < 3; i++)
                {
                    var rt = L0UI.Local(Root, "ConcertRay" + i, 12f + i * 330f, 45f, 350f, 515f);
                    var ray = rt.gameObject.GetOrAdd<L0ConcertRay>();
                    ray.raycastTarget = false;
                    ray.color = new Color(1f, .91f, .58f, .18f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 13f : i == 2 ? -13f : 0f);
                    _rays.Add(ray);
                }
            }
            _groundFar = L0UI.LImg(Root, "HillsFar", -61f, 518f, 1146f, 270f, L0Colors.Hex("#e2e8d1"), "ui.circle").rectTransform;
            _groundNear = L0UI.LImg(Root, "HillsNear", -61f, 545f, 1146f, 270f, L0Colors.Hex("#d5dec0"), "ui.circle").rectTransform;
            L0UI.LImg(Root, "GroundShadow0", 111f, 603f, 72f, 17f, L0Colors.Hex("#bec9aa"), "ui.circle");
            L0UI.LImg(Root, "GroundShadow1", 799f, 623f, 123f, 17f, L0Colors.Hex("#bec9aa"), "ui.circle");
            L0UI.LImg(Root, "GroundShadow2", 913f, 611f, 82f, 17f, L0Colors.Hex("#bec9aa"), "ui.circle");

            int total = Challenge ? 9 : 6;
            float dotWidth = Challenge ? 18f : 21f;
            float gap = Challenge ? 8f : 12.5f;
            float dotStart = 512f - (total * dotWidth + (total - 1) * gap) * .5f;
            for (int i = 0; i < total; i++)
            {
                var dotRect = L0UI.Local(Root, "Dot" + i, dotStart + i * (dotWidth + gap), 12f, dotWidth, 12f);
                dotRect.pivot = new Vector2(.5f, .5f);
                dotRect.anchoredPosition += new Vector2(dotWidth * .5f, -6f) * L0UI.Scale;
                dotRect.localRotation = Quaternion.Euler(0f, 0f, 32f);
                var dot = dotRect.gameObject.GetOrAdd<L0ProgressLeaf>();
                dot.color = L0Colors.Hex("#9aa774");
                dot.raycastTarget = false;
                _dots.Add(dot);
            }

            if (Challenge)
            {
                var track = L0UI.LImg(Root, "TimerTrack", 62f, 34f, 900f, 8f, new Color(0.85f, 0.83f, 0.72f, 1f), "ui.rounded.8", true);
                track.raycastTarget = false;
                _timerFill = (RectTransform)L0UI.LImg(Root, "TimerFill", 62f, 34f, 900f, 8f, Green, "ui.rounded.8", true).rectTransform;
                _timerFill.pivot = new Vector2(0f, 0.5f);
                _timerFill.anchoredPosition = new Vector2(62f * L0UI.Scale, -38f * L0UI.Scale);
                _warning = L0UI.LTxt(Root, "Warning", Ctx.Text("Hurry up!", "时间快到啦！"), 390f, 48f, 244f, 30f, 17f,
                    L0Colors.Hex("#b95949"), TextAlignmentOptions.Center, true, false);
                _warning.gameObject.SetActive(false);
                var rail = L0UI.Local(Root, "BeatRail", 458f, 604f, 108f, 34f);
                L0UI.LFullImg(rail, "Background", new Color(.27f, .4f, .33f, .24f), "ui.rounded.18");
                for (int i = 0; i < 4; i++)
                    _beats.Add(L0UI.LImg(rail, "Beat" + i, 12f + i * 23f, 11f, 16f, 9f,
                        L0Colors.Hex("#f5eaba"), "ui.rounded.8"));
                _phraseBridge = L0UI.Local(Root, "PhraseBridge", 475f, 572f, 74f, 38f);
                L0UI.LFullImg(_phraseBridge, "Background", L0Colors.Hex("#fff9da"), "ui.rounded.18");
                var mark = L0UI.Local(_phraseBridge, "Mark", 25f, 7f, 24f, 24f).gameObject.GetOrAdd<L0FourPointStar>();
                mark.color = L0Colors.Hex("#7c592b");
                mark.raycastTarget = false;
                _phraseBridge.gameObject.SetActive(false);
            }

            L0UI.LImg(Root, "CloudLeft", 359f, 67f, 236f, 95f, L0Colors.Hex("#fffdf3"), "ui.circle");
            L0UI.LImg(Root, "CloudRight", 419f, 64f, 236f, 95f, L0Colors.Hex("#fffdf3"), "ui.circle");
            L0UI.LImg(Root, "Cloud", 384f, 52f, 256f, 115f, L0Colors.Hex("#fffdf3"), "ui.circle");
            L0UI.LImg(Root, "ListenShadow", 476f, 78f, 72f, 72f, L0Colors.Hex("#b58b39"), "ui.circle");
            var listen = L0UI.LBtn(Root, "Listen", 476f, 74f, 72f, 72f, L0Colors.Hex("#e6c978"),
                36f, "ui.circle", ReplayCue);
            _listenButton = (RectTransform)listen.transform;
            L0UI.LocalSvg(listen.transform, "Art", 21f, 21f, 30f, 30f, "vec.icon.sound", Ink);
            _prompt = L0UI.LTxt(Root, "Prompt", "", 312f, 170f, 400f, 28f, 15f, Muted, TextAlignmentOptions.Center, false, false);
            _prompt.gameObject.SetActive(false);
            _balloonRoot = L0UI.Local(Root, "Balloons", 0f, 0f, 1024f, 691f);
        }

        private void StartRound()
        {
            if (_roundIndex >= _rounds.Count)
            {
                Finish(true, Time.unscaledTime - _startedAt);
                return;
            }
            _sequenceIndex = 0;
            _inputLocked = true;
            if (!_roundPrepared) PrepareRound();
            _roundPrepared = false;
            _prompt.gameObject.SetActive(false);
            if (Challenge && _rounds[_roundIndex].words.Length > 1) BeginTether();
            if (Challenge) AnimateArrivals(_rounds[_roundIndex]);
            if (_cueRoutine != null) StopCoroutine(_cueRoutine);
            _cueRoutine = StartCoroutine(PlayCue(_rounds[_roundIndex]));
        }

        private void PrepareRound()
        {
            ClearBalloons();
            BuildBalloons(_rounds[_roundIndex]);
            RefreshDots();
            RefreshStage();
            _roundPrepared = true;
        }

        private void ClearBalloons()
        {
            foreach (var b in _balloons)
            {
                b.bob?.Kill();
                if (b.rt != null) { b.rt.gameObject.SetActive(false); Destroy(b.rt.gameObject); }
            }
            _balloons.Clear();
        }

        private void BuildBalloons(Round round)
        {
            int n = round.options.Length;
            float w = n == 2 ? 235.516f : n >= 5 ? 166f : 210f;
            float h = w * 268.797f / 235.516f, gap = n == 2 ? 43f : n >= 5 ? 26f : 38f;
            float total = n * w + (n - 1) * gap;
            float start = (1024f - total) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                string word = round.options[i];
                int phrase = ListenPhrase();
                float offset = Challenge && phrase == 1 && i == 1 ? -19.968f :
                    Challenge && phrase == 2 && (i == 0 || i == n - 1) ? 18.432f : 0f;
                var rt = L0UI.Local(_balloonRoot, "Balloon_" + word, start + i * (w + gap), 228.594f + offset, w, h);
                var group = L0UI.Group(rt.gameObject);
                var arrival = L0UI.Local(rt, "Arrival", 0, 0, w, h);
                arrival.pivot = new Vector2(.5f, .16f);
                arrival.anchoredPosition = new Vector2(w * .5f * L0UI.Scale, -h * .84f * L0UI.Scale);
                var body = L0UI.Local(arrival, "Body", 0, 0, w, h);
                body.pivot = new Vector2(.5f, .16f);
                body.anchoredPosition = new Vector2(w * .5f * L0UI.Scale, -h * .84f * L0UI.Scale);
                int palette = i % BalloonEdges.Length;
                float bodyHeight = h * .95f;
                L0UI.LocalPng(body, "Picture", 0f, 0f, w, bodyHeight, "png.listen.balloon_body_" + palette);
                float pictureWidth = w * .86f, pictureHeight = bodyHeight * .84f;
                L0UI.LocalPng(body, "Word", (w - pictureWidth) * .5f, (bodyHeight - pictureHeight) * .5f,
                    pictureWidth, pictureHeight, "png.listen." + word);
                var knotRect = L0UI.Local(body, "Knot", w * .5f - 9.2f, h - 13.1f, 18.4f, 13.1f);
                var knot = knotRect.gameObject.GetOrAdd<L0Triangle>();
                knot.color = BalloonEdges[palette];
                knot.raycastTarget = false;
                var stringImage = L0UI.LImg(body, "String", w * .5f, h * .98f, 1.2f, 69.12f,
                    Color.Lerp(L0Colors.Hex("#53644a"), BalloonEdges[palette], .7f));
                var stringRect = stringImage.rectTransform;
                stringRect.pivot = new Vector2(.5f, 1f);
                stringRect.anchoredPosition = new Vector2(w * .5f, -h * .98f) * L0UI.Scale;
                stringRect.localRotation = Quaternion.Euler(0f, 0f, -8f);
                var hit = L0UI.LImg(body, "Hit", 0, 0, w, bodyHeight, new Color(1, 1, 1, 0));
                var balloon = new Balloon { rt = rt, arrival = arrival, body = body, stringRect = stringRect, group = group, word = word };
                hit.raycastTarget = true;
                var button = hit.gameObject.GetOrAdd<UIButtonSuper>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => OnBalloon(balloon));
                _balloons.Add(balloon);
            }
        }

        private void AnimateArrivals(Round round)
        {
            for (int i = 0; i < _balloons.Count; i++)
            {
                var balloon = _balloons[i];
                var rt = balloon.arrival;
                Vector2 end = rt.anchoredPosition;
                int phrase = round.phrase;
                float drop = phrase == 1 ? 38.4f : phrase == 2 ? 30.72f : 7.68f;
                float scale = phrase == 1 ? .91f : phrase == 2 ? .82f : .93f;
                float angle = phrase == 1 ? 5f : phrase == 2 ? -5f : 0f;
                float peak = phrase == 1 ? 5.376f : phrase == 2 ? 9.216f : 0f;
                float peakScale = phrase == 1 ? 1.02f : phrase == 2 ? 1.04f : 1f;
                float peakAngle = phrase == 1 ? -2f : phrase == 2 ? 2f : 0f;
                float first = phrase == 1 ? .72f : phrase == 2 ? .67f : 1f;
                rt.anchoredPosition = end + Vector2.down * drop * L0UI.Scale;
                rt.localScale = Vector3.one * scale;
                rt.localRotation = Quaternion.Euler(0f, 0f, angle);
                balloon.group.alpha = phrase == 1 ? .15f : phrase == 2 ? .1f : 0f;
                var sequence = DOTween.Sequence().AppendInterval(i * round.stagger)
                    .Append(rt.DOAnchorPos(end + Vector2.up * peak * L0UI.Scale, .26f * first).SetEase(ArrivalEase))
                    .Join(rt.DOScale(peakScale, .26f * first).SetEase(ArrivalEase))
                    .Join(rt.DOLocalRotate(new Vector3(0f, 0f, peakAngle), .26f * first).SetEase(ArrivalEase))
                    .Join(balloon.group.DOFade(1f, .26f * first).SetEase(ArrivalEase));
                if (first < 1f)
                    sequence.Append(rt.DOAnchorPos(end, .26f * (1f - first)).SetEase(ArrivalEase))
                        .Join(rt.DOScale(1f, .26f * (1f - first)).SetEase(ArrivalEase))
                        .Join(rt.DOLocalRotate(Vector3.zero, .26f * (1f - first)).SetEase(ArrivalEase));
                sequence.SetId(this).SetLink(balloon.rt.gameObject);
            }
        }

        private static float ArrivalEase(float time, float duration, float overshoot, float period)
        {
            float x = Mathf.Clamp01(time / duration), lo = 0f, hi = 1f;
            for (int i = 0; i < 20; i++)
            {
                float t = (lo + hi) * .5f, u = 1f - t;
                float value = 3f * u * u * t * .18f + 3f * u * t * t * .21f + t * t * t;
                if (value < x) lo = t; else hi = t;
            }
            float p = (lo + hi) * .5f, q = 1f - p;
            return 3f * q * q * p * .84f + 3f * q * p * p + p * p * p;
        }

        private void RefreshDots()
        {
            for (int i = 0; i < _dots.Count; i++)
            {
                _dots[i].Filled = i < _roundIndex;
                _dots[i].color = Challenge && i >= 5 ? L0Colors.Hex("#aa7789") : L0Colors.Hex("#96a274");
            }
        }

        private int ListenPhrase()
        {
            return Challenge ? _rounds[_roundIndex].phrase : 0;
        }

        private void RefreshStage()
        {
            int phrase = ListenPhrase();
            _groundFar.GetComponent<Image>().color = L0Colors.Hex(phrase == 1 ? "#d0e1b9" : phrase == 2 ? "#eedbb1" : phrase == 3 ? "#5c3f77" : "#dce3bc");
            _groundNear.GetComponent<Image>().color = L0Colors.Hex(phrase == 1 ? "#b3d1a6" : phrase == 2 ? "#dfc799" : phrase == 3 ? "#333164" : "#cbd9a8");
            float tilt = !Challenge ? 0f : phrase == 1 ? 2.5f : phrase == 2 ? -2f : 0f;
            _groundFar.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _groundNear.localRotation = Quaternion.Euler(0f, 0f, tilt);
            if (!Challenge) return;
            string[] shades = phrase == 1 ? new[] { "#8bcbb6", "#f5f0b9", "#aeaeeb" } :
                phrase == 2 ? new[] { "#ffc878", "#fff0a8", "#f2ae88" } :
                phrase == 3 ? new[] { "#ff9db4", "#ffdc9c", "#b99fff" } :
                new[] { "#f3d282", "#fff4c1", "#f6e0a0" };
            for (int i = 0; i < _rays.Count; i++)
            {
                var color = L0Colors.Hex(shades[i]);
                color.a = phrase == 3 ? .42f : phrase == 2 ? .24f : phrase == 1 ? .2f : .13f;
                _rays[i].color = color;
            }
            var wash = L0Colors.Hex(phrase == 1 ? "#abd6c1" : phrase == 2 ? "#ffcf89" : phrase == 3 ? "#d789b8" : "#f9dd96");
            wash.a = phrase == 3 ? .42f : .22f;
            _wash.color = wash;
            if (_phraseBridge != null && _begun && _roundIndex > 0 &&
                _rounds[_roundIndex].cluster < 3 &&
                _rounds[_roundIndex].cluster != _rounds[_roundIndex - 1].cluster)
            {
                _phraseBridge.gameObject.SetActive(true);
                _phraseBridge.localScale = Vector3.one * .65f;
                _phraseBridge.DOScale(1f, .34f).SetEase(Ease.OutBack).SetId(this).SetLink(_phraseBridge.gameObject);
                Later(.47f, () => { if (_phraseBridge != null) _phraseBridge.gameObject.SetActive(false); });
            }
        }

        private static float BodyY(Balloon balloon) => -balloon.rt.sizeDelta.y * .84f;

        private void BeginTether()
        {
            foreach (var balloon in _balloons)
            {
                if (balloon.popped) continue;
                balloon.body.DOKill();
                balloon.stringRect.DOKill();
                float drop = (ListenPhrase() == 3 ? 27.648f : 32.256f) * L0UI.Scale;
                balloon.body.anchoredPosition = new Vector2(balloon.body.anchoredPosition.x, BodyY(balloon) - drop);
                balloon.body.localScale = new Vector3(1.027f, .92f, 1f);
                balloon.stringRect.localRotation = Quaternion.identity;
                balloon.stringRect.localScale = new Vector3(1f, .72f, 1f);
            }
        }

        private void TugTethers(int beat)
        {
            foreach (var balloon in _balloons)
            {
                if (balloon.popped) continue;
                float drop = (ListenPhrase() == 3 ? 27.648f : 32.256f) * L0UI.Scale;
                float fraction = beat >= 2 ? .46f : beat == 1 ? .42f : .4f;
                float factor = beat >= 2 ? 1.48f : beat == 1 ? 1.35f : 1.26f;
                var scale = beat >= 2 ? new Vector3(1.048f, .85f, 1f) :
                    beat == 1 ? new Vector3(1.055f, .87f, 1f) : new Vector3(1.047f, .88f, 1f);
                DOTween.Sequence()
                    .Append(balloon.body.DOAnchorPosY(BodyY(balloon) - drop * factor, .36f * fraction))
                    .Join(balloon.body.DOScale(scale, .36f * fraction))
                    .Append(balloon.body.DOAnchorPosY(BodyY(balloon) - drop, .36f * (1f - fraction)))
                    .Join(balloon.body.DOScale(new Vector3(1.027f, .92f, 1f), .36f * (1f - fraction)))
                    .SetId(this).SetLink(balloon.rt.gameObject);
            }
        }

        private void ReleaseTethers()
        {
            foreach (var balloon in _balloons)
            {
                if (balloon.popped) continue;
                float drop = (ListenPhrase() == 3 ? 27.648f : 32.256f) * L0UI.Scale;
                DOTween.Sequence()
                    .Append(balloon.body.DOAnchorPosY(BodyY(balloon) + drop * .4f, .153f))
                    .Join(balloon.body.DOScale(new Vector3(.989f, 1.027f, 1f), .153f))
                    .Append(balloon.body.DOAnchorPosY(BodyY(balloon) - drop * .12f, .0986f))
                    .Join(balloon.body.DOScale(new Vector3(1.01f, .99f, 1f), .0986f))
                    .Append(balloon.body.DOAnchorPosY(BodyY(balloon), .0884f))
                    .Join(balloon.body.DOScale(Vector3.one, .0884f)).SetId(this).SetLink(balloon.rt.gameObject);
                DOTween.Sequence()
                    .Append(balloon.stringRect.DOLocalRotate(new Vector3(0f, 0f, -19f), .1564f))
                    .Join(balloon.stringRect.DOScaleY(.95f, .1564f))
                    .Append(balloon.stringRect.DOLocalRotate(new Vector3(0f, 0f, 1f), .0986f))
                    .Join(balloon.stringRect.DOScaleY(.99f, .0986f))
                    .Append(balloon.stringRect.DOLocalRotate(new Vector3(0f, 0f, -8f), .085f))
                    .Join(balloon.stringRect.DOScaleY(1f, .085f)).SetId(this).SetLink(balloon.rt.gameObject);
            }
        }

        private void ShowConfetti(Balloon balloon)
        {
            float w = balloon.rt.sizeDelta.x / L0UI.Scale;
            float x = balloon.rt.anchoredPosition.x / L0UI.Scale + w * .5f;
            float y = -balloon.rt.anchoredPosition.y / L0UI.Scale + balloon.rt.sizeDelta.y / L0UI.Scale * .42f;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * .25f;
                var fragment = L0UI.LImg(_balloonRoot, "Confetti", x - 3f, y - 5f, 6f, 10f,
                    i % 2 == 0 ? L0Colors.Hex("#f4c55a") : L0Colors.Hex("#d48a9c"), "ui.rounded.8");
                var rt = fragment.rectTransform;
                rt.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                var group = L0UI.Group(rt.gameObject);
                DOTween.Sequence()
                    .Append(rt.DOAnchorPos(rt.anchoredPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 65f * L0UI.Scale, .245f))
                    .Join(rt.DOLocalRotate(new Vector3(0f, 0f, i * 45f + 140f), .245f))
                    .Join(group.DOFade(0f, .245f))
                    .OnComplete(() => Destroy(rt.gameObject)).SetId(this).SetLink(rt.gameObject);
            }
        }

        private IEnumerator PlayCue(Round round)
        {
            _listenButton.DOPunchScale(Vector3.one * .08f, .35f, 3).SetLink(gameObject);
            yield return WaitGameSeconds(0.25f);
            for (int i = _sequenceIndex; i < round.words.Length; i++)
            {
                if (Challenge && round.words.Length > 1) TugTethers(i - _sequenceIndex);
                float len = PlayWordAndGetLength(round.words[i]);
                yield return WaitGameSeconds(Mathf.Max(0.5f, len + 0.12f));
            }
            if (Challenge && round.words.Length > 1) ReleaseTethers();
            _inputLocked = false;
            _prompt.text = Ctx.State.soundMuted ? round.words[_sequenceIndex] : "";
            _prompt.gameObject.SetActive(Ctx.State.soundMuted);
        }

        private void ReplayCue()
        {
            if (_inputLocked || Paused || Stopped || FinishedOnce) return;
            if (_cueRoutine != null) StopCoroutine(_cueRoutine);
            _inputLocked = true;
            if (Challenge && _rounds[_roundIndex].words.Length > 1) BeginTether();
            _cueRoutine = StartCoroutine(PlayCue(_rounds[_roundIndex]));
        }

        private void OnBalloon(Balloon balloon)
        {
            if (_inputLocked || Paused || Stopped || FinishedOnce || balloon.popped) return;
            var round = _rounds[_roundIndex];
            if (balloon.word == round.words[_sequenceIndex])
            {
                balloon.popped = true;
                balloon.bob?.Kill();
                Sfx("sparkle");
                if (Challenge)
                {
                    ShowPopRing(balloon);
                    ShowConfetti(balloon);
                    balloon.body.localScale = new Vector3(1.06f, 1.1f, 1f);
                    balloon.group.alpha = .72f;
                    DOTween.Sequence().Append(balloon.body.DOScale(.91f, .082f))
                        .Join(balloon.group.DOFade(0f, .028f)).SetId(this).SetLink(balloon.rt.gameObject);
                }
                else
                {
                    balloon.group.DOFade(.45f, .2f).SetId(this).SetLink(balloon.rt.gameObject);
                }
                _sequenceIndex++;
                if (_sequenceIndex >= round.words.Length)
                {
                    _inputLocked = true;
                    if (!Challenge) Screen.CompletePracticeUnit(_roundIndex + 1);
                    _roundIndex++;
                    RefreshDots();
                    Later(Challenge ? round.gaps[round.gaps.Length - 1] : .55f, StartRound);
                }
                else if (Ctx.State.soundMuted) _prompt.text = round.words[_sequenceIndex];
            }
            else
            {
                Sfx("tap");
                DOTween.Sequence()
                    .Append(balloon.body.DOLocalRotate(new Vector3(0f, 0f, 4f), .0456f))
                    .Join(balloon.body.DOScale(new Vector3(.96f, .98f, 1f), .0456f))
                    .Append(balloon.body.DOLocalRotate(new Vector3(0f, 0f, -2.4f), .0551f))
                    .Join(balloon.body.DOScale(new Vector3(1.015f, 1f, 1f), .0551f))
                    .Append(balloon.body.DOLocalRotate(new Vector3(0f, 0f, 1f), .0475f))
                    .Append(balloon.body.DOLocalRotate(Vector3.zero, .0418f))
                    .Join(balloon.body.DOScale(Vector3.one, .0418f)).SetId(this).SetLink(balloon.rt.gameObject);
            }
        }

        private void ShowPopRing(Balloon balloon)
        {
            float w = balloon.rt.sizeDelta.x / L0UI.Scale;
            float h = balloon.rt.sizeDelta.y / L0UI.Scale;
            float diameter = w * .8f;
            var ring = L0UI.Local(_balloonRoot, "PopRing",
                balloon.rt.anchoredPosition.x / L0UI.Scale + (w - diameter) / 2f,
                -balloon.rt.anchoredPosition.y / L0UI.Scale + h * .35f - diameter / 2f, diameter, diameter);
            ring.pivot = new Vector2(.5f, .5f);
            ring.anchoredPosition += new Vector2(diameter / 2f, -diameter / 2f) * L0UI.Scale;
            var graphic = ring.gameObject.GetOrAdd<L0BalloonRing>();
            graphic.color = new Color(1f, .93f, .72f, .9f);
            graphic.raycastTarget = false;
            var group = L0UI.Group(ring.gameObject);
            ring.localScale = Vector3.one * .75f;
            DOTween.Sequence().Append(ring.DOScale(1.85f, .185f)).Join(group.DOFade(0f, .185f))
                .OnComplete(() => Destroy(ring.gameObject)).SetId(this).SetLink(ring.gameObject);
        }

        private void Update()
        {
            if (!_begun || !Challenge || Paused || Stopped || FinishedOnce || _failed || _roundIndex >= _rounds.Count) return;
            _beatElapsed += Time.unscaledDeltaTime;
            int beat = Mathf.FloorToInt(_beatElapsed / .5f) % 4;
            if (_beat != beat)
            {
                _beat = beat;
                for (int i = 0; i < _beats.Count; i++)
                    _beats[i].color = i == beat ? L0Colors.Hex("#f7d77e") : L0Colors.Hex("#f5eaba");
                if (!_inputLocked && ListenPhrase() < 3)
                {
                    float lift = (ListenPhrase() == 1 ? 6.528f : ListenPhrase() == 2 ? 8.448f : 3.686f) * L0UI.Scale;
                    for (int i = 0; i < _balloons.Count; i++)
                    {
                        var balloon = _balloons[i];
                        if (balloon.popped) continue;
                        balloon.body.DOAnchorPosY(BodyY(balloon) + ((i + beat) % 2 == 0 ? lift : 0f), .16f)
                            .SetId(this).SetLink(balloon.rt.gameObject);
                    }
                }
            }
            float remain = _timeLimit - (Time.unscaledTime - _startedAt);
            if (_timerFill != null)
            {
                float ratio = Mathf.Clamp01(remain / _timeLimit);
                _timerFill.sizeDelta = new Vector2(900f * L0UI.Scale * ratio, 8f * L0UI.Scale);
                var image = _timerFill.GetComponent<Image>();
                if (image != null) image.color = remain <= 10f ? L0Colors.Hex("#c96654") : Green;
            }
            if (_warning != null) _warning.gameObject.SetActive(remain <= 10f);
            if (remain <= 0f)
            {
                _failed = true;
                _inputLocked = true;
                if (_cueRoutine != null) StopCoroutine(_cueRoutine);
                Ctx.Audio.StopVoice();
                foreach (var balloon in _balloons)
                {
                    if (balloon.popped) continue;
                    balloon.body.DOKill();
                    DOTween.Sequence()
                        .Append(balloon.body.DOAnchorPosY(BodyY(balloon) + 168.96f * L0UI.Scale, .45f).SetEase(Ease.InQuad))
                        .Join(balloon.body.DOLocalRotate(new Vector3(0f, 0f, -10f), .45f))
                        .Join(balloon.body.DOScale(.9f, .45f))
                        .Join(balloon.group.DOFade(0f, .45f)).SetId(this).SetLink(balloon.rt.gameObject);
                }
                Later(.45f, () => Finish(false, _timeLimit));
            }
        }

        public override void PopulateResult(RectTransform parent, bool success)
        {
            L0ArcadeResultArt.Create(parent, success);
        }
    }

    public static class L0ArcadeResultArt
    {
        public static void Create(RectTransform parent, bool success)
        {
            if (!success)
            {
                L0UI.LTxt(parent, "Outcome", "×", 402f, 12f, 52f, 52f, 46f,
                    L0Colors.Hex("#ad6556"), TextAlignmentOptions.Center, true, false);
                return;
            }
            var icon = L0UI.LocalSvg(parent, "Outcome", 402f, 12f, 52f, 52f,
                "vec.icon.star", L0Colors.Hex("#f5cc5e"));
            icon.transform.localScale = Vector3.one * .4f;
            icon.transform.DOScale(1f, .64f).SetEase(Ease.OutBack).SetLink(parent.gameObject);
            var bear = L0UI.Local(parent, "Bear", 120f, 5f, 240f, 180f);
            L0UI.LocalPng(bear, "Body", 0f, 0f, 240f, 180f, "png.toy.celebration_bear_body");
            var left = Arm(bear, "LeftArm", "png.toy.celebration_bear_left", .3719f, .378f);
            var right = Arm(bear, "RightArm", "png.toy.celebration_bear_right", .6342f, .378f);
            L0UI.LocalPng(bear, "Front", 0f, 0f, 240f, 180f, "png.toy.celebration_bear_front");
            Vector2 start = bear.anchoredPosition;
            var dance = DOTween.Sequence()
                .Append(bear.DOAnchorPos(start + new Vector2(-4.096f, 0f) * L0UI.Scale, .1752f))
                .Join(bear.DOLocalRotate(new Vector3(0f, 0f, 5f), .1752f))
                .Join(bear.DOScale(new Vector3(1.075f, .9f, 1f), .1752f))
                .Append(bear.DOAnchorPos(start + new Vector2(-18.432f, 20.736f) * L0UI.Scale, .2774f))
                .Join(bear.DOLocalRotate(new Vector3(0f, 0f, 13f), .2774f))
                .Join(bear.DOScale(new Vector3(.98f, 1.025f, 1f), .2774f))
                .Append(bear.DOAnchorPos(start + new Vector2(-11.776f, 0f) * L0UI.Scale, .2482f))
                .Join(bear.DOLocalRotate(new Vector3(0f, 0f, 4f), .2482f))
                .Join(bear.DOScale(new Vector3(1.06f, .93f, 1f), .2482f))
                .Append(bear.DOAnchorPos(start + new Vector2(15.872f, 15.744f) * L0UI.Scale, .2774f))
                .Join(bear.DOLocalRotate(new Vector3(0f, 0f, -12f), .2774f))
                .Join(bear.DOScale(new Vector3(.99f, 1.04f, 1f), .2774f))
                .Append(bear.DOAnchorPos(start + new Vector2(5.632f, 0f) * L0UI.Scale, .2336f))
                .Join(bear.DOLocalRotate(new Vector3(0f, 0f, -4f), .2336f))
                .Join(bear.DOScale(new Vector3(1.06f, .94f, 1f), .2336f))
                .Append(bear.DOAnchorPos(start, .2482f))
                .Join(bear.DOLocalRotate(Vector3.zero, .2482f))
                .Join(bear.DOScale(Vector3.one, .2482f));
            dance.SetLoops(2).SetLink(parent.gameObject);
            Wave(left, -1f, 0f, parent.gameObject);
            Wave(right, 1f, .14f, parent.gameObject);
        }

        private static RectTransform Arm(Transform parent, string name, string key, float pivotX, float pivotY)
        {
            var image = L0UI.LocalPng(parent, name, 0f, 0f, 240f, 180f, key);
            var rt = image.rectTransform;
            rt.pivot = new Vector2(pivotX, pivotY);
            rt.anchoredPosition = new Vector2(240f * pivotX, -180f * (1f - pivotY)) * L0UI.Scale;
            return rt;
        }

        private static void Wave(RectTransform arm, float direction, float delay, GameObject owner)
        {
            var sequence = DOTween.Sequence().SetDelay(delay)
                .Append(arm.DOLocalRotate(new Vector3(0f, 0f, direction * 35f), .2482f))
                .Append(arm.DOLocalRotate(new Vector3(0f, 0f, direction * 80f), .2044f))
                .Append(arm.DOLocalRotate(new Vector3(0f, 0f, direction * 24f), .2482f))
                .Append(arm.DOLocalRotate(new Vector3(0f, 0f, direction * 67f), .2482f))
                .Append(arm.DOLocalRotate(new Vector3(0f, 0f, direction * 18f), .2774f))
                .Append(arm.DOLocalRotate(Vector3.zero, .2336f));
            sequence.SetLoops(2).SetLink(owner);
        }
    }

}
