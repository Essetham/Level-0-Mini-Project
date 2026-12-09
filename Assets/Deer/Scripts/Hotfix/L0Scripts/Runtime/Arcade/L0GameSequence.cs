using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GameSequence : L0ArcadeGameBase
    {
        public override string Title => "Move & Remember";

        private readonly List<string[]> _rounds = new List<string[]>();
        private readonly List<string> _entered = new List<string>();
        private readonly List<Image> _dots = new List<Image>();
        private readonly List<SVGImage> _slotArts = new List<SVGImage>();
        private readonly List<Button> _buttons = new List<Button>();
        private readonly List<SVGImage> _buttonArts = new List<SVGImage>();
        private readonly System.Random _rng = new System.Random();

        private RectTransform _stage;
        private RectTransform _runner;
        private SVGImage _cue;
        private TextMeshProUGUI _phaseLabel;
        private TextMeshProUGUI _roundLabel;
        private RectTransform _timerFill;
        private int _roundIndex;
        private int _demoIndex;
        private float _runnerX = 171f;
        private float _dir = 1f;
        private bool _locked = true;
        private bool _demo;
        private float _startedAt;
        private float _timeLimit = 45f;

        private static readonly Color Ink = L0Colors.Ink;
        private static readonly Color Muted = L0Colors.Hex("#63745c");
        private static readonly Color Green = L0Colors.Hex("#7a956a");

        public override void Begin(bool challenge)
        {
            Challenge = challenge;
            _startedAt = Time.unscaledTime;
            _roundIndex = 0;
            BuildRounds();
            BuildUI();
            StartRound();
        }

        public override void DebugStep()
        {
            if (_locked || _demo || FinishedOnce) return;
            var seq = _rounds[_roundIndex];
            if (_entered.Count < seq.Length) OnAction(seq[_entered.Count]);
        }

        public override void Stop()
        {
            CancelInvoke();
            StopAllCoroutines();
            _runner?.DOKill();
            base.Stop();
        }

        private void BuildRounds()
        {
            _rounds.Clear();
            if (!Challenge)
            {
                foreach (var seq in L0ArcadeData.SequencePractice) _rounds.Add(seq);
                return;
            }
            _rounds.Add(new[] { "walk", "stop" });
            var used = new HashSet<string> { "walk|stop" };
            foreach (int len in new[] { 2, 3, 3 })
            {
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    var seq = new string[len];
                    for (int i = 0; i < len; i++)
                    {
                        string pick;
                        do pick = L0ArcadeData.SequenceActions[_rng.Next(L0ArcadeData.SequenceActions.Length)];
                        while (i > 0 && pick == seq[i - 1]);
                        seq[i] = pick;
                    }
                    string key = string.Join("|", seq);
                    if (used.Add(key)) { _rounds.Add(seq); break; }
                }
            }
            while (_rounds.Count < 4) _rounds.Add(new[] { "walk", "stop" });
        }

        private void BuildUI()
        {
            L0UI.FullImg(Root, "Paper", Color.white, "ui.paper");

            _phaseLabel = L0UI.LTxt(Root, "Phase", "先看动作", 62f, 16f, 320f, 30f, 16f, Ink, TextAlignmentOptions.Left, true, false);
            _roundLabel = L0UI.LTxt(Root, "Round", "", 62f, 46f, 320f, 26f, 14f, Muted, TextAlignmentOptions.Left, false, false);

            for (int i = 0; i < 4; i++)
            {
                var dot = L0UI.LImg(Root, "Dot" + i, 452f + i * 22f, 18f, 14f, 14f,
                    new Color(0.78f, 0.8f, 0.7f, 1f), "ui.circle", false, false);
                dot.raycastTarget = false;
                _dots.Add(dot);
            }

            if (Challenge)
            {
                L0UI.LImg(Root, "TimerTrack", 62f, 78f, 900f, 8f, new Color(0.85f, 0.83f, 0.72f, 1f), "ui.rounded.8", true).raycastTarget = false;
                var fill = L0UI.LImg(Root, "TimerFill", 62f, 78f, 900f, 8f, Green, "ui.rounded.8", true);
                fill.raycastTarget = false;
                _timerFill = fill.rectTransform;
                _timerFill.pivot = new Vector2(0f, 0.5f);
                _timerFill.anchoredPosition = new Vector2(62f * L0UI.Scale, -82f * L0UI.Scale);
            }

            var slots = L0UI.Local(Root, "Slots", 0f, 100f, 1024f, 110f);

            _stage = L0UI.Local(Root, "Stage", 62f, 200f, 900f, 380f);
            L0UI.LocalSvg(_stage, "Art", 0f, 0f, 900f, 380f, "vec.ui.stage", null, false);

            _cue = L0UI.LocalSvg(_stage, "Cue", 380f, 96f, 140f, 105f, "vec.word.walk");
            _cue.gameObject.SetActive(false);

            _runner = L0UI.Local(_stage, "Runner", 0f, 0f, 108f, 171f);
            var runnerArt = L0UI.LocalSvg(_runner, "Art", 0f, 0f, 108f, 171f, "vec.stage.runner");
            runnerArt.raycastTarget = false;
            _runner.pivot = new Vector2(0.5f, 0.5f);
            _runner.anchoredPosition = new Vector2(_runnerX * L0UI.Scale, -300f * L0UI.Scale);

            float start = 512f - (3f * 196f) * 0.5f;
            for (int i = 0; i < 3; i++)
            {
                string action = L0ArcadeData.SequenceActions[i];
                var bg = L0UI.LImg(Root, "Action_" + action, start + i * 196f, 590f, 180f, 106f, L0Colors.Hex("#fffdf3"), "ui.rounded.18", true);
                var art = L0UI.LocalSvg(bg.transform, "Art", 45f, 4f, 90f, 68f, "vec.word." + action);
                L0UI.LTxt(bg.transform, "Label", action, 0f, 76f, 180f, 28f, 15f, Ink, TextAlignmentOptions.Center, true, false);
                var btn = L0UI.MakeButton((RectTransform)bg.transform, bg, () => OnAction(action));
                _buttons.Add(btn);
                _buttonArts.Add(art);
            }
        }

        private void StartRound()
        {
            if (_roundIndex >= _rounds.Count)
            {
                Finish(true, Time.unscaledTime - _startedAt);
                return;
            }
            _entered.Clear();
            _demoIndex = 0;
            _demo = true;
            _locked = true;
            _roundLabel.text = Challenge ? "第 " + (_roundIndex + 1) + " / 4 组" : "练习 " + (_roundIndex + 1) + " / 4";
            RefreshDots();
            BuildSlots();
            RefreshSlots(-1);
            SetButtonsEnabled(false);
            _phaseLabel.text = "先看动作";
            StartCoroutine(DemoRoutine());
        }

        private void BuildSlots()
        {
            foreach (var art in _slotArts) if (art != null) Destroy(art.transform.parent.gameObject);
            _slotArts.Clear();
            var seq = _rounds[_roundIndex];
            float w = 92f, gap = 22f;
            float total = seq.Length * w + (seq.Length - 1) * gap;
            float start = 512f - total * 0.5f;
            var root = Root.Find("Slots");
            for (int i = 0; i < seq.Length; i++)
            {
                var slot = L0UI.LocalSvg(root, "Slot" + i, start + i * (w + gap), 4f, w, w, "vec.ui.card_slot");
                var art = L0UI.LocalSvg(slot.transform, "Art", 10f, 10f, w - 20f, w - 20f, "vec.word." + seq[i]);
                art.gameObject.SetActive(false);
                _slotArts.Add(art);
                if (i < seq.Length - 1)
                    L0UI.LTxt(root, "Chevron" + i, "›", start + i * (w + gap) + w + 2f, 28f, gap, 40f, 26f, Muted, TextAlignmentOptions.Center, false, false);
            }
        }

        private IEnumerator DemoRoutine()
        {
            yield return new WaitForSeconds(0.35f);
            var seq = _rounds[_roundIndex];
            for (int i = 0; i < seq.Length; i++)
            {
                _demoIndex = i;
                RefreshSlots(i);
                yield return PlayAction(seq[i], true);
                yield return new WaitForSeconds(0.28f);
            }
            _demo = false;
            _demoIndex = -1;
            RefreshSlots(-1);
            _locked = false;
            SetButtonsEnabled(true);
            _phaseLabel.text = "轮到你了，按刚才的顺序点击动作";
        }

        private IEnumerator PlayAction(string action, bool demo)
        {
            _cue.gameObject.SetActive(true);
            L0UI.SetSvg(_cue, "vec.word." + action);
            _cue.color = new Color(1f, 1f, 1f, 0f);
            _cue.DOFade(1f, 0.15f);
            PlayWord(action);

            float duration = action == "walk" ? 1.12f : action == "run" ? 0.86f : 0.8f;
            float delta = action == "walk" ? 112f : action == "run" ? 190f : 40f;
            if (_runnerX + delta * _dir > 820f || _runnerX + delta * _dir < 80f) _dir *= -1f;
            float target = Mathf.Clamp(_runnerX + delta * _dir, 80f, 820f);
            _runner.localScale = new Vector3(_dir, 1f, 1f);
            _runnerX = target;
            _runner.DOAnchorPosX(target * L0UI.Scale, duration).SetEase(Ease.Linear);
            yield return new WaitForSeconds(duration + 0.08f);
            _cue.DOFade(0f, 0.18f).OnComplete(() => _cue.gameObject.SetActive(false));
        }

        private void RefreshSlots(int demoIndex)
        {
            var seq = _rounds[_roundIndex];
            for (int i = 0; i < _slotArts.Count; i++)
            {
                bool show = false;
                string word = null;
                if (i < _entered.Count) { show = true; word = _entered[i]; }
                else if (demoIndex == i) { show = true; word = seq[i]; }
                _slotArts[i].gameObject.SetActive(show);
                if (show && word != null) L0UI.SetSvg(_slotArts[i], "vec.word." + word);
            }
        }

        private void SetButtonsEnabled(bool on)
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].interactable = on;
                _buttonArts[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void OnAction(string action)
        {
            if (_locked || _demo || FinishedOnce) return;
            _locked = true;
            _entered.Add(action);
            RefreshSlots(-1);
            StartCoroutine(ResolveAction(action));
        }

        private IEnumerator ResolveAction(string action)
        {
            yield return PlayAction(action, false);
            var seq = _rounds[_roundIndex];
            int idx = _entered.Count - 1;
            if (_entered[idx] != seq[idx])
            {
                Sfx("tap");
                _entered.Clear();
                RefreshSlots(-1);
                _phaseLabel.text = "再试一次";
                yield return new WaitForSeconds(0.35f);
                _phaseLabel.text = "轮到你了，按刚才的顺序点击动作";
                _locked = false;
                yield break;
            }
            if (_entered.Count >= seq.Length)
            {
                Sfx("success");
                if (!Challenge) Screen.CompletePracticeUnit();
                _phaseLabel.text = "这一组做对了！";
                _roundIndex++;
                if (_roundIndex >= _rounds.Count)
                {
                    yield return new WaitForSeconds(0.4f);
                    Finish(true, Time.unscaledTime - _startedAt);
                }
                else
                {
                    yield return new WaitForSeconds(0.7f);
                    StartRound();
                }
                yield break;
            }
            _locked = false;
        }

        private void RefreshDots()
        {
            for (int i = 0; i < _dots.Count; i++)
                _dots[i].color = i < _roundIndex ? Green : (i == _roundIndex ? L0Colors.GoldBright : new Color(0.78f, 0.8f, 0.7f, 1f));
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
