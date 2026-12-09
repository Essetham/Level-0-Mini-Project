using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GameTeddy : L0ArcadeGameBase
    {
        private class Round
        {
            public string[] toys;
            public string[] zones;
        }

        public override string Title => "Teddy's Room";
        public RectTransform DragLayer => _dragLayer;
        public override string ResultDetail => _failureKind == "timeout"
            ? Ctx.Text("Time’s up!", "时间到啦！") + "\n" + _failureToy + " → " + _failureExpected
            : _failureKind == "wrong"
                ? Ctx.Text("Wrong spot!", "放错啦！") + "\n" + _failureToy + ": " + _failureActual + " → " + _failureExpected
                : "";

        private readonly List<Round> _rounds = new List<Round>();
        private readonly Dictionary<string, L0ToyDrag> _toys = new Dictionary<string, L0ToyDrag>();
        private readonly Dictionary<string, RectTransform> _resting = new Dictionary<string, RectTransform>();
        private readonly Dictionary<string, Image> _zones = new Dictionary<string, Image>();
        private readonly List<L0ProgressLeaf> _dots = new List<L0ProgressLeaf>();
        private readonly System.Random _rng = new System.Random();

        private const float RoomWidth = 968.71875f;
        private const float RoomHeight = 542.46875f;
        private RectTransform _room;
        private RectTransform _roomScene;
        private RectTransform _placedLayer;
        private RectTransform _dragLayer;
        private RectTransform _teaching;
        private RectTransform _teachingFinger;
        private RectTransform _doorGuide;
        private RectTransform _swap;
        private Image _promptWord;
        private TextMeshProUGUI _promptText;
        private L0TimerRing _timerRing;
        private Sequence _urgent;
        private Tween _teachingTween;
        private int _roundIndex;
        private int _promptIndex;
        private int _placed;
        private string _currentToy;
        private string _currentZone;
        private bool _accepting;
        private bool _timerOn;
        private float _timerDeadline;
        private float _startedAt;
        private float _placementTime;
        private bool _mirrored;
        private bool _prepared;
        private bool _teachingDismissed;
        private int _lastPhase;
        private string _failureKind;
        private string _failureToy;
        private string _failureActual;
        private string _failureExpected;
        private bool _failureMirrored;
        private L0ToyDrag _selectedToy;
        private static readonly Color Ink = L0Colors.Ink;
        private static readonly Color Muted = L0Colors.Hex("#63745c");
        private static readonly Color Green = L0Colors.Hex("#7a956a");

        public override void Prepare(bool challenge)
        {
            Challenge = challenge;
            int completed = Ctx.State.GamePracticeCount(1);
            _roundIndex = !challenge && completed < L0ArcadeData.PlaceWords.Length ? completed : 0;
            BuildRounds();
            BuildUI();
            PrepareRound();
            NextPrompt(false);
            _prepared = true;
        }

        public override void Begin(bool challenge)
        {
            if (!_prepared || challenge != Challenge) Prepare(challenge);
            _startedAt = Time.unscaledTime;
            NextPrompt();
            StartTeaching();
        }

        public override void PopulateLobby(RectTransform parent, System.Action practice, System.Action challenge)
        {
            if (_teaching != null) _teaching.gameObject.SetActive(false);
            if (_doorGuide != null) _doorGuide.gameObject.SetActive(false);
            var practiceButton = L0UI.LBtn(parent, "TeddyPractice", 266f, 436f, 236f, 58f,
                L0Colors.Hex("#f7e7c8"), 29f, "ui.rounded.48", practice);
            L0UI.LTxt(practiceButton.transform, "Label", Ctx.Text("Practice again", "再练一次"), 0f, 0f, 236f, 58f,
                18f, Ink, TextAlignmentOptions.Center, true, false);
            var challengeButton = L0UI.LBtn(parent, "TeddyChallenge", 522f, 436f, 236f, 58f,
                L0Colors.Hex("#d7b782"), 29f, "ui.rounded.48", challenge);
            L0UI.LTxt(challengeButton.transform, "Label", Ctx.Text("Start challenge", "开始挑战"), 0f, 0f, 236f, 58f,
                19f, Ink, TextAlignmentOptions.Center, true, false);
        }

        public override void DebugStep()
        {
            if (!_accepting || Paused || Stopped || FinishedOnce) return;
            if (_toys.TryGetValue(_currentToy, out var toy)) Accept(toy, _currentZone);
        }

        public override void Stop()
        {
            CancelInvoke();
            _urgent?.Kill();
            _teachingTween?.Kill();
            foreach (var t in _toys.Values) if (t != null) t.transform.DOKill();
            _toys.Clear();
            base.Stop();
        }

        protected override void OnResumed(float pausedSeconds)
        {
            _startedAt += pausedSeconds;
            if (_timerOn) _timerDeadline += pausedSeconds;
        }

        private void BuildRounds()
        {
            _rounds.Clear();
            if (!Challenge)
            {
                foreach (var zone in L0ArcadeData.PlaceWords)
                    _rounds.Add(new Round { toys = new[] { "bear" }, zones = new[] { zone } });
            }
            else
            {
                for (int r = 0; r < 14; r++)
                {
                    string toy = L0ArcadeData.PlaceToys[r % L0ArcadeData.PlaceToys.Length];
                    string zone = L0ArcadeData.PlaceWords[(r + r / 4) % L0ArcadeData.PlaceWords.Length];
                    _rounds.Add(new Round { toys = new[] { toy }, zones = new[] { zone } });
                }
            }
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
            L0UI.LFullImg(Root, "Background", L0Colors.Hex("#f6f2e6"));
            var listen = L0UI.LBtn(Root, "Listen", 389, 15, 136, 54, L0Colors.Hex("#ffdfa1"),
                27, "ui.rounded.48", ReplayPrompt);
            L0UI.LocalSvg(listen.transform, "Art", 12, 14, 26, 26, "vec.icon.sound", Ink);
            _promptText = L0UI.LTxt(listen.transform, "Word", "in", 43, 0, 85, 54, 20, Ink, TextAlignmentOptions.Center, true, false);
            _promptWord = L0UI.LocalPng(Root, "PromptWord", 541, 9, 94, 65, "png.cue.bear_in");
            _promptWord.rectTransform.pivot = new Vector2(.5f, .5f);
            _promptWord.rectTransform.anchoredPosition = new Vector2(588f, -41.5f) * L0UI.Scale;
            L0UI.LImg(Root, "RoomShadow", 27.640625f, 122.625f, RoomWidth, RoomHeight,
                new Color(.42f, .31f, .22f, .16f), "ui.rounded.32", true);
            _room = L0UI.Local(Root, "Room", 27.640625f, 115.625f, RoomWidth, RoomHeight);
            var maskGraphic = _room.gameObject.GetOrAdd<L0RoundedMask>();
            maskGraphic.Radius = 29.0616f * L0UI.Scale;
            maskGraphic.raycastTarget = false;
            var mask = _room.gameObject.GetOrAdd<Mask>();
            mask.showMaskGraphic = false;
            _roomScene = L0UI.Local(_room, "Scene", 0, 0, RoomWidth, RoomHeight);
            L0UI.LocalSvg(_roomScene, "Base", 0, 0, RoomWidth, RoomHeight, "vec.room.base", null, false);
            AddZone("in", 121, 142, 138, 191);
            AddZone("out", 170, 354, 194, 52);
            AddZone("on", 523, 135, 349, 103);
            AddZone("under", 561, 249, 281, 141);
            _placedLayer = L0UI.LocalFull(_roomScene, "PlacedToys");
            L0UI.LocalSvg(_roomScene, "Edges", 0, 0, RoomWidth, RoomHeight, "vec.room.edges", null, false);
            var borderRect = L0UI.Local(Root, "RoomBorder", 27.640625f, 115.625f, RoomWidth, RoomHeight);
            var border = borderRect.gameObject.GetOrAdd<L0RoundedBorder>();
            border.Radius = 29.0616f * L0UI.Scale;
            border.color = new Color(.68f, .49f, .34f, .28f);
            border.raycastTarget = false;

            float trayWidth = Challenge ? RoomWidth * .63f : 319.6875f;
            float trayLeft = (1024f - trayWidth) * .5f;
            L0UI.LImg(Root, "TrayShadow", trayLeft, 553.594f, trayWidth, 81.359f, L0Colors.Hex("#a97a4f"), "ui.circle");
            L0UI.LImg(Root, "TrayBorder", trayLeft, 549.594f, trayWidth, 81.359f, L0Colors.Hex("#b88d59"), "ui.circle");
            L0UI.LImg(Root, "Tray", trayLeft + 2f, 551.594f, trayWidth - 4f, 75.359f, L0Colors.Hex("#f8e4bc"), "ui.circle");
            var inner = L0UI.Local(Root, "TrayInner", trayLeft + 25f, 555.594f, trayWidth - 50f, 65f);
            var innerLine = inner.gameObject.GetOrAdd<L0EllipseOutline>();
            innerLine.color = new Color(.66f, .49f, .31f, .28f);
            innerLine.Dashed = Challenge;
            innerLine.raycastTarget = false;

            int count = Challenge ? 14 : 4;
            float dotSize = Challenge ? 11f : 13f;
            float gap = Challenge ? 5f : 10.2f;
            float groupGap = Challenge ? 9f : 0f;
            float width = count * dotSize + (count - 1) * gap + groupGap * (Challenge ? 2 : 0);
            for (int i = 0; i < count; i++)
            {
                float x = (1024f - width) * .5f + i * (dotSize + gap) + (i >= 4 ? groupGap : 0f) + (i >= 8 ? groupGap : 0f);
                var dotRect = L0UI.Local(Root, "Dot" + i, x, 83.125f, dotSize, dotSize);
                var dot = dotRect.gameObject.GetOrAdd<L0ProgressLeaf>();
                dot.color = L0Colors.Hex("#8fa17f");
                dot.raycastTarget = false;
                _dots.Add(dot);
            }

            _dragLayer = L0UI.LocalFull(Root, "DragLayer");
            _swap = L0UI.Local(Root, "RoomSwap", 448f, 290f, 128f, 72f);
            L0UI.LFullImg(_swap, "Background", new Color(1f, .96f, .88f, .9f), "ui.rounded.32");
            L0UI.LocalSvg(_swap, "Icon", 44f, 18f, 40f, 36f, "vec.icon.swap", Ink);
            _swap.gameObject.SetActive(false);
        }

        private void AddZone(string id, float x, float y, float width, float height)
        {
            var img = L0UI.LImg(_roomScene, "Zone_" + id, x, y, width, height, new Color(1f, .9f, .65f, .001f), "ui.rounded.18", true);
            _zones[id] = img;
            L0UI.MakeButton(img.rectTransform, img, () => SelectZone(id));
        }

        private void StartRound()
        {
            if (_roundIndex >= _rounds.Count)
            {
                Finish(true, Time.unscaledTime - _startedAt);
                return;
            }
            PrepareRound();
            int phase = Challenge ? L0ArcadeRules.TeddyPhase(_roundIndex) : 0;
            if (Challenge && phase != _lastPhase)
            {
                _lastPhase = phase;
                BeginSwap();
            }
            else NextPrompt();
        }

        private void PrepareRound()
        {
            ClearToys();
            _selectedToy = null;
            _placed = 0;
            _promptIndex = 0;
            _accepting = false;
            _timerOn = false;
            _mirrored = Challenge && L0ArcadeRules.TeddyMirrored(_roundIndex);
            _roomScene.localScale = new Vector3(_mirrored ? -1f : 1f, 1f, 1f);
            _roomScene.anchoredPosition = new Vector2(_mirrored ? RoomWidth * L0UI.Scale : 0f, 0f);
            BuildToys();
            RefreshDots();
            if (!Challenge && _roundIndex == 0 && !_teachingDismissed) BuildTeaching();
        }

        private void ClearToys()
        {
            foreach (var t in _toys.Values)
                if (t != null) Destroy(t.gameObject);
            _toys.Clear();
        }

        private void BuildToys()
        {
            var round = _rounds[_roundIndex];
            var ids = round.toys;
            float w = 126f, h = 103f;
            float start = 449f;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                if (_resting.TryGetValue(id, out var old))
                {
                    if (old != null) Destroy(old.gameObject);
                    _resting.Remove(id);
                }
                var rt = L0UI.Local(_dragLayer, "Toy_" + id, start + i * 136f, 533f, w, h);
                var art = L0UI.LocalPng(rt, "Art", 0f, 0f, w, h, "png.toy." + id);
                art.rectTransform.pivot = new Vector2(.5f, .5f);
                art.rectTransform.anchoredPosition = new Vector2(w * .5f, -h * .5f) * L0UI.Scale;
                if (Challenge)
                {
                    var clock = L0UI.Local(rt, "TimerRing", -w * .12f, -h * .2f, w * 1.24f, h * 1.4f);
                    _timerRing = clock.gameObject.GetOrAdd<L0TimerRing>();
                    _timerRing.color = Green;
                    _timerRing.raycastTarget = false;
                    _timerRing.gameObject.SetActive(false);
                }
                art.raycastTarget = true;
                var drag = rt.gameObject.GetOrAdd<L0ToyDrag>();
                drag.game = this;
                drag.toyId = id;
                drag.SetHome(rt.anchoredPosition);
                _toys[id] = drag;
            }
        }

        private void RefreshDots()
        {
            for (int i = 0; i < _dots.Count; i++)
            {
                _dots[i].Filled = i < _roundIndex;
                _dots[i].color = !Challenge || i < 4 ? L0Colors.Hex("#789b77") :
                    i < 8 ? L0Colors.Hex("#9f82ac") : L0Colors.Hex("#c16c68");
            }
        }

        private void NextPrompt(bool begin = true)
        {
            var round = _rounds[_roundIndex];
            if (_promptIndex >= round.toys.Length)
            {
                CompleteRound();
                return;
            }
            _currentToy = round.toys[_promptIndex];
            _currentZone = round.zones[_promptIndex];
            L0UI.SetPng(_promptWord, "png.cue." + _currentToy + "_" + _currentZone);
            _promptWord.rectTransform.localScale = new Vector3(_mirrored ? -1f : 1f, 1f, 1f);
            _promptText.text = _currentZone;
            _accepting = begin;
            foreach (var pair in _zones)
                pair.Value.color = new Color(1, 1, 1, .001f);
            if (begin) PlayWord(_currentZone);
            if (begin && Challenge)
            {
                _timerOn = true;
                _placementTime = L0ArcadeRules.TeddySeconds(_roundIndex);
                _timerDeadline = Time.unscaledTime + _placementTime;
                if (_timerRing != null)
                {
                    _timerRing.Remaining = 1f;
                    _timerRing.color = L0Colors.Hex(L0ArcadeRules.TeddyPhase(_roundIndex) == 0 ? "#78a578" :
                        L0ArcadeRules.TeddyPhase(_roundIndex) == 1 ? "#9b80b0" : "#c97168");
                    _timerRing.gameObject.SetActive(true);
                }
            }
        }

        private void ReplayPrompt()
        {
            if (!_accepting || Paused || Stopped) return;
            PlayWord(_currentZone);
        }

        public bool CanDrag(string toyId)
        {
            return _accepting && !Paused && !Stopped && !FinishedOnce && toyId == _currentToy;
        }

        public void OnToyPointerDown(string toyId)
        {
            if (!CanDrag(toyId)) return;
            _teachingDismissed = true;
            _teachingTween?.Kill();
            if (_teaching != null) _teaching.gameObject.SetActive(false);
            if (_doorGuide != null) _doorGuide.gameObject.SetActive(false);
            StopUrgent();
        }

        public void SelectToy(L0ToyDrag toy)
        {
            if (toy != null && CanDrag(toy.toyId)) _selectedToy = toy;
        }

        private void SelectZone(string zone)
        {
            if (_selectedToy == null || !CanDrag(_selectedToy.toyId)) return;
            if (zone == _currentZone) Accept(_selectedToy, zone);
            else Wrong(_selectedToy, zone);
            _selectedToy = null;
        }

        public void OnToyDropped(L0ToyDrag toy, Vector2 screen)
        {
            if (!CanDrag(toy.toyId)) return;
            var canvas = GetComponentInParent<Canvas>();
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_room, screen, cam, out var local);
            float x = local.x / L0UI.Scale;
            float y = -local.y / L0UI.Scale;
            string zone = ZoneAtRoomPoint(x, y, _mirrored);
            if (zone == _currentZone) Accept(toy, zone);
            else if (zone == null) toy.ReturnHome();
            else Wrong(toy, zone);
        }

        public static string ZoneAtRoomPoint(float x, float y, bool mirrored)
        {
            if (mirrored) x = RoomWidth - x;
            if (x >= 121f && x <= 259f && y >= 142f && y <= 333f) return "in";
            if (x >= 170f && x <= 364f && y >= 354f && y <= 406f) return "out";
            if (x >= 523f && x <= 872f && y >= 135f && y <= 238f) return "on";
            if (x >= 561f && x <= 842f && y >= 249f && y <= 390f) return "under";
            return null;
        }

        private void Accept(L0ToyDrag toy, string zone)
        {
            OnToyPointerDown(toy.toyId);
            _accepting = false;
            _timerOn = false;
            StopUrgent();
            if (_timerRing != null) _timerRing.gameObject.SetActive(false);
            Sfx("success");
            _placed++;
            _promptIndex++;
            var rt = toy.Rect;
            rt.SetParent(_placedLayer, true);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var rest = RestPosition(zone);
            rt.DOAnchorPos(new Vector2(rest.x * L0UI.Scale, -rest.y * L0UI.Scale), 0.26f).SetEase(Ease.OutCubic);
            rt.DOScale(rest.z, 0.26f);
            _toys.Remove(toy.toyId);
            _resting[toy.toyId] = rt;
            RefreshDots();
            if (_placed >= (_rounds[_roundIndex].toys.Length))
            {
                if (!Challenge) Screen.CompletePracticeUnit(_roundIndex + 1);
                _roundIndex++;
                if (_roundIndex >= _rounds.Count)
                {
                    Later(.45f, Win);
                }
                else
                {
                    Later(.55f, StartRound);
                }
            }
            else
            {
                Later(.35f, () => NextPrompt());
            }
        }

        private void Wrong(L0ToyDrag toy, string zone)
        {
            _accepting = false;
            _timerOn = false;
            StopUrgent();
            if (_timerRing != null) _timerRing.gameObject.SetActive(false);
            Sfx("tap");
            if (Challenge)
            {
                CaptureFailure("wrong", toy.toyId, zone);
                var rest = RestPosition(zone);
                Vector3 world = _roomScene.TransformPoint(new Vector3(rest.x * L0UI.Scale, -rest.y * L0UI.Scale));
                var rt = toy.Rect;
                Vector3 center = rt.TransformPoint(rt.rect.center);
                rt.pivot = new Vector2(.5f, .5f);
                rt.position = center;
                var target = (Vector2)_dragLayer.InverseTransformPoint(world) -
                    new Vector2(_dragLayer.rect.xMin, _dragLayer.rect.yMax);
                Vector2 start = rt.anchoredPosition;
                DOTween.Sequence()
                    .Append(rt.DOAnchorPos(Vector2.Lerp(start, target, .35f) + Vector2.up * 14f * L0UI.Scale, .119f))
                    .Join(rt.DOLocalRotate(new Vector3(0f, 0f, 13f), .119f))
                    .Append(rt.DOAnchorPos(target + Vector2.down * 13f * L0UI.Scale, .221f))
                    .Join(rt.DOLocalRotate(new Vector3(0f, 0f, -12f), .221f))
                    .Join(rt.DOScale(new Vector3(1.07f, .73f, 1f), .221f))
                    .SetId(this).SetLink(rt.gameObject);
                Later(.34f, Lose);
                return;
            }
            toy.ReturnHome();
            Later(.35f, RetryPrompt);
        }

        private void RetryPrompt()
        {
            if (FinishedOnce) return;
            _accepting = true;
            PlayWord(_currentZone);
        }

        private void CompleteRound()
        {
            _accepting = false;
            _timerOn = false;
        }

        private void Win() => Finish(true, Time.unscaledTime - _startedAt);
        private void Lose() => Finish(false, Time.unscaledTime - _startedAt);

        private void CaptureFailure(string kind, string toy, string actual)
        {
            _failureKind = kind;
            _failureToy = toy;
            _failureActual = actual;
            _failureExpected = _currentZone;
            _failureMirrored = _mirrored;
        }

        private void BeginSwap()
        {
            _accepting = false;
            _timerOn = false;
            _swap.gameObject.SetActive(true);
            var icon = (RectTransform)_swap.Find("Icon");
            Vector2 start = icon.anchoredPosition;
            var group = L0UI.Group(icon.gameObject);
            group.alpha = .35f;
            icon.anchoredPosition = start + Vector2.left * 4.8f * L0UI.Scale;
            DOTween.Sequence()
                .Append(icon.DOAnchorPos(start + Vector2.right * 3.6f * L0UI.Scale, .3735f))
                .Join(group.DOFade(1f, .3735f))
                .Append(icon.DOAnchorPos(start, .4565f)).SetId(this).SetLink(_swap.gameObject);
            Later(.83f, () =>
            {
                _swap.gameObject.SetActive(false);
                NextPrompt();
            });
        }

        private static Vector2 TeachingPoint(float x, float y)
            => new Vector2(27.640625f + RoomWidth * x / 1000f, 115.625f + RoomHeight * y / 560f);

        private static Vector2 TeachingCurve(float t)
        {
            var a = TeachingPoint(484f, 474f);
            var b = TeachingPoint(374f, 423f);
            var c = TeachingPoint(229f, 263f);
            return (1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c;
        }

        private void BuildTeaching()
        {
            if (_teaching != null) Destroy(_teaching.gameObject);
            if (_doorGuide != null) Destroy(_doorGuide.gameObject);
            _doorGuide = L0UI.Local(_roomScene, "TeachingDoor", 121f, 142f, 138f, 191f);
            var door = _doorGuide.gameObject.GetOrAdd<L0DoorGuide>();
            door.color = new Color(.15f, .48f, .43f, .5f);
            door.raycastTarget = false;
            var arrow = L0UI.LocalSvg(_doorGuide, "Arrow", 38f, 43f, 62f, 62f, "vec.icon.arrow_right", Color.white);
            arrow.rectTransform.pivot = new Vector2(.5f, .5f);
            arrow.rectTransform.anchoredPosition = new Vector2(69f, -74f) * L0UI.Scale;
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            _teaching = L0UI.LocalFull(Root, "Teaching");
            for (int i = 0; i <= 27; i++)
            {
                Vector2 point = TeachingCurve(i / 27f);
                var dot = L0UI.LImg(_teaching, "PathDot" + i, point.x - 2.4f, point.y - 2.4f, 4.8f, 4.8f,
                    L0Colors.Hex("#278579"), "ui.circle");
                dot.raycastTarget = false;
            }
            var first = TeachingCurve(0f);
            _teachingFinger = L0UI.Local(_teaching, "Finger", first.x - 19f, first.y - 19f, 38f, 38f);
            L0UI.LocalSvg(_teachingFinger, "Icon", 0f, 0f, 38f, 38f, "vec.icon.guide_hand", L0Colors.Hex("#3b8275"));
        }

        private void StartTeaching()
        {
            if (_teaching == null || _teachingDismissed) return;
            _teachingTween?.Kill();
            var group = L0UI.Group(_teachingFinger.gameObject);
            var middle = TeachingPoint(374f, 423f);
            var end = TeachingPoint(229f, 263f);
            var cycle = DOTween.Sequence()
                .AppendInterval(.252f)
                .Append(_teachingFinger.DOAnchorPos(new Vector2(middle.x - 19f, -(middle.y - 19f)) * L0UI.Scale, .558f).SetEase(TeachingEase))
                .Append(_teachingFinger.DOAnchorPos(new Vector2(end.x - 19f, -(end.y - 19f)) * L0UI.Scale, .486f).SetEase(TeachingEase))
                .AppendInterval(.198f)
                .Append(group.DOFade(0f, .306f).SetEase(Ease.Linear))
                .SetLoops(2, LoopType.Restart);
            _teachingTween = DOTween.Sequence().AppendInterval(.23f).Append(cycle)
                .OnComplete(() => { if (_teachingFinger != null) _teachingFinger.gameObject.SetActive(false); })
                .SetId(this).SetLink(_teaching.gameObject);
        }

        private static float TeachingEase(float time, float duration, float overshoot, float period)
        {
            float x = Mathf.Clamp01(time / duration), lo = 0f, hi = 1f;
            for (int i = 0; i < 20; i++)
            {
                float t = (lo + hi) * .5f, u = 1f - t;
                float value = 3f * u * u * t * .46f + 3f * u * t * t * .33f + t * t * t;
                if (value < x) lo = t; else hi = t;
            }
            float p = (lo + hi) * .5f, q = 1f - p;
            return 3f * q * q * p * .08f + 3f * q * p * p * .95f + p * p * p;
        }

        private void StartUrgent(L0ToyDrag toy)
        {
            var art = toy.transform.Find("Art") as RectTransform;
            if (art == null) return;
            Vector2 start = art.anchoredPosition;
            art.localRotation = Quaternion.Euler(0f, 0f, 12f);
            art.localScale = new Vector3(1f, .94f, 1f);
            _urgent = DOTween.Sequence()
                .Append(art.DOAnchorPos(start + Vector2.up * 103f * .06f * L0UI.Scale, .288f))
                .Join(art.DOLocalRotate(new Vector3(0f, 0f, -12f), .288f))
                .Join(art.DOScale(new Vector3(.95f, 1.07f, 1f), .288f))
                .Append(art.DOAnchorPos(start, .312f))
                .Join(art.DOLocalRotate(new Vector3(0f, 0f, 12f), .312f))
                .Join(art.DOScale(new Vector3(1f, .94f, 1f), .312f))
                .SetLoops(-1, LoopType.Restart).SetId(this).SetLink(toy.gameObject);
        }

        private void StopUrgent()
        {
            _urgent?.Kill();
            _urgent = null;
            if (!_toys.TryGetValue(_currentToy ?? "", out var toy) || toy == null) return;
            var art = toy.transform.Find("Art") as RectTransform;
            if (art == null) return;
            art.localRotation = Quaternion.identity;
            art.localScale = Vector3.one;
            art.anchoredPosition = new Vector2(63f, -51.5f) * L0UI.Scale;
        }

        public override void PopulateResult(RectTransform parent, bool success)
        {
            if (success)
            {
                L0ArcadeResultArt.Create(parent, true);
                return;
            }
            L0UI.LTxt(parent, "Outcome", "×", 422f, 4f, 45f, 45f, 40f,
                L0Colors.Hex("#ad6556"), TextAlignmentOptions.Center, true, false);
            var room = L0UI.Local(parent, "MiniRoom", 55f, 10f, 370f, 195f);
            var clip = room.gameObject.GetOrAdd<L0RoundedMask>();
            clip.Radius = 29.0616f * 370f / RoomWidth * L0UI.Scale;
            clip.raycastTarget = false;
            var mask = room.gameObject.GetOrAdd<Mask>();
            mask.showMaskGraphic = false;
            var scene = L0UI.Local(room, "Scene", 0f, 0f, 370f, 195f);
            if (_failureMirrored)
            {
                scene.localScale = new Vector3(-1f, 1f, 1f);
                scene.anchoredPosition = new Vector2(370f * L0UI.Scale, 0f);
            }
            L0UI.LocalSvg(scene, "Room", 0f, 0f, 370f, 195f, "vec.room.base", null, false);
            Vector3 expected = RestPosition(_failureExpected);
            float expectedX = expected.x / RoomWidth * 370f;
            float expectedY = expected.y / RoomHeight * 195f;
            var marker = L0UI.LImg(scene, "ExpectedMarker", expectedX - 20f, expectedY - 20f, 40f, 40f,
                new Color(.13f, .53f, .44f, .8f), "ui.circle");
            marker.raycastTarget = false;
            var word = L0UI.LTxt(scene, "ExpectedWord", _failureExpected, expectedX - 35f, expectedY - 43f, 70f, 25f,
                13f, Ink, TextAlignmentOptions.Center, true, false);
            if (_failureMirrored)
            {
                word.rectTransform.pivot = new Vector2(.5f, .5f);
                word.rectTransform.anchoredPosition = new Vector2(expectedX, -(expectedY - 30.5f)) * L0UI.Scale;
                word.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
            Vector3 actual = _failureActual == "tray" ? new Vector3(RoomWidth * .5f, RoomHeight * .865f, .55f) : RestPosition(_failureActual);
            float actualX = actual.x / RoomWidth * 370f;
            float actualY = actual.y / RoomHeight * 195f;
            L0UI.LocalPng(scene, "ActualToy", actualX - 25f, actualY - 20f, 50f, 40f, "png.toy." + _failureToy);
            L0UI.LocalSvg(scene, "Edges", 0f, 0f, 370f, 195f, "vec.room.edges", null, false);
        }

        private static Vector3 RestPosition(string zone)
        {
            switch (zone)
            {
                case "in": return new Vector3(RoomWidth * .195f, RoomHeight * .505f, .62f);
                case "out": return new Vector3(RoomWidth * .278f, RoomHeight * .663f, .55f);
                case "on": return new Vector3(RoomWidth * .72f, RoomHeight * .35f, .58f);
                default: return new Vector3(RoomWidth * .725f, RoomHeight * .61f, .52f);
            }
        }

        private void Update()
        {
            if (!Challenge || !_timerOn || Paused || Stopped || FinishedOnce) return;
            float remain = _timerDeadline - Time.unscaledTime;
            if (_timerRing != null)
            {
                float ratio = Mathf.Clamp01(remain / _placementTime);
                _timerRing.Remaining = ratio;
            }
            if (_toys.TryGetValue(_currentToy, out var toy))
            {
                if (toy.IsDragging && _urgent != null) StopUrgent();
                else if (!toy.IsDragging && remain <= 2.4f && _urgent == null) StartUrgent(toy);
            }
            if (remain <= 0f)
            {
                _timerOn = false;
                _accepting = false;
                StopUrgent();
                CaptureFailure("timeout", _currentToy, "tray");
                Lose();
            }
        }
    }

}
