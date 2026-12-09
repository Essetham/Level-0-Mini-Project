using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GamePairs : L0ArcadeGameBase
    {
        private class Card
        {
            public string word;
            public bool left;
            public bool matched;
            public RectTransform rt;
            public Image bg;
        }

        public override string Title => "Opposite Pairs";

        private readonly List<Card> _cards = new List<Card>();
        private readonly List<Image> _dots = new List<Image>();
        private readonly System.Random _rng = new System.Random();
        private RectTransform _boardRoot;
        private RectTransform _timerFill;
        private TextMeshProUGUI _boardLabel;
        private Card _selected;
        private int _boardIndex;
        private int _pairsDone;
        private int _pairsDoneBoard;
        private bool _locked;
        private float _startedAt;
        private float _timeLimit = 60f;

        private static readonly Color Ink = L0Colors.Ink;
        private static readonly Color Muted = L0Colors.Hex("#63745c");
        private static readonly Color Green = L0Colors.Hex("#7a956a");
        private static readonly Color Paper = L0Colors.Hex("#fffdf3");

        public override void Begin(bool challenge)
        {
            Challenge = challenge;
            _startedAt = Time.unscaledTime;
            _boardIndex = 0;
            _pairsDone = 0;
            BuildUI();
            BuildBoard();
        }

        public override void DebugStep()
        {
            if (_locked || FinishedOnce) return;
            Card a = null;
            foreach (var c in _cards) if (!c.matched) { a = c; break; }
            if (a == null) return;
            var partner = L0ArcadeData.PairPartners(_boardIndex, a.word);
            if (partner.Length != 2) return;
            Card b = null;
            foreach (var c in _cards)
                if (!c.matched && c.left != a.left && (c.word == partner[0] || c.word == partner[1])) { b = c; break; }
            if (b != null) Match(a, b);
        }

        public override void Stop()
        {
            CancelInvoke();
            base.Stop();
        }

        private void BuildUI()
        {
            L0UI.FullImg(Root, "Paper", Color.white, "ui.paper");

            for (int i = 0; i < 6; i++)
            {
                var dot = L0UI.LImg(Root, "Dot" + i, 452f + i * 22f, 14f, 14f, 14f,
                    new Color(0.78f, 0.8f, 0.7f, 1f), "ui.circle", false, false);
                dot.raycastTarget = false;
                _dots.Add(dot);
            }

            _boardLabel = L0UI.LTxt(Root, "BoardLabel", "", 62f, 10f, 340f, 28f, 15f, Muted, TextAlignmentOptions.Left, false, false);

            if (Challenge)
            {
                L0UI.LImg(Root, "TimerTrack", 62f, 40f, 900f, 8f, new Color(0.85f, 0.83f, 0.72f, 1f), "ui.rounded.8", true).raycastTarget = false;
                var fill = L0UI.LImg(Root, "TimerFill", 62f, 40f, 900f, 8f, Green, "ui.rounded.8", true);
                fill.raycastTarget = false;
                _timerFill = fill.rectTransform;
                _timerFill.pivot = new Vector2(0f, 0.5f);
                _timerFill.anchoredPosition = new Vector2(62f * L0UI.Scale, -44f * L0UI.Scale);
            }

            var center = L0UI.LTxt(Root, "Center", "↔", 472f, 330f, 80f, 60f, 34f, L0Colors.Hex("#9fb39a"), TextAlignmentOptions.Center, false, false);
            center.raycastTarget = false;

            _boardRoot = L0UI.LocalFull(Root, "Board");
        }

        private void BuildBoard()
        {
            for (int i = _boardRoot.childCount - 1; i >= 0; i--) Destroy(_boardRoot.GetChild(i).gameObject);
            _cards.Clear();
            _selected = null;
            _pairsDoneBoard = 0;
            _locked = false;

            var pairs = L0ArcadeData.PairBoards[_boardIndex];
            var left = new List<string>();
            var right = new List<string>();
            for (int i = 0; i < pairs.Length; i += 2)
            {
                left.Add(pairs[i]);
                right.Add(pairs[i + 1]);
            }
            Shuffle(left);
            Shuffle(right);

            _boardLabel.text = Challenge
                ? "第 " + (_boardIndex + 1) + " / 2 版 · 在 60 秒内连出 3 组反义词"
                : "第 " + (_boardIndex + 1) + " / 2 版 · 找出 3 组反义词";

            for (int i = 0; i < 3; i++)
            {
                CreateCard(left[i], true, i);
                CreateCard(right[i], false, i);
            }
            RefreshDots();
        }

        private void CreateCard(string word, bool left, int row)
        {
            float x = left ? 58f : 582f;
            float y = 120f + row * 180f;
            float w = 384f, h = 150f;
            var bg = L0UI.LImg(_boardRoot, "Card_" + word, x, y, w, h, Paper, "ui.rounded.18", true);
            var card = new Card { word = word, left = left, rt = (RectTransform)bg.transform, bg = bg };
            L0UI.MakeButton(card.rt, bg, () => OnCard(card));
            L0UI.LocalSvg(card.rt, "Art", 16f, 14f, 160f, 120f, "vec.word." + word);
            L0UI.LTxt(card.rt, "Label", word, 186f, 54f, 176f, 44f, 20f, Ink, TextAlignmentOptions.Left, true, false);
            L0UI.LImg(card.rt, "Socket", left ? w - 20f : 2f, h * 0.5f - 10f, 20f, 20f, L0Colors.Hex("#cfe0c8"), "ui.circle", false, false).raycastTarget = false;
            _cards.Add(card);
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void OnCard(Card card)
        {
            if (_locked || card.matched || FinishedOnce) return;
            if (_selected == null)
            {
                _selected = card;
                Select(card, true);
                PlayWord(card.word);
                return;
            }
            if (_selected == card)
            {
                Select(card, false);
                _selected = null;
                return;
            }
            if (_selected.left == card.left)
            {
                Select(_selected, false);
                _selected = card;
                Select(card, true);
                PlayWord(card.word);
                return;
            }
            var partner = L0ArcadeData.PairPartners(_boardIndex, _selected.word);
            bool ok = partner.Length == 2 && (partner[0] == card.word || partner[1] == card.word);
            if (ok) Match(_selected, card);
            else Miss(_selected, card);
        }

        private void Select(Card card, bool on)
        {
            card.bg.color = on ? L0Colors.Hex("#fff4d4") : Paper;
            card.rt.DOScale(on ? 1.03f : 1f, 0.12f);
        }

        private void Match(Card a, Card b)
        {
            _locked = true;
            _selected = null;
            a.matched = b.matched = true;
            Select(a, false);
            Select(b, false);
            a.bg.color = b.bg.color = L0Colors.Hex("#eef4e4");
            Sfx("success");
            PlayWord(b.word);
            CreateWire(a, b);
            _pairsDone++;
            _pairsDoneBoard++;
            if (!Challenge) Screen.CompletePracticeUnit();
            RefreshDots();
            if (_pairsDoneBoard >= 3)
            {
                Invoke(nameof(NextBoard), 0.55f);
            }
            else
            {
                Invoke(nameof(Unlock), 0.3f);
            }
        }

        private void Unlock()
        {
            _locked = false;
        }

        private void Miss(Card a, Card b)
        {
            _locked = true;
            Sfx("tap");
            a.rt.DOShakeAnchorPos(0.3f, new Vector2(8f, 0f), 10, 90f, false, true);
            b.rt.DOShakeAnchorPos(0.3f, new Vector2(8f, 0f), 10, 90f, false, true);
            a.bg.color = b.bg.color = L0Colors.Hex("#f7ddd4");
            Invoke(nameof(ClearMiss), 0.38f);
        }

        private void ClearMiss()
        {
            foreach (var c in _cards) if (!c.matched) c.bg.color = Paper;
            _selected = null;
            _locked = false;
        }

        private void NextBoard()
        {
            if (FinishedOnce) return;
            _boardIndex++;
            if (_boardIndex >= 2)
            {
                Finish(true, Time.unscaledTime - _startedAt);
                return;
            }
            BuildBoard();
        }

        private void RefreshDots()
        {
            for (int i = 0; i < _dots.Count; i++)
                _dots[i].color = i < _pairsDone ? Green : (i == _pairsDone ? L0Colors.GoldBright : new Color(0.78f, 0.8f, 0.7f, 1f));
        }

        private void CreateWire(Card a, Card b)
        {
            var start = new Vector2(a.left ? a.rt.anchoredPosition.x + 384f * L0UI.Scale : a.rt.anchoredPosition.x,
                                    a.rt.anchoredPosition.y - 75f * L0UI.Scale);
            var end = new Vector2(b.left ? b.rt.anchoredPosition.x + 384f * L0UI.Scale : b.rt.anchoredPosition.x,
                                  b.rt.anchoredPosition.y - 75f * L0UI.Scale);
            var mid = (start + end) * 0.5f;
            var delta = end - start;
            float len = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var rt = L0UI.Local(_boardRoot, "Wire", 0f, 0f, len / L0UI.Scale, 3f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = mid;
            rt.sizeDelta = new Vector2(len, 3f * L0UI.Scale);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = Green;
            img.raycastTarget = false;
            rt.DOScaleY(0.1f, 0f);
            rt.DOScaleY(1f, 0.22f).SetEase(Ease.OutCubic);
        }

        private void Update()
        {
            if (!Challenge || FinishedOnce) return;
            float remain = _timeLimit - (Time.unscaledTime - _startedAt);
            if (_timerFill != null)
            {
                float ratio = Mathf.Clamp01(remain / _timeLimit);
                _timerFill.sizeDelta = new Vector2(900f * L0UI.Scale * ratio, 8f * L0UI.Scale);
            }
            if (remain <= 0f) Finish(false, _timeLimit);
        }
    }
}
